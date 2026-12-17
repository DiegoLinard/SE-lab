using System;

namespace SELab.Sim
{
    /// <summary>
    /// Represents a topological electrical bus or terminal node.
    /// </summary>
    public sealed class BusNode
    {
        public string Id { get; }
        public string DisplayName { get; }
        public double NominalVoltageKv { get; }
        public bool IsSource { get; }
        public double SourceVoltagePu { get; }
        public bool IsGround { get; }
        public double LoadActivePowerMw { get; }
        public double LoadPowerFactor { get; }
        public double FixedReactivePowerMvar { get; }
        public bool IsDc { get; }
        public double RatedCurrentAmps { get; }
        public bool HasLooseClampFault { get; set; }

        public bool HasReactiveOrActiveLoad => LoadActivePowerMw > 0.0 || Math.Abs(FixedReactivePowerMvar) > 1e-9;

        public EnergizationState State { get; internal set; }
        public double VoltageKv { get; internal set; }
        public double VoltagePu { get; internal set; }
        public double ActivePowerMw { get; internal set; }
        public double ReactivePowerMvar { get; internal set; }
        public double BusCurrentAmps { get; internal set; }
        public double TemperatureC { get; internal set; } = ThermalModel.AmbientTemperatureC;
        public PhasorReading VoltagePhasor { get; internal set; } = PhasorReading.Zero();

        public BusNode(
            string id,
            string displayName,
            double nominalVoltageKv,
            bool isSource = false,
            double sourceVoltagePu = 1.0,
            bool isGround = false,
            double loadActivePowerMw = 0.0,
            double loadPowerFactor = 1.0,
            double fixedReactivePowerMvar = 0.0,
            bool isDc = false,
            double ratedCurrentAmps = 1250.0,
            bool hasLooseClampFault = false)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("BusNode ID cannot be empty.", nameof(id));
            }

            Id = id;
            DisplayName = displayName ?? id;
            NominalVoltageKv = Math.Max(0.0, nominalVoltageKv);
            IsSource = isSource;
            SourceVoltagePu = isSource ? Math.Max(0.0, sourceVoltagePu) : 0.0;
            IsGround = isGround;
            LoadActivePowerMw = Math.Max(0.0, loadActivePowerMw);
            LoadPowerFactor = Math.Max(0.01, Math.Min(1.0, loadPowerFactor));
            FixedReactivePowerMvar = fixedReactivePowerMvar;
            IsDc = isDc;
            RatedCurrentAmps = Math.Max(1.0, ratedCurrentAmps);
            HasLooseClampFault = hasLooseClampFault;

            ResetComputedState();
        }

        internal double GetNominalReactivePowerMvar()
        {
            double inductiveQ = LoadActivePowerMw > 0.0
                ? LoadActivePowerMw * Math.Tan(Math.Acos(LoadPowerFactor))
                : 0.0;
            return inductiveQ + FixedReactivePowerMvar;
        }

        internal void ResetComputedState()
        {
            State = IsGround ? EnergizationState.Grounded : EnergizationState.DeEnergized;
            VoltageKv = 0.0;
            VoltagePu = 0.0;
            ActivePowerMw = 0.0;
            ReactivePowerMvar = 0.0;
            BusCurrentAmps = 0.0;
            VoltagePhasor = PhasorReading.Zero();
        }
    }
}
