namespace SELab.Sim
{
    /// <summary>
    /// Outcome of an interlock safety check prior to operating a switching device.
    /// </summary>
    public sealed class InterlockResult
    {
        public bool IsAllowed { get; }
        public bool WouldTriggerFault { get; }
        public bool IsBypassable { get; }
        public FaultType? PotentialFaultType { get; }
        public string DeviceId { get; }
        public SwitchState RequestedState { get; }
        public string Reason { get; }
        public string EngineeringExplanation { get; }

        private InterlockResult(
            bool isAllowed,
            FaultType? potentialFaultType,
            string deviceId,
            SwitchState requestedState,
            string reason,
            string engineeringExplanation,
            bool isBypassable)
        {
            IsAllowed = isAllowed;
            PotentialFaultType = potentialFaultType;
            WouldTriggerFault = potentialFaultType.HasValue;
            IsBypassable = isBypassable;
            DeviceId = deviceId ?? string.Empty;
            RequestedState = requestedState;
            Reason = reason ?? string.Empty;
            EngineeringExplanation = engineeringExplanation ?? string.Empty;
        }

        public static InterlockResult Allow(string deviceId, SwitchState requestedState)
        {
            return new InterlockResult(
                isAllowed: true,
                potentialFaultType: null,
                deviceId: deviceId,
                requestedState: requestedState,
                reason: string.Empty,
                engineeringExplanation: string.Empty,
                isBypassable: true);
        }

        public static InterlockResult Block(
            string deviceId,
            SwitchState requestedState,
            FaultType? potentialFaultType,
            string reason,
            string engineeringExplanation,
            bool isBypassable = true)
        {
            return new InterlockResult(
                isAllowed: false,
                potentialFaultType: potentialFaultType,
                deviceId: deviceId,
                requestedState: requestedState,
                reason: reason,
                engineeringExplanation: engineeringExplanation,
                isBypassable: isBypassable);
        }
    }
}
