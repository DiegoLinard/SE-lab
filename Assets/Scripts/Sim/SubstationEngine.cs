using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Pure C# electrical substation simulation engine: topology graph, interlocks,
    /// multi-bus radial &amp; parallel transformer load flow, circulating current, and fault handling.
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
        public AlarmAnnunciator Annunciator { get; }
        public ProtectionRelayEngine ProtectionRelays { get; }

        public bool IsDcControlPowerAvailable => !TryGetSwitch("DC-MAIN", out SwitchDevice dcMain) || dcMain.IsClosed;
        public bool IsBatteryChargerEnergized => !TryGetNode("NODE_F4_AUX", out BusNode aux) || aux.State == EnergizationState.Energized13kV;
        public double CirculatingCurrentAmps { get; private set; }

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
            Annunciator = new AlarmAnnunciator();
            ProtectionRelays = new ProtectionRelayEngine();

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

        public bool RequestSwitchState(
            string deviceId,
            SwitchState targetState,
            OperationOrigin origin = OperationOrigin.RemotePanel)
        {
            if (string.IsNullOrWhiteSpace(deviceId) || !_switches.TryGetValue(deviceId, out SwitchDevice device))
            {
                throw new ArgumentException($"Unknown switch device '{deviceId}'.", nameof(deviceId));
            }

            if (device.State == targetState)
            {
                return true;
            }

            InterlockResult check = InterlockEngine.Evaluate(this, device, targetState, origin);

            if (!check.IsAllowed)
            {
                if (InterlocksEnabled || !check.IsBypassable)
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

        public bool RequestLotoToggle(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId) || !_switches.TryGetValue(deviceId, out SwitchDevice device))
            {
                throw new ArgumentException($"Unknown switch device '{deviceId}'.", nameof(deviceId));
            }

            if (device.IsLockedOut)
            {
                device.IsLockedOut = false;
                OnGridUpdated?.Invoke(this);
                return true;
            }

            bool canLock = device.DeviceType == SwitchDeviceType.EarthingSwitch
                ? device.IsClosed
                : device.IsOpen;

            if (!canLock)
            {
                string requiredState = device.DeviceType == SwitchDeviceType.EarthingSwitch ? "CLOSED" : "OPEN";
                OnOperationBlocked?.Invoke(InterlockResult.Block(
                    device.Id,
                    device.State,
                    null,
                    $"Blocked: Cannot apply LOTO padlock to '{device.Id}' while {device.State}.",
                    $"LOTO padlocks may only be applied to an OPEN isolating device (or a CLOSED earthing switch to lock protective grounds in place). Set '{device.Id}' to {requiredState} first.",
                    isBypassable: false));
                return false;
            }

            device.IsLockedOut = true;
            OnGridUpdated?.Invoke(this);
            return true;
        }

        public bool RequestControlModeToggle(string deviceId)
        {
            SwitchDevice device = GetSwitch(deviceId);
            ControlMode nextMode = device.ControlMode == ControlMode.Remote
                ? ControlMode.Local
                : ControlMode.Remote;
            return RequestControlMode(deviceId, nextMode);
        }

        public bool RequestControlMode(string deviceId, ControlMode targetMode)
        {
            if (string.IsNullOrWhiteSpace(deviceId) || !_switches.TryGetValue(deviceId, out SwitchDevice device))
            {
                throw new ArgumentException($"Unknown switch device '{deviceId}'.", nameof(deviceId));
            }

            if (!device.SupportsRemoteControl)
            {
                OnOperationBlocked?.Invoke(InterlockResult.Block(
                    device.Id,
                    device.State,
                    null,
                    $"'{device.Id}' is a manual local device and has no Remote/Local selector.",
                    "Only motorized circuit breakers (ANSI 52) support Remote/Local 43-LR switching.",
                    isBypassable: false));
                return false;
            }

            if (device.ControlMode == targetMode)
            {
                return true;
            }

            device.ControlMode = targetMode;
            OnGridUpdated?.Invoke(this);
            return true;
        }

        public void StepThermal(float deltaTimeSeconds)
        {
            if (deltaTimeSeconds <= 0f)
            {
                return;
            }

            double dt = deltaTimeSeconds;

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                ThermalModel.ComputeTransformerTargetTemperatures(
                    xfmr.IsEnergized,
                    xfmr.LoadingPercent,
                    out double targetOil,
                    out double targetHotSpot);

                xfmr.TopOilTemperatureC = ThermalModel.Approach(
                    xfmr.TopOilTemperatureC, targetOil, dt, ThermalModel.TransformerTimeConstantSec);
                xfmr.HotSpotTemperatureC = ThermalModel.Approach(
                    xfmr.HotSpotTemperatureC, targetHotSpot, dt, ThermalModel.TransformerTimeConstantSec);
            }

            foreach (SwitchDevice sw in _switches.Values)
            {
                double targetTemp = ThermalModel.ComputeSwitchOrBusTargetTemperature(
                    sw.CurrentAmps, sw.RatedCurrentAmps, sw.HasLooseClampFault);
                sw.TemperatureC = ThermalModel.Approach(
                    sw.TemperatureC, targetTemp, dt, ThermalModel.ConductorTimeConstantSec);
            }

            foreach (BusNode node in _nodes.Values)
            {
                double targetTemp = ThermalModel.ComputeSwitchOrBusTargetTemperature(
                    node.BusCurrentAmps, node.RatedCurrentAmps, node.HasLooseClampFault);
                node.TemperatureC = ThermalModel.Approach(
                    node.TemperatureC, targetTemp, dt, ThermalModel.ConductorTimeConstantSec);
            }

            ProtectionRelays.EvaluateThermalProtection(this);
        }

        public FaultEvent InjectFeederOvercurrentFault(string breakerId)
        {
            SwitchDevice breaker = GetSwitch(breakerId);
            List<string> tripped = new List<string>();
            if (breaker.IsClosed)
            {
                breaker.State = SwitchState.Open;
                tripped.Add(breaker.Id);
            }

            string faultNode = !string.IsNullOrEmpty(breaker.ToNodeId) ? breaker.ToNodeId : breaker.FromNodeId;
            double faultKa = breaker.DeviceType == SwitchDeviceType.CircuitBreaker ? 6.80 : 4.20;

            RecalculateGrid();
            Annunciator.LatchTripAlarm("ALM_50_51", $"50/51 Instantaneous Overcurrent Trip on {breaker.Id} ({faultKa:F2} kA).");

            FaultEvent fault = new FaultEvent(
                FaultType.OvercurrentTrip50_51,
                breaker.Id,
                SwitchState.Open,
                faultNode,
                faultKa,
                tripped,
                $"ANSI 50/51 OVERCURRENT TRIP: '{breaker.Id}' cleared a {faultKa:F2} kA fault at '{faultNode}'.",
                $"An external phase fault on '{faultNode}' exceeded the 50/51 instantaneous pickup threshold. " +
                $"Protective relay 50/51 tripped '{breaker.Id}' to isolate the faulted section while keeping healthy buses energized.");

            OnFaultTriggered?.Invoke(fault);
            OnGridUpdated?.Invoke(this);
            return fault;
        }

        public FaultEvent InjectTransformerInternalFault(string transformerId)
        {
            TransformerDevice xfmr = GetTransformer(transformerId);
            xfmr.HasInternalFault = true;

            List<string> tripped = new List<string>();
            TripAttachedBreakers(xfmr.PrimaryNodeId, tripped);
            TripAttachedBreakers(xfmr.SecondaryNodeId, tripped);

            double faultKa = 9.20;
            string diffTile = string.Equals(xfmr.Id, "TR-2", StringComparison.Ordinal) ? "ALM_87T_TR2" : "ALM_87T_TR1";
            string gasTile = string.Equals(xfmr.Id, "TR-2", StringComparison.Ordinal) ? "ALM_63_TR2" : "ALM_63_TR1";

            RecalculateGrid();
            Annunciator.LatchTripAlarm(diffTile, $"87T Differential Trip on {xfmr.Id} ({faultKa:F2} kA).");
            Annunciator.LatchTripAlarm(gasTile, $"63 Buchholz Sudden Pressure Trip on {xfmr.Id}.");

            FaultEvent fault = new FaultEvent(
                FaultType.TransformerDifferential87T,
                xfmr.Id,
                SwitchState.Open,
                xfmr.PrimaryNodeId,
                faultKa,
                tripped,
                $"ANSI 87T + 63 TRIP: '{xfmr.Id}' internal winding/gas fault ({faultKa:F2} kA).",
                $"Differential current ($I_1 \\neq I_2$ on 87T) and sudden oil/gas pressure (63 Buchholz) detected an internal fault inside '{xfmr.Id}'. " +
                $"Lockout relay 86T tripped both HV and LV breakers ({FormatBreakerList(tripped)}). Acknowledge alarms, isolate '{xfmr.Id}' via 89-L*, and transfer load via 52-T.");

            OnFaultTriggered?.Invoke(fault);
            OnGridUpdated?.Invoke(this);
            return fault;
        }

        public void ClearInjectedFaults()
        {
            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                xfmr.HasInternalFault = false;
            }

            Annunciator.SetCondition("ALM_50_51", false);
            Annunciator.SetCondition("ALM_87T_TR1", false);
            Annunciator.SetCondition("ALM_87T_TR2", false);
            Annunciator.SetCondition("ALM_63_TR1", false);
            Annunciator.SetCondition("ALM_63_TR2", false);

            RecalculateGrid();
            OnGridUpdated?.Invoke(this);
        }

        private void TripAttachedBreakers(string nodeId, List<string> tripped)
        {
            if (!_switchesByNode.TryGetValue(nodeId, out List<SwitchDevice> switches))
            {
                return;
            }

            for (int i = 0; i < switches.Count; i++)
            {
                SwitchDevice sw = switches[i];
                if (sw.DeviceType == SwitchDeviceType.CircuitBreaker && sw.IsClosed)
                {
                    sw.State = SwitchState.Open;
                    if (!tripped.Contains(sw.Id))
                    {
                        tripped.Add(sw.Id);
                    }
                }
            }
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
                    TripFaultFeedingBreakers(faultNodeId, trippedBreakers);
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
            TripFaultFeedingBreakers(faultNodeId, trippedBreakers);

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
                if (node.IsSource && !node.IsDc)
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
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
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

        private void TripFaultFeedingBreakers(string faultNodeId, List<string> trippedBreakers)
        {
            HashSet<string> trippedSet = new HashSet<string>(StringComparer.Ordinal);

            // Trip any closed circuit breaker directly attached to the faulted node
            if (_switchesByNode.TryGetValue(faultNodeId, out List<SwitchDevice> directSwitches))
            {
                foreach (SwitchDevice sw in directSwitches)
                {
                    if (sw.DeviceType == SwitchDeviceType.CircuitBreaker && sw.IsClosed && trippedSet.Add(sw.Id))
                    {
                        sw.State = SwitchState.Open;
                        trippedBreakers.Add(sw.Id);
                    }
                }
            }

            // Trip secondary breakers on any transformer whose primary is the faulted node
            if (_transformersByNode.TryGetValue(faultNodeId, out List<TransformerDevice> xfmrs))
            {
                foreach (TransformerDevice xfmr in xfmrs)
                {
                    if (!string.Equals(xfmr.PrimaryNodeId, faultNodeId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (SwitchDevice secSw in _switchesByNode[xfmr.SecondaryNodeId])
                    {
                        if (secSw.DeviceType == SwitchDeviceType.CircuitBreaker && secSw.IsClosed && trippedSet.Add(secSw.Id))
                        {
                            secSw.State = SwitchState.Open;
                            trippedBreakers.Add(secSw.Id);
                        }
                    }
                }
            }

            if (trippedBreakers.Count > 0)
            {
                return;
            }

            // Fallback: BFS from fault node across closed switches to trip nearest closed breakers
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { faultNodeId };
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(faultNodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed)
                    {
                        continue;
                    }

                    if (sw.DeviceType == SwitchDeviceType.CircuitBreaker)
                    {
                        if (trippedSet.Add(sw.Id))
                        {
                            sw.State = SwitchState.Open;
                            trippedBreakers.Add(sw.Id);
                        }
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && visited.Add(nextId))
                    {
                        queue.Enqueue(nextId);
                    }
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
            CirculatingCurrentAmps = 0.0;

            foreach (BusNode node in _nodes.Values)
            {
                node.ResetComputedState();
            }

            foreach (SwitchDevice sw in _switches.Values)
            {
                sw.CurrentAmps = 0.0;
                sw.CurrentPhasor = PhasorReading.Zero();
                sw.PowerFactor = 1.0;
            }

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                xfmr.ResetComputedState();
            }

            PropagateGroundState();
            PropagateEnergizationState();
            SolveMvIslandsAndTransformers();
            AccumulateHvBranchCurrents();
            ComputePhasorTelemetry();
            ProtectionRelays?.EvaluateGridProtection(this);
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
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && !_nodes[nextId].IsDc && _nodes[nextId].State != EnergizationState.Grounded)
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

            // Propagate 125V DC auxiliary bus separately from AC energization states
            PropagateDcState();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsSource && !node.IsDc && node.State != EnergizationState.Grounded)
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
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId == null)
                    {
                        continue;
                    }

                    BusNode nextNode = _nodes[nextId];
                    if (nextNode.IsDc || nextNode.State == EnergizationState.Grounded || !visited.Add(nextId))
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

        private void PropagateDcState()
        {
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();

            foreach (BusNode node in _nodes.Values)
            {
                if (node.IsDc && node.IsSource)
                {
                    node.VoltagePu = node.SourceVoltagePu;
                    node.VoltageKv = node.SourceVoltagePu * node.NominalVoltageKv;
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
                    if (nextId != null && _nodes[nextId].IsDc && visited.Add(nextId))
                    {
                        _nodes[nextId].VoltagePu = currentNode.VoltagePu;
                        _nodes[nextId].VoltageKv = currentNode.VoltagePu * _nodes[nextId].NominalVoltageKv;
                        queue.Enqueue(nextId);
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

        private void SolveMvIslandsAndTransformers()
        {
            HashSet<string> visitedMvNodes = new HashSet<string>(StringComparer.Ordinal);

            foreach (BusNode seed in _nodes.Values)
            {
                if (seed.State != EnergizationState.Energized13kV || !visitedMvNodes.Add(seed.Id))
                {
                    continue;
                }

                // Collect the entire connected MV galvanic island across closed AC switches
                List<string> islandOrder = new List<string> { seed.Id };
                HashSet<string> islandSet = new HashSet<string>(StringComparer.Ordinal) { seed.Id };
                Queue<string> queue = new Queue<string>();
                queue.Enqueue(seed.Id);

                while (queue.Count > 0)
                {
                    string currentId = queue.Dequeue();

                    foreach (SwitchDevice sw in _switchesByNode[currentId])
                    {
                        if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                        {
                            continue;
                        }

                        string nextId = sw.GetOtherNodeId(currentId);
                        if (nextId == null)
                        {
                            continue;
                        }

                        BusNode nextNode = _nodes[nextId];
                        if (nextNode.State == EnergizationState.Energized13kV && islandSet.Add(nextId))
                        {
                            visitedMvNodes.Add(nextId);
                            islandOrder.Add(nextId);
                            queue.Enqueue(nextId);
                        }
                    }
                }

                // Identify all energized transformers feeding this MV island
                List<TransformerDevice> activeTransformers = new List<TransformerDevice>();
                foreach (TransformerDevice xfmr in _transformers.Values)
                {
                    if (!xfmr.IsEnergized)
                    {
                        continue;
                    }

                    BusNode primaryNode = _nodes[xfmr.PrimaryNodeId];
                    if (primaryNode.State == EnergizationState.Energized69kV && islandSet.Contains(xfmr.SecondaryNodeId))
                    {
                        activeTransformers.Add(xfmr);
                    }
                }

                if (activeTransformers.Count == 0)
                {
                    continue;
                }

                double totalP = 0.0;
                double totalQ = 0.0;
                foreach (string nodeId in islandOrder)
                {
                    BusNode node = _nodes[nodeId];
                    if (node.HasReactiveOrActiveLoad)
                    {
                        totalP += node.LoadActivePowerMw;
                        totalQ += node.GetNominalReactivePowerMvar();
                    }
                }

                if (activeTransformers.Count == 1)
                {
                    SolveSingleTransformerIsland(activeTransformers[0], islandOrder, totalP, totalQ);
                }
                else
                {
                    SolveParallelTransformerIsland(activeTransformers, islandOrder, islandSet, totalP, totalQ);
                }
            }
        }

        private void SolveSingleTransformerIsland(
            TransformerDevice xfmr,
            List<string> islandOrder,
            double totalP,
            double totalQ)
        {
            BusNode primaryNode = _nodes[xfmr.PrimaryNodeId];
            double ePu = primaryNode.VoltagePu * xfmr.SecondaryBoostFactor;
            double sBaseMva = xfmr.RatedPowerMva;

            double vPu = SolveBusVoltagePu(ePu, xfmr.ResistancePu, xfmr.ReactancePu, totalP, totalQ, sBaseMva);
            ApplyIslandVoltagesAndLoads(islandOrder, vPu);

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
            xfmr.CirculatingCurrentAmps = 0.0;
            xfmr.CirculatingReactivePowerMvar = 0.0;

            // Build BFS spanning tree from xfmr.SecondaryNodeId to accumulate branch currents cleanly
            List<string> treeOrder = new List<string> { xfmr.SecondaryNodeId };
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { xfmr.SecondaryNodeId };
            Dictionary<string, string> parentNode = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, SwitchDevice> parentSwitch = new Dictionary<string, SwitchDevice>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(xfmr.SecondaryNodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && _nodes[nextId].State == EnergizationState.Energized13kV && visited.Add(nextId))
                    {
                        parentNode[nextId] = currentId;
                        parentSwitch[nextId] = sw;
                        treeOrder.Add(nextId);
                        queue.Enqueue(nextId);
                    }
                }
            }

            Dictionary<string, double> subtreeP = new Dictionary<string, double>(StringComparer.Ordinal);
            Dictionary<string, double> subtreeQ = new Dictionary<string, double>(StringComparer.Ordinal);

            foreach (string nodeId in treeOrder)
            {
                BusNode node = _nodes[nodeId];
                subtreeP[nodeId] = node.ActivePowerMw;
                subtreeQ[nodeId] = node.ReactivePowerMvar;
            }

            for (int i = treeOrder.Count - 1; i >= 1; i--)
            {
                string nodeId = treeOrder[i];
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

        private void SolveParallelTransformerIsland(
            List<TransformerDevice> activeTransformers,
            List<string> islandOrder,
            HashSet<string> islandSet,
            double totalP,
            double totalQ)
        {
            int count = activeTransformers.Count;
            double sBaseMva = activeTransformers[0].RatedPowerMva;

            double sumE = 0.0;
            double sumR = 0.0;
            double sumX = 0.0;
            double[] ePuList = new double[count];

            for (int i = 0; i < count; i++)
            {
                TransformerDevice xfmr = activeTransformers[i];
                double ePu = _nodes[xfmr.PrimaryNodeId].VoltagePu * xfmr.SecondaryBoostFactor;
                ePuList[i] = ePu;
                sumE += ePu;
                sumR += xfmr.ResistancePu;
                sumX += xfmr.ReactancePu;
            }

            double eEq = sumE / count;
            double rEq = (sumR / count) / count;
            double xEq = (sumX / count) / count;

            double vPu = SolveBusVoltagePu(eEq, rEq, xEq, totalP, totalQ, sBaseMva);
            ApplyIslandVoltagesAndLoads(islandOrder, vPu);

            double lvVoltageKv = Math.Max(0.001, vPu * activeTransformers[0].NominalSecondaryKv);
            double iBaseLvAmps = (sBaseMva * 1000.0) / (Sqrt3 * activeTransformers[0].NominalSecondaryKv);
            double maxCircAmps = 0.0;

            Dictionary<string, double> xfmrPBySecondary = new Dictionary<string, double>(StringComparer.Ordinal);
            Dictionary<string, double> xfmrQBySecondary = new Dictionary<string, double>(StringComparer.Ordinal);

            for (int i = 0; i < count; i++)
            {
                TransformerDevice xfmr = activeTransformers[i];
                double deltaE = ePuList[i] - eEq;
                double circAmps = (Math.Abs(deltaE) / xfmr.ImpedancePu) * iBaseLvAmps;
                double qCircMvar = (deltaE / xfmr.ImpedancePu) * vPu * sBaseMva;

                double pXfmr = totalP / count;
                double qXfmr = (totalQ / count) + qCircMvar;
                double sXfmr = Math.Sqrt((pXfmr * pXfmr) + (qXfmr * qXfmr));

                double secAmps = sXfmr > 0.0 ? (sXfmr * 1000.0) / (Sqrt3 * lvVoltageKv) : 0.0;
                double priAmps = secAmps / xfmr.EffectiveTurnsRatio;

                xfmr.ActivePowerMw = pXfmr;
                xfmr.ReactivePowerMvar = qXfmr;
                xfmr.LoadingMva = sXfmr;
                xfmr.LoadingPercent = (sXfmr / xfmr.RatedPowerMva) * 100.0;
                xfmr.SecondaryCurrentAmps = secAmps;
                xfmr.PrimaryCurrentAmps = priAmps;
                xfmr.CirculatingCurrentAmps = circAmps;
                xfmr.CirculatingReactivePowerMvar = qCircMvar;

                if (circAmps > maxCircAmps)
                {
                    maxCircAmps = circAmps;
                }

                xfmrPBySecondary[xfmr.SecondaryNodeId] = pXfmr;
                xfmrQBySecondary[xfmr.SecondaryNodeId] = qXfmr;
            }

            CirculatingCurrentAmps = Math.Max(CirculatingCurrentAmps, maxCircAmps);

            // Set closed switch currents inside the parallel MV island
            foreach (string nodeId in islandOrder)
            {
                foreach (SwitchDevice sw in _switchesByNode[nodeId])
                {
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    // Process each switch once
                    if (!string.Equals(sw.FromNodeId, nodeId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    BusNode fromNode = _nodes[sw.FromNodeId];
                    BusNode toNode = _nodes[sw.ToNodeId];

                    if (!islandSet.Contains(fromNode.Id) || !islandSet.Contains(toNode.Id))
                    {
                        continue;
                    }

                    // Transformer secondary breaker (NODE_TR*_LV <-> BUS_*_13KV)
                    if (xfmrPBySecondary.ContainsKey(fromNode.Id) || xfmrPBySecondary.ContainsKey(toNode.Id))
                    {
                        string secId = xfmrPBySecondary.ContainsKey(fromNode.Id) ? fromNode.Id : toNode.Id;
                        double pSec = xfmrPBySecondary[secId];
                        double qSec = xfmrQBySecondary[secId];
                        double sSec = Math.Sqrt((pSec * pSec) + (qSec * qSec));
                        sw.CurrentAmps = sSec > 0.0 ? (sSec * 1000.0) / (Sqrt3 * lvVoltageKv) : 0.0;
                        continue;
                    }

                    // Feeder breaker (BUS_*_13KV <-> NODE_F*)
                    if (fromNode.HasReactiveOrActiveLoad || toNode.HasReactiveOrActiveLoad)
                    {
                        BusNode loadNode = toNode.HasReactiveOrActiveLoad ? toNode : fromNode;
                        double sLoad = Math.Sqrt((loadNode.ActivePowerMw * loadNode.ActivePowerMw)
                                                 + (loadNode.ReactivePowerMvar * loadNode.ReactivePowerMvar));
                        sw.CurrentAmps = sLoad > 0.0 ? (sLoad * 1000.0) / (Sqrt3 * lvVoltageKv) : 0.0;
                        continue;
                    }

                    // Bus-tie breaker (e.g., 52-T connecting BUS_A_13KV <-> BUS_B_13KV):
                    // Compute net complex power flowing from FromNodeId side to ToNodeId side
                    ComputeBusTieFlow(sw, lvVoltageKv);
                }
            }
        }

        private void ComputeBusTieFlow(SwitchDevice busTie, double lvVoltageKv)
        {
            // BFS from busTie.FromNodeId without crossing busTie itself
            HashSet<string> sideNodes = new HashSet<string>(StringComparer.Ordinal) { busTie.FromNodeId };
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(busTie.FromNodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();
                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed || ReferenceEquals(sw, busTie) || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId != null && _nodes[nextId].State == EnergizationState.Energized13kV && sideNodes.Add(nextId))
                    {
                        queue.Enqueue(nextId);
                    }
                }
            }

            double netP = 0.0;
            double netQ = 0.0;

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                if (xfmr.IsEnergized && sideNodes.Contains(xfmr.SecondaryNodeId))
                {
                    netP += xfmr.ActivePowerMw;
                    netQ += xfmr.ReactivePowerMvar;
                }
            }

            foreach (string nodeId in sideNodes)
            {
                BusNode node = _nodes[nodeId];
                netP -= node.ActivePowerMw;
                netQ -= node.ReactivePowerMvar;
            }

            double sTieMva = Math.Sqrt((netP * netP) + (netQ * netQ));
            busTie.CurrentAmps = sTieMva > 0.0 ? (sTieMva * 1000.0) / (Sqrt3 * lvVoltageKv) : 0.0;
        }

        private void ApplyIslandVoltagesAndLoads(List<string> islandOrder, double vPu)
        {
            foreach (string nodeId in islandOrder)
            {
                BusNode node = _nodes[nodeId];
                node.VoltagePu = vPu;
                node.VoltageKv = vPu * node.NominalVoltageKv;

                if (node.HasReactiveOrActiveLoad)
                {
                    node.ActivePowerMw = node.LoadActivePowerMw;
                    node.ReactivePowerMvar = node.GetNominalReactivePowerMvar();
                }
            }
        }

        private static double SolveBusVoltagePu(
            double ePu,
            double rPu,
            double xPu,
            double totalP,
            double totalQ,
            double sBaseMva)
        {
            double vPu = ePu;
            if (Math.Abs(totalP) <= 1e-9 && Math.Abs(totalQ) <= 1e-9)
            {
                return vPu;
            }

            double pPu = totalP / sBaseMva;
            double qPu = totalQ / sBaseMva;

            for (int i = 0; i < LoadFlowIterations; i++)
            {
                double safeV = Math.Max(0.1, vPu);
                double dvReal = ((pPu * rPu) + (qPu * xPu)) / safeV;
                double dvImag = ((pPu * xPu) - (qPu * rPu)) / safeV;
                double radicand = Math.Max(0.01, (ePu * ePu) - (dvImag * dvImag));
                vPu = Math.Max(0.05, Math.Sqrt(radicand) - dvReal);
            }

            return vPu;
        }

        private void AccumulateHvBranchCurrents()
        {
            HashSet<string> visitedHvNodes = new HashSet<string>(StringComparer.Ordinal);

            foreach (BusNode seed in _nodes.Values)
            {
                if (seed.State != EnergizationState.Energized69kV || !visitedHvNodes.Add(seed.Id))
                {
                    continue;
                }

                List<string> islandOrder = new List<string> { seed.Id };
                HashSet<string> islandSet = new HashSet<string>(StringComparer.Ordinal) { seed.Id };
                List<BusNode> sources = new List<BusNode>();
                Queue<string> queue = new Queue<string>();
                queue.Enqueue(seed.Id);

                while (queue.Count > 0)
                {
                    string currentId = queue.Dequeue();
                    BusNode currentNode = _nodes[currentId];
                    if (currentNode.IsSource)
                    {
                        sources.Add(currentNode);
                    }

                    foreach (SwitchDevice sw in _switchesByNode[currentId])
                    {
                        if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                        {
                            continue;
                        }

                        string nextId = sw.GetOtherNodeId(currentId);
                        if (nextId != null && _nodes[nextId].State == EnergizationState.Energized69kV && islandSet.Add(nextId))
                        {
                            visitedHvNodes.Add(nextId);
                            islandOrder.Add(nextId);
                            queue.Enqueue(nextId);
                        }
                    }
                }

                if (sources.Count == 1)
                {
                    AccumulateSingleSourceHvIsland(sources[0].Id);
                }
                else if (sources.Count > 1)
                {
                    AccumulateDualSourceHvIsland(islandOrder, islandSet, sources);
                }
            }
        }

        private void AccumulateSingleSourceHvIsland(string sourceNodeId)
        {
            List<string> hvOrder = new List<string> { sourceNodeId };
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal) { sourceNodeId };
            Dictionary<string, string> parentNode = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, SwitchDevice> parentSwitch = new Dictionary<string, SwitchDevice>(StringComparer.Ordinal);
            Queue<string> queue = new Queue<string>();
            queue.Enqueue(sourceNodeId);

            while (queue.Count > 0)
            {
                string currentId = queue.Dequeue();

                foreach (SwitchDevice sw in _switchesByNode[currentId])
                {
                    if (!sw.IsClosed || sw.DeviceType == SwitchDeviceType.DcBreaker)
                    {
                        continue;
                    }

                    string nextId = sw.GetOtherNodeId(currentId);
                    if (nextId == null || _nodes[nextId].State != EnergizationState.Energized69kV)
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

        private void AccumulateDualSourceHvIsland(
            List<string> islandOrder,
            HashSet<string> islandSet,
            List<BusNode> sources)
        {
            double totalHvAmps = 0.0;
            Dictionary<string, double> xfmrPrimaryAmps = new Dictionary<string, double>(StringComparer.Ordinal);

            foreach (TransformerDevice xfmr in _transformers.Values)
            {
                if (xfmr.IsEnergized && islandSet.Contains(xfmr.PrimaryNodeId))
                {
                    totalHvAmps += xfmr.PrimaryCurrentAmps;
                    xfmrPrimaryAmps[xfmr.PrimaryNodeId] = xfmr.PrimaryCurrentAmps;
                }
            }

            double perSourceAmps = totalHvAmps / sources.Count;

            foreach (string nodeId in islandOrder)
            {
                foreach (SwitchDevice sw in _switchesByNode[nodeId])
                {
                    if (!sw.IsClosed || !string.Equals(sw.FromNodeId, nodeId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    BusNode fromNode = _nodes[sw.FromNodeId];
                    BusNode toNode = _nodes[sw.ToNodeId];
                    if (!islandSet.Contains(fromNode.Id) || !islandSet.Contains(toNode.Id))
                    {
                        continue;
                    }

                    if (fromNode.IsSource || toNode.IsSource)
                    {
                        sw.CurrentAmps = perSourceAmps;
                    }
                    else if (xfmrPrimaryAmps.ContainsKey(fromNode.Id) || xfmrPrimaryAmps.ContainsKey(toNode.Id))
                    {
                        string priId = xfmrPrimaryAmps.ContainsKey(fromNode.Id) ? fromNode.Id : toNode.Id;
                        sw.CurrentAmps = xfmrPrimaryAmps[priId];
                    }
                    else
                    {
                        // Bus sectionalizer (89-S): carries imbalance between source supply and local bay transformer
                        double fromBayLoad = SumAttachedBreakerPrimaryAmps(fromNode.Id, xfmrPrimaryAmps);
                        sw.CurrentAmps = Math.Abs(perSourceAmps - fromBayLoad);
                    }
                }
            }
        }

        private double SumAttachedBreakerPrimaryAmps(string hvLineNodeId, Dictionary<string, double> xfmrPrimaryAmps)
        {
            double sum = 0.0;
            foreach (SwitchDevice sw in _switchesByNode[hvLineNodeId])
            {
                if (!sw.IsClosed || sw.DeviceType != SwitchDeviceType.CircuitBreaker)
                {
                    continue;
                }

                string other = sw.GetOtherNodeId(hvLineNodeId);
                if (other != null && xfmrPrimaryAmps.TryGetValue(other, out double amps))
                {
                    sum += amps;
                }
            }

            return sum;
        }

        private void ComputePhasorTelemetry()
        {
            // 1. Bus voltage phasors (Dyn1: 69 kV = 0 deg, 13.8 kV = -30 deg)
            foreach (BusNode node in _nodes.Values)
            {
                if (node.State == EnergizationState.Energized69kV)
                {
                    node.VoltagePhasor = PhasorReading.FromPhaseA(node.VoltageKv, 0.0, 1.0, false);
                }
                else if (node.State == EnergizationState.Energized13kV)
                {
                    node.VoltagePhasor = PhasorReading.FromPhaseA(node.VoltageKv, -30.0, 1.0, false);
                }
                else
                {
                    node.VoltagePhasor = PhasorReading.Zero();
                }

                double maxBranchAmps = 0.0;
                foreach (SwitchDevice sw in _switchesByNode[node.Id])
                {
                    if (sw.IsClosed && sw.CurrentAmps > maxBranchAmps)
                    {
                        maxBranchAmps = sw.CurrentAmps;
                    }
                }
                node.BusCurrentAmps = maxBranchAmps;
            }

            // 2. Switch current phasors & power factor
            foreach (SwitchDevice sw in _switches.Values)
            {
                if (!sw.IsClosed || sw.CurrentAmps <= 1e-6)
                {
                    sw.CurrentPhasor = PhasorReading.Zero();
                    sw.PowerFactor = 1.0;
                    continue;
                }

                BusNode fromNode = _nodes[sw.FromNodeId];
                BusNode toNode = _nodes[sw.ToNodeId];
                bool isMv = fromNode.State == EnergizationState.Energized13kV || toNode.State == EnergizationState.Energized13kV;
                double vAngle = isMv ? -30.0 : 0.0;

                double pf = 0.90;
                bool isLeading = false;

                if (isMv && (fromNode.HasReactiveOrActiveLoad || toNode.HasReactiveOrActiveLoad))
                {
                    BusNode loadNode = toNode.HasReactiveOrActiveLoad ? toNode : fromNode;
                    double p = loadNode.ActivePowerMw;
                    double q = loadNode.ReactivePowerMvar;
                    double s = Math.Sqrt((p * p) + (q * q));
                    if (s > 1e-9)
                    {
                        pf = Math.Max(0.0, Math.Min(1.0, p / s));
                        isLeading = q < 0.0;
                    }
                }

                double phiDeg = Math.Acos(Math.Max(0.0, Math.Min(1.0, pf))) * (180.0 / Math.PI);
                double iAngle = isLeading ? (vAngle + phiDeg) : (vAngle - phiDeg);
                sw.PowerFactor = pf;
                sw.CurrentPhasor = PhasorReading.FromPhaseA(sw.CurrentAmps, iAngle, pf, isLeading);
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
