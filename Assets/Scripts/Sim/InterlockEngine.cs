using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Evaluates substation switching interlocks according to SPEC.md safety rules.
    /// Supports both Slice 1 single-bay and Slice 2 dual-transformer topologies symmetrically.
    /// </summary>
    public sealed class InterlockEngine
    {
        public const double DisconnectorCurrentThresholdAmps = 0.5;

        public InterlockResult Evaluate(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState,
            OperationOrigin origin = OperationOrigin.RemotePanel)
        {
            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }

            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            if (device.IsLockedOut)
            {
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    null,
                    $"Blocked: '{device.Id}' is LOCKED OUT (LOTO padlock applied).",
                    "Lockout/Tagout (LOTO) is a physical safety lock preventing energization or state change during maintenance. " +
                    "Remove the personal LOTO padlock ([L]) only after verifying all work permits are cleared.",
                    isBypassable: false);
            }

            if (device.DeviceType == SwitchDeviceType.CircuitBreaker)
            {
                if (origin == OperationOrigin.LocalYard && device.ControlMode == ControlMode.Remote)
                {
                    return InterlockResult.Block(
                        device.Id,
                        targetState,
                        null,
                        $"Blocked: '{device.Id}' is in REMOTE mode — operate from Control House panel or press [M] for LOCAL.",
                        "ANSI 43-LR selector switch is in REMOTE (SCADA/Control House). Yard local pushbuttons are disabled while in REMOTE to prevent conflicting commands.",
                        isBypassable: false);
                }

                if (origin == OperationOrigin.RemotePanel && device.ControlMode == ControlMode.Local)
                {
                    return InterlockResult.Block(
                        device.Id,
                        targetState,
                        null,
                        $"Blocked: '{device.Id}' is in LOCAL mode — switch 43-LR to REMOTE before operating from panel.",
                        "ANSI 43-LR selector switch is in LOCAL (yard maintenance). Remote Control House trip/close commands are locked out until returned to REMOTE.",
                        isBypassable: false);
                }
            }

            switch (device.DeviceType)
            {
                case SwitchDeviceType.Disconnector:
                    return EvaluateDisconnector(engine, device, targetState);

                case SwitchDeviceType.EarthingSwitch:
                    return EvaluateEarthingSwitch(engine, device, targetState);

                case SwitchDeviceType.CircuitBreaker:
                    return EvaluateCircuitBreaker(engine, device, targetState);

                case SwitchDeviceType.DcBreaker:
                    return InterlockResult.Allow(device.Id, targetState);

                default:
                    return InterlockResult.Allow(device.Id, targetState);
            }
        }

        private static InterlockResult EvaluateDisconnector(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
            if (IsBusSectionalizer(engine, device))
            {
                return EvaluateBusSectionalizer(engine, device, targetState);
            }

            SwitchDevice closedSeriesBreaker = FindClosedSeriesBreaker(engine, device);
            bool hasLoadCurrent = device.CurrentAmps > DisconnectorCurrentThresholdAmps;

            if (closedSeriesBreaker == null && !hasLoadCurrent)
            {
                return InterlockResult.Allow(device.Id, targetState);
            }

            bool eitherTerminalLive = IsNodeEnergized(engine, device.FromNodeId)
                || IsNodeEnergized(engine, device.ToNodeId);

            FaultType? potentialFault = (hasLoadCurrent || (closedSeriesBreaker != null && eitherTerminalLive))
                ? FaultType.ArcFlashDisconnector
                : (FaultType?)null;

            string breakerName = closedSeriesBreaker != null ? closedSeriesBreaker.Id : "series breaker";
            string reason = closedSeriesBreaker != null
                ? $"Blocked: Cannot operate disconnector '{device.Id}' while '{breakerName}' is CLOSED (current: {device.CurrentAmps:F2} A)."
                : $"Blocked: Cannot operate disconnector '{device.Id}' under load ({device.CurrentAmps:F2} A > {DisconnectorCurrentThresholdAmps:F1} A).";

            string explanation =
                "ANSI 89 air-break disconnectors have no arc-interruption chamber (unlike SF6/vacuum breakers). " +
                "Opening or closing a disconnector under load draws a sustained phase-to-phase/ground arc flash. " +
                $"Open '{breakerName}' first to reduce current to <= {DisconnectorCurrentThresholdAmps:F1} A.";

            return InterlockResult.Block(device.Id, targetState, potentialFault, reason, explanation);
        }

        private static InterlockResult EvaluateBusSectionalizer(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
            if (targetState == SwitchState.Open)
            {
                if (device.CurrentAmps <= DisconnectorCurrentThresholdAmps)
                {
                    return InterlockResult.Allow(device.Id, targetState);
                }

                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    FaultType.ArcFlashDisconnector,
                    $"Blocked: Cannot open bus sectionalizer '{device.Id}' while carrying {device.CurrentAmps:F2} A.",
                    $"HV sectionalizer '{device.Id}' is an air-break disconnector and cannot interrupt transfer current > {DisconnectorCurrentThresholdAmps:F1} A. " +
                    "Equalize or shed load (open downstream 52-L* / 52-T* breaker) before opening 89-S.");
            }

            // Closing 89-S
            bool fromGrounded = IsNodeGroundedOrEarthed(engine, device.FromNodeId);
            bool toGrounded = IsNodeGroundedOrEarthed(engine, device.ToNodeId);
            bool fromLive = IsNodeEnergized(engine, device.FromNodeId);
            bool toLive = IsNodeEnergized(engine, device.ToNodeId);

            if (fromGrounded || toGrounded)
            {
                bool createsGroundFault = (fromGrounded && toLive) || (toGrounded && fromLive);
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    createsGroundFault ? FaultType.BoltedGroundFault : (FaultType?)null,
                    $"Blocked: Cannot close sectionalizer '{device.Id}' onto a grounded HV section.",
                    "Remove all protective earthing switches before closing the 69 kV bus sectionalizer.");
            }

            if (WouldMakeSignificantCurrentAcrossSectionalizer(engine, device, out double estimatedAmps))
            {
                bool energized = fromLive || toLive;
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    energized ? FaultType.ArcFlashDisconnector : (FaultType?)null,
                    $"Blocked: Closing '{device.Id}' would make ~{estimatedAmps:F1} A across an air-break disconnector.",
                    $"ANSI 89 sectionalizers cannot make or break load current > {DisconnectorCurrentThresholdAmps:F1} A. " +
                    "Open the receiving bay's 52-L* breaker (or match bay loading) before closing 89-S.");
            }

            return InterlockResult.Allow(device.Id, targetState);
        }

        private static InterlockResult EvaluateEarthingSwitch(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
            if (targetState != SwitchState.Closed)
            {
                return InterlockResult.Allow(device.Id, targetState);
            }

            string busNodeId = ResolveNonGroundNodeId(engine, device);
            bool busEnergized = IsNodeEnergized(engine, busNodeId);

            if (busEnergized)
            {
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    FaultType.BoltedGroundFault,
                    $"Blocked: Cannot close earthing switch '{device.Id}' onto energized bus '{busNodeId}'.",
                    "Closing an earthing switch onto an energized conductor creates an immediate bolted three-phase-to-ground short circuit. " +
                    "Verify the bus is de-energized with a Voltage Detector and all isolating devices are OPEN before earthing.");
            }

            List<string> unisolatedSwitches = CollectUnisolatedBaySwitches(engine, busNodeId);

            if (unisolatedSwitches.Count > 0)
            {
                string pendingList = string.Join(", ", unisolatedSwitches);
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    null,
                    $"Blocked: Cannot close earthing switch '{device.Id}' until {pendingList} are OPEN.",
                    "Two-sided isolation is mandatory before applying protective grounds. " +
                    $"Ensure HV breaker/disconnectors and LV backfeed breaker are all OPEN so '{busNodeId}' cannot be re-energized.");
            }

            return InterlockResult.Allow(device.Id, targetState);
        }

        private static InterlockResult EvaluateCircuitBreaker(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
            if (!engine.IsDcControlPowerAvailable)
            {
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    null,
                    $"Blocked: Cannot operate breaker '{device.Id}' — 125 V DC control power is unavailable (DC-MAIN is OPEN).",
                    "Circuit breaker (ANSI 52) trip and close coils require 125 V DC station battery power to actuate. " +
                    "Close DC-MAIN to restore control power. Manual disconnectors (89-*, 89G-*) can still be operated locally.",
                    isBypassable: false);
            }

            if (targetState != SwitchState.Closed)
            {
                return InterlockResult.Allow(device.Id, targetState);
            }

            // ANSI 86T Lockout: cannot re-close onto a transformer with an active internal 87T/63 fault
            foreach (TransformerDevice xfmr in engine.Transformers.Values)
            {
                if (!xfmr.HasInternalFault)
                {
                    continue;
                }

                if (string.Equals(device.FromNodeId, xfmr.PrimaryNodeId, StringComparison.Ordinal)
                    || string.Equals(device.ToNodeId, xfmr.PrimaryNodeId, StringComparison.Ordinal)
                    || string.Equals(device.FromNodeId, xfmr.SecondaryNodeId, StringComparison.Ordinal)
                    || string.Equals(device.ToNodeId, xfmr.SecondaryNodeId, StringComparison.Ordinal))
                {
                    return InterlockResult.Block(
                        device.Id,
                        targetState,
                        FaultType.TransformerDifferential87T,
                        $"Blocked: '{device.Id}' locked out by ANSI 86T ({xfmr.Id} has active 87T/63 internal fault).",
                        $"A transformer differential (87T) or Buchholz (63) trip latches lockout relay 86T until the fault is cleared on Panel 4. Clear injected faults before re-energizing '{xfmr.Id}'.",
                        isBypassable: false);
                }
            }

            // ANSI 25 Synchrocheck on Bus-Tie Breaker 52-T when paralleling two live buses
            if (string.Equals(device.Id, "52-T", StringComparison.Ordinal)
                && !engine.ProtectionRelays.EvaluateSynchrocheck(engine, out double deltaPu, out double deltaPct))
            {
                string detail = $"Bus A vs Bus B ΔV = {deltaPct:F2}% (> 3.5% limit)";
                engine.Annunciator.LatchTripAlarm("ALM_25_SYNC", detail);

                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    null,
                    $"Blocked (ANSI 25 Synchrocheck): Cannot close '52-T' — Bus A/B voltage mismatch is {deltaPct:F2}% (> 3.5%).",
                    "ANSI 25 Synchrocheck prevents paralleling two live buses with > 3.5% voltage difference (> 2 OLTC tap steps). " +
                    "Match TR-1 and TR-2 OLTC tap positions before closing 52-T to prevent excessive circulating reactive current.",
                    isBypassable: true);
            }

            bool fromGrounded = IsNodeGroundedOrEarthed(engine, device.FromNodeId);
            bool toGrounded = IsNodeGroundedOrEarthed(engine, device.ToNodeId);

            if (!fromGrounded && !toGrounded)
            {
                return InterlockResult.Allow(device.Id, targetState);
            }

            bool oppositeLive = (fromGrounded && IsNodeEnergized(engine, device.ToNodeId))
                || (toGrounded && IsNodeEnergized(engine, device.FromNodeId));

            FaultType? potentialFault = oppositeLive ? FaultType.BoltedGroundFault : (FaultType?)null;
            string groundedSide = fromGrounded ? device.FromNodeId : device.ToNodeId;

            return InterlockResult.Block(
                device.Id,
                targetState,
                potentialFault,
                $"Blocked: Cannot close breaker '{device.Id}' onto grounded node '{groundedSide}'.",
                "Closing a circuit breaker onto an applied earthing switch creates a direct bolted fault to ground. " +
                "Remove all protective grounds before re-closing the breaker.");
        }

        private static bool IsBusSectionalizer(SubstationEngine engine, SwitchDevice device)
        {
            if (string.Equals(device.Id, "89-S", StringComparison.Ordinal))
            {
                return true;
            }

            if (engine.TryGetNode(device.FromNodeId, out BusNode fromNode)
                && engine.TryGetNode(device.ToNodeId, out BusNode toNode))
            {
                return !fromNode.IsSource && !toNode.IsSource && !fromNode.IsGround && !toNode.IsGround;
            }

            return false;
        }

        private static bool WouldMakeSignificantCurrentAcrossSectionalizer(
            SubstationEngine engine,
            SwitchDevice sectionalizer,
            out double estimatedAmps)
        {
            estimatedAmps = 0.0;

            bool fromLive = IsNodeEnergized(engine, sectionalizer.FromNodeId);
            bool toLive = IsNodeEnergized(engine, sectionalizer.ToNodeId);

            if (!fromLive && !toLive)
            {
                return false;
            }

            // If one side is dead and has a closed HV breaker to a transformer feeding an energized/loaded LV side,
            // closing 89-S would pick up load current across the disconnector.
            if (fromLive ^ toLive)
            {
                string deadSide = fromLive ? sectionalizer.ToNodeId : sectionalizer.FromNodeId;
                foreach (SwitchDevice sw in engine.Switches.Values)
                {
                    if (sw.DeviceType == SwitchDeviceType.CircuitBreaker
                        && sw.IsClosed
                        && (string.Equals(sw.FromNodeId, deadSide, StringComparison.Ordinal)
                            || string.Equals(sw.ToNodeId, deadSide, StringComparison.Ordinal)))
                    {
                        estimatedAmps = Math.Max(sw.CurrentAmps, 10.0);
                        return true;
                    }
                }

                return false;
            }

            // Both sides live: closing 89-S parallels the two 69 kV sources, carrying half the HV bay load difference.
            double iFrom = SumConnectedHvBreakerCurrent(engine, sectionalizer.FromNodeId);
            double iTo = SumConnectedHvBreakerCurrent(engine, sectionalizer.ToNodeId);
            estimatedAmps = 0.5 * Math.Abs(iFrom - iTo);
            return estimatedAmps > DisconnectorCurrentThresholdAmps;
        }

        private static double SumConnectedHvBreakerCurrent(SubstationEngine engine, string hvNodeId)
        {
            double sum = 0.0;
            foreach (SwitchDevice sw in engine.Switches.Values)
            {
                if (sw.DeviceType == SwitchDeviceType.CircuitBreaker
                    && sw.IsClosed
                    && (string.Equals(sw.FromNodeId, hvNodeId, StringComparison.Ordinal)
                        || string.Equals(sw.ToNodeId, hvNodeId, StringComparison.Ordinal)))
                {
                    sum += sw.CurrentAmps;
                }
            }
            return sum;
        }

        private static List<string> CollectUnisolatedBaySwitches(SubstationEngine engine, string hvBusNodeId)
        {
            List<string> unisolated = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            // 1. HV circuit breakers connected to hvBusNodeId (e.g., 52-L1 or 52-L2)
            foreach (SwitchDevice hvBreaker in engine.Switches.Values)
            {
                if (hvBreaker.DeviceType != SwitchDeviceType.CircuitBreaker)
                {
                    continue;
                }

                string otherNode = hvBreaker.GetOtherNodeId(hvBusNodeId);
                if (otherNode == null)
                {
                    continue;
                }

                if (hvBreaker.IsClosed && seen.Add(hvBreaker.Id))
                {
                    unisolated.Add(hvBreaker.Id);
                }

                // 2. Disconnectors connected to the opposite side of that HV breaker (e.g., 89-L1/89-L2 and 89-S)
                foreach (SwitchDevice disc in engine.Switches.Values)
                {
                    if (disc.DeviceType != SwitchDeviceType.Disconnector || !disc.IsClosed)
                    {
                        continue;
                    }

                    if (disc.GetOtherNodeId(otherNode) != null && seen.Add(disc.Id))
                    {
                        unisolated.Add(disc.Id);
                    }
                }
            }

            // 3. LV backfeed breakers on any transformer whose primary is hvBusNodeId (e.g., 52-T1 or 52-T2)
            foreach (TransformerDevice xfmr in engine.Transformers.Values)
            {
                if (!string.Equals(xfmr.PrimaryNodeId, hvBusNodeId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (SwitchDevice lvBreaker in engine.Switches.Values)
                {
                    if (lvBreaker.DeviceType == SwitchDeviceType.CircuitBreaker
                        && lvBreaker.IsClosed
                        && lvBreaker.GetOtherNodeId(xfmr.SecondaryNodeId) != null
                        && seen.Add(lvBreaker.Id))
                    {
                        unisolated.Add(lvBreaker.Id);
                    }
                }
            }

            return unisolated;
        }

        private static SwitchDevice FindClosedSeriesBreaker(SubstationEngine engine, SwitchDevice disconnector)
        {
            foreach (SwitchDevice candidate in engine.Switches.Values)
            {
                if (candidate.DeviceType == SwitchDeviceType.CircuitBreaker
                    && candidate.IsClosed
                    && SharesNode(disconnector, candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static bool SharesNode(SwitchDevice a, SwitchDevice b)
        {
            return string.Equals(a.FromNodeId, b.FromNodeId, StringComparison.Ordinal)
                || string.Equals(a.FromNodeId, b.ToNodeId, StringComparison.Ordinal)
                || string.Equals(a.ToNodeId, b.FromNodeId, StringComparison.Ordinal)
                || string.Equals(a.ToNodeId, b.ToNodeId, StringComparison.Ordinal);
        }

        private static bool IsNodeEnergized(SubstationEngine engine, string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId) || !engine.TryGetNode(nodeId, out BusNode node))
            {
                return false;
            }

            return node.State == EnergizationState.Energized69kV
                || node.State == EnergizationState.Energized13kV;
        }

        private static bool IsNodeGroundedOrEarthed(SubstationEngine engine, string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                return false;
            }

            if (engine.TryGetNode(nodeId, out BusNode node) && node.State == EnergizationState.Grounded)
            {
                return true;
            }

            foreach (SwitchDevice sw in engine.Switches.Values)
            {
                if (sw.DeviceType == SwitchDeviceType.EarthingSwitch
                    && sw.IsClosed
                    && (string.Equals(sw.FromNodeId, nodeId, StringComparison.Ordinal)
                        || string.Equals(sw.ToNodeId, nodeId, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        private static string ResolveNonGroundNodeId(SubstationEngine engine, SwitchDevice earthingSwitch)
        {
            if (engine.TryGetNode(earthingSwitch.FromNodeId, out BusNode fromNode) && !fromNode.IsGround)
            {
                return fromNode.Id;
            }

            return earthingSwitch.ToNodeId;
        }
    }
}
