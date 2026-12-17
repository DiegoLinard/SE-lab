using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Educational post-mortem record emitted when an electrical fault occurs (e.g., bypassed interlock).
    /// </summary>
    public sealed class FaultEvent
    {
        public FaultType FaultType { get; }
        public string TriggeringDeviceId { get; }
        public SwitchState AttemptedState { get; }
        public string FaultLocationNodeId { get; }
        public double FaultCurrentKa { get; }
        public IReadOnlyList<string> TrippedBreakerIds { get; }
        public string Summary { get; }
        public string EngineeringPostMortem { get; }
        public DateTime TimestampUtc { get; }

        public FaultEvent(
            FaultType faultType,
            string triggeringDeviceId,
            SwitchState attemptedState,
            string faultLocationNodeId,
            double faultCurrentKa,
            IReadOnlyList<string> trippedBreakerIds,
            string summary,
            string engineeringPostMortem,
            DateTime? timestampUtc = null)
        {
            FaultType = faultType;
            TriggeringDeviceId = triggeringDeviceId ?? string.Empty;
            AttemptedState = attemptedState;
            FaultLocationNodeId = faultLocationNodeId ?? string.Empty;
            FaultCurrentKa = Math.Max(0.0, faultCurrentKa);
            TrippedBreakerIds = trippedBreakerIds ?? Array.Empty<string>();
            Summary = summary ?? string.Empty;
            EngineeringPostMortem = engineeringPostMortem ?? string.Empty;
            TimestampUtc = timestampUtc ?? DateTime.UtcNow;
        }
    }
}
