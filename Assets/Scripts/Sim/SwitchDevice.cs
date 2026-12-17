using System;

namespace SELab.Sim
{
    /// <summary>
    /// Represents a two-terminal switching device (circuit breaker, disconnector, or earthing switch).
    /// </summary>
    public sealed class SwitchDevice
    {
        public string Id { get; }
        public SwitchDeviceType DeviceType { get; }
        public string FromNodeId { get; }
        public string ToNodeId { get; }
        public double RatedCurrentAmps { get; }
        public EquipmentNameplate Nameplate { get; }

        public SwitchState State { get; internal set; }
        public double CurrentAmps { get; internal set; }
        public bool IsLockedOut { get; internal set; }
        public ControlMode ControlMode { get; internal set; }
        public bool HasLooseClampFault { get; set; }
        public double TemperatureC { get; internal set; } = ThermalModel.AmbientTemperatureC;
        public PhasorReading CurrentPhasor { get; internal set; } = PhasorReading.Zero();
        public double PowerFactor { get; internal set; } = 1.0;

        public bool SupportsRemoteControl => DeviceType == SwitchDeviceType.CircuitBreaker;
        public bool IsClosed => State == SwitchState.Closed;
        public bool IsOpen => State == SwitchState.Open;

        public SwitchDevice(
            string id,
            SwitchDeviceType deviceType,
            string fromNodeId,
            string toNodeId,
            SwitchState initialState,
            double ratedCurrentAmps,
            EquipmentNameplate nameplate,
            bool hasLooseClampFault = false)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("SwitchDevice ID cannot be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(fromNodeId))
            {
                throw new ArgumentException("FromNodeId cannot be empty.", nameof(fromNodeId));
            }

            if (string.IsNullOrWhiteSpace(toNodeId))
            {
                throw new ArgumentException("ToNodeId cannot be empty.", nameof(toNodeId));
            }

            Id = id;
            DeviceType = deviceType;
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            State = initialState;
            RatedCurrentAmps = Math.Max(0.0, ratedCurrentAmps);
            Nameplate = nameplate ?? throw new ArgumentNullException(nameof(nameplate));
            HasLooseClampFault = hasLooseClampFault;
            ControlMode = deviceType == SwitchDeviceType.CircuitBreaker ? ControlMode.Remote : ControlMode.Local;
            CurrentAmps = 0.0;
        }

        internal string GetOtherNodeId(string nodeId)
        {
            if (string.Equals(FromNodeId, nodeId, StringComparison.Ordinal))
            {
                return ToNodeId;
            }

            if (string.Equals(ToNodeId, nodeId, StringComparison.Ordinal))
            {
                return FromNodeId;
            }

            return null;
        }
    }
}
