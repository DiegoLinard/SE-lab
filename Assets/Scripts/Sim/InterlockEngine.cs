using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Evaluates substation switching interlocks according to SPEC.md safety rules.
    /// </summary>
    public sealed class InterlockEngine
    {
        public const double DisconnectorCurrentThresholdAmps = 0.5;

        public InterlockResult Evaluate(SubstationEngine engine, SwitchDevice device, SwitchState targetState)
        {
            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }

            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            switch (device.DeviceType)
            {
                case SwitchDeviceType.Disconnector:
                    return EvaluateDisconnector(engine, device, targetState);

                case SwitchDeviceType.EarthingSwitch:
                    return EvaluateEarthingSwitch(engine, device, targetState);

                case SwitchDeviceType.CircuitBreaker:
                    return EvaluateCircuitBreaker(engine, device, targetState);

                default:
                    return InterlockResult.Allow(device.Id, targetState);
            }
        }

        private static InterlockResult EvaluateDisconnector(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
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
                    "Verify the bus is de-energized with a Voltage Detector and all isolating devices (89-L1, 52-L1, 52-T1) are OPEN before earthing.");
            }

            List<string> unisolatedSwitches = new List<string>();
            CheckMustBeOpen(engine, "89-L1", unisolatedSwitches);
            CheckMustBeOpen(engine, "52-L1", unisolatedSwitches);
            CheckMustBeOpen(engine, "52-T1", unisolatedSwitches);

            if (unisolatedSwitches.Count > 0)
            {
                string pendingList = string.Join(", ", unisolatedSwitches);
                return InterlockResult.Block(
                    device.Id,
                    targetState,
                    null,
                    $"Blocked: Cannot close earthing switch '{device.Id}' until {pendingList} are OPEN.",
                    "Two-sided isolation is mandatory before applying protective grounds. " +
                    $"Ensure HV breaker/disconnector (52-L1, 89-L1) and LV backfeed breaker (52-T1) are all OPEN so '{busNodeId}' cannot be re-energized.");
            }

            return InterlockResult.Allow(device.Id, targetState);
        }

        private static InterlockResult EvaluateCircuitBreaker(
            SubstationEngine engine,
            SwitchDevice device,
            SwitchState targetState)
        {
            if (targetState != SwitchState.Closed)
            {
                return InterlockResult.Allow(device.Id, targetState);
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
                "Remove all protective grounds (open 89G-HV) before re-closing the breaker.");
        }

        private static SwitchDevice FindClosedSeriesBreaker(SubstationEngine engine, SwitchDevice disconnector)
        {
            if (engine.TryGetSwitch("52-L1", out SwitchDevice lineBreaker)
                && lineBreaker.IsClosed
                && SharesNode(disconnector, lineBreaker))
            {
                return lineBreaker;
            }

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

        private static void CheckMustBeOpen(SubstationEngine engine, string switchId, List<string> unisolatedSwitches)
        {
            if (engine.TryGetSwitch(switchId, out SwitchDevice sw) && sw.IsClosed)
            {
                unisolatedSwitches.Add(sw.Id);
            }
        }
    }
}
