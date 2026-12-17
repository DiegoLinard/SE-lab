using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Pure C# electrical substation simulation engine: topology graph, interlocks, radial load flow, and fault handling.
    /// </summary>
    public sealed class SubstationEngine
    {
        private const double DefaultBoltedGroundFaultKa = 8.50;
        private const double HvThresholdKv = 50.0;
        private const double Sqrt3 = 1.7320508075688772;
        private const int LoadFlowIterations = 10;

        private readonly Dictionary<string, BusNode> _nodes = new Dictionary<string, BusNode>(StringComparer.Ordinal);
        private readonly Dictionary<string, SwitchDevice> _switches = new Dictionary<string, SwitchDevice>(StringComparer.Ordinal);
        private readonly Dictionary<string, TransformerDevice> _transformers = new Dictionary<string, TransformerDevice>(StringComparer.Ordinal);
        private readonly Dictionary<string, EquipmentNameplate> _nameplates = new Dictionary<string, EquipmentNameplate>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<SwitchDevice>> _switchesByNode = new Dictionary<string, List<SwitchDevice>>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<TransformerDevice>> _transformersByNode = new Dictionary<string, List<TransformerDevice>>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, BusNode> Nodes => _nodes;
        public IReadOnlyDictionary<string, SwitchDevice> Switches => _switches;
        public IReadOnlyDictionary<string, TransformerDevice> Transformers => _transformers;
        public IReadOnlyDictionary<string, EquipmentNameplate> Nameplates => _nameplates;

        public bool InterlocksEnabled { get; set; } = true;
        public InterlockEngine InterlockEngine { get; }

        public event Action<SubstationEngine> OnGridUpdated;
        public event Action<InterlockResult> OnOperationBlocked;
        public event Action<FaultEvent> OnFaultTriggered;

        public SubstationEngine(
            IEnumerable<BusNode> nodes,
            IEnumerable<SwitchDevice> switches,
            IEnumerable<TransformerDevice> transformers,
            InterlockEngine interlockEngine = null)
        {
            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            if (switches == null)
            {
                throw new ArgumentNullException(nameof(switches));
            }

            if (transformers == null)
            {
                throw new ArgumentNullException(nameof(transformers));
            }

            InterlockEngine = interlockEngine ?? new InterlockEngine();

            foreach (BusNode node in nodes)
            {
                if (node == null)
                {
                    continue;
                }

                _nodes.Add(node.Id, node);
                _switchesByNode[node.Id] = new List<SwitchDevice>();
                _transformersByNode[node.Id] = new List<TransformerDevice>();
            }

            foreach (SwitchDevice sw in switches)
            {
                if (sw == null)
                {
                    continue;
                }

                ValidateNodeExists(sw.FromNodeId, sw.Id);
                ValidateNodeExists(sw.ToNodeId, sw.Id);

                _switches.Add(sw.Id, sw);
                _nameplates[sw.Id] = sw.Nameplate;
                _switchesByNode[sw.FromNodeId].Add(sw);
                _switchesByNode[sw.ToNodeId].Add(sw);
            }

            foreach (TransformerDevice xfmr in transformers)
            {
                if (xfmr == null)
                {
                    continue;
                }

                ValidateNodeExists(xfmr.PrimaryNodeId, xfmr.Id);
                ValidateNodeExists(xfmr.SecondaryNodeId, xfmr.Id);

                _transformers.Add(xfmr.Id, xfmr);
                _nameplates[xfmr.Id] = xfmr.Nameplate;
                _transformersByNode[xfmr.PrimaryNodeId].Add(xfmr);
                _transformersByNode[xfmr.SecondaryNodeId].Add(xfmr);
            }

            RecalculateGrid();
        }

        public BusNode GetNode(string nodeId)
        {
            if (!_nodes.TryGetValue(nodeId, out BusNode node))
            {
                throw new KeyNotFoundException($"BusNode '{nodeId}' not found.");
            }

            return node;
        }

        public SwitchDevice GetSwitch(string deviceId)
        {
            if (!_switches.TryGetValue(deviceId, out SwitchDevice sw))
            {
                throw new KeyNotFoundException($"SwitchDevice '{deviceId}' not found.");
            }

            return sw;
        }

        public TransformerDevice GetTransformer(string transformerId)
        {
            if (!_transformers.TryGetValue(transformerId, out TransformerDevice xfmr))
            {
                throw new KeyNotFoundException($"TransformerDevice '{transformerId}' not found.");
            }

            return xfmr;
        }

        public EquipmentNameplate GetNameplate(string equipmentId)
        {
            if (!_nameplates.TryGetValue(equipmentId, out EquipmentNameplate nameplate))
            {
                throw new KeyNotFoundException($"EquipmentNameplate '{equipmentId}' not found.");
            }

            return nameplate;
        }

        public bool TryGetNode(string nodeId, out BusNode node)
        {
            return _nodes.TryGetValue(nodeId, out node);
        }

        public bool TryGetSwitch(string deviceId, out SwitchDevice sw)
        {
            return _switches.TryGetValue(deviceId, out sw);
        }

        public bool TryGetTransformer(string transformerId, out TransformerDevice xfmr)
        {
            return _transformers.TryGetValue(transformerId, out xfmr);
        }

        public bool RequestSwitchState(string deviceId, SwitchState targetState)
        {
            if (string.IsNullOrWhiteSpace(deviceId) || !_switches.TryGetValue(deviceId, out SwitchDevice device))
            {
                throw new ArgumentException($"Unknown switch device '{deviceId}'.", nameof(deviceId));
            }

            if (device.State == targetState)
            {
                return true;
            }

            InterlockResult check = InterlockEngine.Evaluate(this, device, targetState);

            if (!check.IsAllowed)
            {
                if (InterlocksEnabled)
                {
                    OnOperationBlocked?.Invoke(check);
                    return false;
                }

                return HandleBypassedInterlock(device, targetState, check);
            }

            device.State = targetState;

            if (TryDetectLiveToGroundShort(device, targetState, out FaultEvent shortFault))
            {
                RecalculateGrid();
                OnFaultTriggered?.Invoke(shortFault);
                OnGridUpdated?.Invoke(this);
                return false;
            }

            RecalculateGrid();
            OnGridUpdated?.Invoke(this);
            return true;
        }

        public bool RequestTapChange(string transformerId, int newTapPosition)
        {
            if (string.IsNullOrWhiteSpace(transformerId) || !_transformers.TryGetValue(transformerId, out TransformerDevice xfmr))
            {
                throw new ArgumentException($"Unknown transformer '{transformerId}'.", nameof(transformerId));
            }

            if (!xfmr.TrySetTap(newTapPosition))
            {
                return false;
            }

            RecalculateGrid();
            OnGridUpdated?.Invoke(this);
            return true;
        }

        public bool StepTapUp(string transformerId)
        {
            TransformerDevice xfmr = GetTransformer(transformerId);
            return RequestTapChange(transformerId, xfmr.TapPosition + 1);
        }

        public bool StepTapDown(string transformerId)
        {
            TransformerDevice xfmr = GetTransformer(transformerId);
            return RequestTapChange(transformerId, xfmr.TapPosition - 1);
        }

        private bool HandleBypassedInterlock(SwitchDevice device, SwitchState targetState, InterlockResult check)
        {
            if (check.PotentialFaultType == FaultType.ArcFlashDisconnector)
            {
                double interruptedAmps = device.CurrentAmps;
                device.State = targetState;

                List<string> trippedBreakers = new List<string>();
                TripSeriesBreaker(device, trippedBreakers);

                RecalculateGrid();

                string faultNodeId = ResolveEnergizedSideNodeId(device);
                double faultCurrentKa = Math.Max(interruptedAmps / 1000.0, 0.001);

                FaultEvent fault = new FaultEvent(
                    FaultType.ArcFlashDisconnector,
                    device.Id,
                    targetState,
                    faultNodeId,
                    faultCurrentKa,
                    trippedBreakers,
                    $"ARC FLASH FAULT: Disconnector '{device.Id}' operated under load ({interruptedAmps:F1} A).",
                    $"Interlock bypassed: '{device.Id}' (ANSI 89 air-break disconnector) was set to {targetState} while carrying {interruptedAmps:F1} A. " +
                    "Disconnectors lack arc-extinguishing chambers (SF6 or vacuum), so breaking load current sustains an ionized plasma arc that flashes over to adjacent phases/ground. " +
                    $"Overcurrent protection tripped {FormatBreakerList(trippedBreakers)}.");

                OnFaultTriggered?.Invoke(fault);
                OnGridUpdated?.Invoke(this);
                return false;
            }

            if (check.PotentialFaultType == FaultType.BoltedGroundFault)
            {
                List<string> trippedBreakers = new List<string>();
                string faultNodeId;

                if (device.DeviceType == SwitchDeviceType.EarthingSwitch)
                {
                    device.State = SwitchState.Closed;
                    faultNodeId = ResolveNonGroundNodeId(device);
                    TripUpstreamFeeders(trippedBreakers);
                }
                else
                {
                    // Instantaneous 50/51 protection trips the breaker back open upon closing onto ground.
                    device.State = SwitchState.Open;
                    trippedBreakers.Add(device.Id);
                    faultNodeId = IsNodeGrounded(device.FromNodeId) ? device.FromNodeId : device.ToNodeId;
                }

                RecalculateGrid();

                FaultEvent fault = new FaultEvent(
                    FaultType.BoltedGroundFault,
                    device.Id,
                    targetState,
                    faultNodeId,
                    DefaultBoltedGroundFaultKa,
                    trippedBreakers,
                    $"BOLTED GROUND FAULT: '{device.Id}' created a 69 kV phase-to-ground short circuit ({DefaultBoltedGroundFaultKa:F2} kA).",
                    $"Interlock bypassed: '{device.Id}' closed an energized 69 kV path directly to earth at '{faultNodeId}'. " +
                    $"High-speed 50/51 instantaneous protection detected ~{DefaultBoltedGroundFaultKa:F2} kA fault current and tripped {FormatBreakerList(trippedBreakers)} to clear the fault.");

                OnFaultTriggered?.Invoke(fault);
                OnGridUpdated?.Invoke(this);
                return false;
            }

            device.State = targetState;

            if (TryDetectLiveToGroundShort(device, targetState, out FaultEvent shortFault))
            {
                RecalculateGrid();
                OnFaultTriggered?.Invoke(shortFault);
                OnGridUpdated?.Invoke(this);
                return false;
            }

            RecalculateGrid();
            OnGridUpdated?.Invoke(this);
            return true;
        }

        private bool TryDetectLiveToGroundShort(SwitchDevice triggeringDevice, SwitchState attemptedState, out FaultEvent faultEvent)
        {
            if (!IsSourceConnectedToGroundThroughSwitches(out string faultNodeId))
            {
                faultEvent = null;
                return false;
            }

            List<string> trippedBreakers = new List<string>();
            TripUpstreamFeeders(trippedBreakers);

            faultEvent = new FaultEvent(
                FaultType.BoltedGroundFault,
                triggeringDevice.Id,
                attemptedState,
                faultNodeId,
                DefaultBoltedGroundFaultKa,
                trippedBreakers,
                $"BOLTED GROUND FAULT: Operation of '{triggeringDevice.Id}' energized a grounded bus ({DefaultBoltedGroundFaultKa:F2} kA).",
                $"A live source path was closed directly onto a grounded bus via '{triggeringDevice.Id}'. " +
                $"Instantaneous 50/51 protection tripped {FormatBreakerList(trippedBreakers)}.");

            return true;
        }

        private bool IsSourceConnectedToGroundThroughSwitches(out string groundedFaultNodeId)
        {
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsSource)
                {
                    visited.Add(node.Id);
                    queue.Enqueue(node.Id);
                }
            }

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                BusNode current = _nodes[currentId];

                if (current.IsGround)
                {
                    groundedFaultNodeId = current.Id;
                    return true;
                }

                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && visited.Add(nextId))
                    {
                        queue.Enqueue(nextId);
                    }
                }
            }

            groundedFaultNodeId = string.Empty;
            return false;
        }

        private void TripSeriesBreaker(SwitchDevice disconnector, List<string> trippedBreakers)
        {
            if (_switches.TryGetValue("52-L1", out SwitchDevice lineBreaker) && lineBreaker.IsClosed)
            {
                lineBreaker.State = SwitchState.Open;
                trippedBreakers.Add(lineBreaker.Id);
                return;
            }

            foreach (SwitchDevice candidate in _switches.Values)
            {
                if (candidate.DeviceType == SwitchDeviceType.CircuitBreaker
                    && candidate.IsClosed
                    && (string.Equals(candidate.FromNodeId, disconnector.FromNodeId, StringComparison.Ordinal)
                        || string.Equals(candidate.FromNodeId, disconnector.ToNodeId, StringComparison.Ordinal)
                        || string.Equals(candidate.ToNodeId, disconnector.FromNodeId, StringComparison.Ordinal)
                        || string.Equals(candidate.ToNodeId, disconnector.ToNodeId, StringComparison.Ordinal)))
                {
                    candidate.State = SwitchState.Open;
                    trippedBreakers.Add(candidate.Id);
                }
            }
        }

        private void TripUpstreamFeeders(List<string> trippedBreakers)
        {
            if (_switches.TryGetValue("52-L1", out SwitchDevice hvBreaker) && hvBreaker.IsClosed)
            {
                hvBreaker.State = SwitchState.Open;
                trippedBreakers.Add(hvBreaker.Id);
            }

            if (_switches.TryGetValue("52-T1", out SwitchDevice lvBreaker) && lvBreaker.IsClosed)
            {
                lvBreaker.State = SwitchState.Open;
                trippedBreakers.Add(lvBreaker.Id);
            }

            if (trippedBreakers.Count > 0)
            {
                return;
            }

            foreach (SwitchDevice sw in _switches.Values)
            {
                if (sw.DeviceType == SwitchDeviceType.CircuitBreaker && sw.IsClosed)
                {
                    sw.State = SwitchState.Open;
                    trippedBreakers.Add(sw.Id);
                }
            }
        }

        private string ResolveEnergizedSideNodeId(SwitchDevice device)
        {
            BusNode fromNode = _nodes[device.FromNodeId];
            if (fromNode.State == EnergizationState.Energized69kV || fromNode.State == EnergizationState.Energized13kV)
            {
                return fromNode.Id;
            }

            return device.ToNodeId;
        }

        private string ResolveNonGroundNodeId(SwitchDevice earthingSwitch)
        {
            BusNode fromNode = _nodes[earthingSwitch.FromNodeId];
            return !fromNode.IsGround ? fromNode.Id : earthingSwitch.ToNodeId;
        }

        private bool IsNodeGrounded(string nodeId)
        {
            return _nodes.TryGetValue(nodeId, out BusNode node) && node.State == EnergizationState.Grounded;
        }

        private static string FormatBreakerList(List<string> trippedBreakers)
        {
            return trippedBreakers.Count > 0 ? string.Join(", ", trippedBreakers) : "upstream protection";
        }

        private void RecalculateGrid()
        {
            foreach (BusNode node in _nodes.Values)
            {
                node.ResetComputedState();
            }

            foreach (SwitchDevice sw in _switches.Values)
            {
                sw.CurrentAmps = 0.0;
            }

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                xfmr.ResetComputedState();
            }

            PropagateGroundState();
            PropagateEnergizationState();
            SolveTransformerRadialLoads();
            AccumulateHvBranchCurrents();
        }

        private void PropagateGroundState()
        {
            Queue<string> queue = new Queue<string>();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsGround)
                {
                    node.State = EnergizationState.Grounded;
                    queue.Enqueue(node.Id);
                }
            }

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();

                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && _nodes[nextId].State != EnergizationState.Grounded)
                    {
                        _nodes[nextId].State = EnergizationState.Grounded;
                        queue.Enqueue(nextId);
                    }
                }
            }
        }

        private void PropagateEnergizationState()
        {
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsSource && node.State != EnergizationState.Grounded)
                {
                    SetNodeEnergized(node, node.SourceVoltagePu);
                    visited.Add(node.Id);
                    queue.Enqueue(node.Id);
                }
            }

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                BusNode currentNode = _nodes[currentId];

                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId == null)
                    {
                        continue;
                    }

                    BusNode nextNode = _nodes[nextId];
                    if (nextNode.State == EnergizationState.Grounded || !visited.Add(nextId))
                    {
                        continue;
                    }

                    SetNodeEnergized(nextNode, currentNode.VoltagePu);
                    queue.Enqueue(nextId);
                }

                foreach (TransformerDevice xfmr in _transformersByNode[currentId])
                {
                    if (!string.Equals(xfmr.PrimaryNodeId, currentId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    BusNode secNode = _nodes[xfmr.SecondaryNodeId];
                    if (secNode.State == EnergizationState.Grounded)
                    {
                        continue;
                    }

                    xfmr.IsEnergized = true;

                    if (visited.Add(secNode.Id))
                    {
                        double secPu = currentNode.VoltagePu * xfmr.SecondaryBoostFactor;
                        SetNodeEnergized(secNode, secPu);
                        queue.Enqueue(secNode.Id);
                    }
                }
            }
        }

        private static void SetNodeEnergized(BusNode node, double voltagePu)
        {
            node.State = node.NominalVoltageKv >= HvThresholdKv
                ? EnergizationState.Energized69kV
                : EnergizationState.Energized13kV;
            node.VoltagePu = voltagePu;
            node.VoltageKv = voltagePu * node.NominalVoltageKv;
        }

        private void SolveTransformerRadialLoads()
        {
            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                if (!xfmr.IsEnergized)
                {
                    continue;
                }

                BusNode primaryNode = _nodes[xfmr.PrimaryNodeId];
                BusNode secondaryRoot = _nodes[xfmr.SecondaryNodeId];

                if (primaryNode.State == EnergizationState.DeEnergized || primaryNode.State == EnergizationState.Grounded)
                {
                    continue;
                }

                // BFS across closed switches from the transformer secondary terminal to form the radial LV island.
                List<string> islandOrder = new List<string>();
                HashSet<string> islandSet = new HashSet<string>(StringComparer.Ordinal);
                Dictionary<string, string> parentNode = new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, SwitchDevice> parentSwitch = new Dictionary<string, SwitchDevice>(StringComparer.Ordinal);
                Queue<string> queue = new Queue<string>();

                islandSet.Add(secondaryRoot.Id);
                islandOrder.Add(secondaryRoot.Id);
                queue.Enqueue(secondaryRoot.Id);

                double totalP = 0.0;
                double totalQ = 0.0;

                while (queue.Count > 0)
                {
                    string currentId = queue.Dequeue();
                    BusNode current = _nodes[currentId];

                    if (current.LoadActivePowerMw > 0.0)
                    {
                        double p = current.LoadActivePowerMw;
                        double q = p * Math.Tan(Math.Acos(current.LoadPowerFactor));
                        totalP += p;
                        totalQ += q;
                    }

                    foreach (SwitchDevice sw in _switchesByNode[currentId])
                    {
                        if (!sw.IsClosed)
                        {
                            continue;
                        }

                        string nextId = sw.GetOtherNodeId(currentId);
                        if (nextId == null || _nodes[nextId].State == EnergizationState.Grounded)
                        {
                            continue;
                        }

                        if (islandSet.Add(nextId))
                        {
                            parentNode[nextId] = currentId;
                            parentSwitch[nextId] = sw;
                            islandOrder.Add(nextId);
                            queue.Enqueue(nextId);
                        }
                    }
                }

                double ePu = primaryNode.VoltagePu * xfmr.SecondaryBoostFactor;
                double sBaseMva = xfmr.RatedPowerMva;
                double pPu = totalP / sBaseMva;
                double qPu = totalQ / sBaseMva;
                double rPu = xfmr.ResistancePu;
                double xPu = xfmr.ReactancePu;

                double vPu = ePu;
                if (totalP > 0.0 || totalQ > 0.0)
                {
                    for (int i = 0; i < LoadFlowIterations; i++)
                    {
                        double safeV = Math.Max(0.1, vPu);
                        double dvReal = ((pPu * rPu) + (qPu * xPu)) / safeV;
                        double dvImag = ((pPu * xPu) - (qPu * rPu)) / safeV;
                        double radicand = Math.Max(0.01, (ePu * ePu) - (dvImag * dvImag));
                        vPu = Math.Max(0.05, Math.Sqrt(radicand) - dvReal);
                    }
                }

                foreach (string nodeId in islandOrder)
                {
                    BusNode node = _nodes[nodeId];
                    node.VoltagePu = vPu;
                    node.VoltageKv = vPu * node.NominalVoltageKv;

                    if (node.LoadActivePowerMw > 0.0)
                    {
                        node.ActivePowerMw = node.LoadActivePowerMw;
                        node.ReactivePowerMvar = node.LoadActivePowerMw * Math.Tan(Math.Acos(node.LoadPowerFactor));
                    }
                }

                double totalSMva = Math.Sqrt((totalP * totalP) + (totalQ * totalQ));
                double lvVoltageKv = Math.Max(0.001, vPu * xfmr.NominalSecondaryKv);
                double secondaryAmps = totalSMva > 0.0
                    ? (totalSMva * 1000.0) / (Sqrt3 * lvVoltageKv)
                    : 0.0;
                double primaryAmps = secondaryAmps / xfmr.EffectiveTurnsRatio;

                xfmr.ActivePowerMw = totalP;
                xfmr.ReactivePowerMvar = totalQ;
                xfmr.LoadingMva = totalSMva;
                xfmr.LoadingPercent = (totalSMva / sBaseMva) * 100.0;
                xfmr.SecondaryCurrentAmps = secondaryAmps;
                xfmr.PrimaryCurrentAmps = primaryAmps;

                // Accumulate downstream complex power from leaves back to the transformer secondary terminal.
                Dictionary<string, double> subtreeP = new Dictionary<string, double>(StringComparer.Ordinal);
                Dictionary<string, double> subtreeQ = new Dictionary<string, double>(StringComparer.Ordinal);

                foreach (string nodeId in islandOrder)
                {
                    BusNode node = _nodes[nodeId];
                    subtreeP[nodeId] = node.ActivePowerMw;
                    subtreeQ[nodeId] = node.ReactivePowerMvar;
                }

                for (int i = islandOrder.Count - 1; i >= 1; i--)
                {
                    string nodeId = islandOrder[i];
                    string parentId = parentNode[nodeId];
                    SwitchDevice sw = parentSwitch[nodeId];

                    double pBranch = subtreeP[nodeId];
                    double qBranch = subtreeQ[nodeId];
                    double sBranchMva = Math.Sqrt((pBranch * pBranch) + (qBranch * qBranch));

                    sw.CurrentAmps = sBranchMva > 0.0
                        ? (sBranchMva * 1000.0) / (Sqrt3 * lvVoltageKv)
                        : 0.0;

                    subtreeP[parentId] += pBranch;
                    subtreeQ[parentId] += qBranch;
                }
            }
        }

        private void AccumulateHvBranchCurrents()
        {
            List<string> hvOrder = new List<string>();
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, string> parentNode = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, SwitchDevice> parentSwitch = new Dictionary<string, SwitchDevice>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsSource && node.State != EnergizationState.Grounded)
                {
                    visited.Add(node.Id);
                    hvOrder.Add(node.Id);
                    queue.Enqueue(node.Id);
                }
            }

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();

                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId == null || _nodes[nextId].State == EnergizationState.Grounded)
                    {
                        continue;
                    }

                    if (visited.Add(nextId))
                    {
                        parentNode[nextId] = currentId;
                        parentSwitch[nextId] = sw;
                        hvOrder.Add(nextId);
                        queue.Enqueue(nextId);
                    }
                }
            }

            Dictionary<string, double> subtreeCurrentAmps = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (string nodeId in hvOrder)
            {
                subtreeCurrentAmps[nodeId] = 0.0;
            }

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                if (xfmr.IsEnergized && subtreeCurrentAmps.ContainsKey(xfmr.PrimaryNodeId))
                {
                    subtreeCurrentAmps[xfmr.PrimaryNodeId] += xfmr.PrimaryCurrentAmps;
                }
            }

            for (int i = hvOrder.Count - 1; i >= 1; i--)
            {
                string nodeId = hvOrder[i];
                if (!parentNode.TryGetValue(nodeId, out string parentId))
                {
                    continue;
                }

                SwitchDevice sw = parentSwitch[nodeId];
                double branchAmps = subtreeCurrentAmps[nodeId];
                sw.CurrentAmps = branchAmps;
                subtreeCurrentAmps[parentId] += branchAmps;
            }
        }

        private void ValidateNodeExists(string nodeId, string deviceId)
        {
            if (!_nodes.ContainsKey(nodeId))
            {
                throw new ArgumentException($"Device '{deviceId}' references unknown BusNode '{nodeId}'.");
            }
        }
    }
}
