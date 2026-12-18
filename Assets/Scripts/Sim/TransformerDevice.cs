using System;

namespace SELab.Sim
{
    /// <summary>
    /// Represents a two-winding power transformer with an On-Load Tap Changer (OLTC).
    /// </summary>
    public sealed class TransformerDevice
    {
        public const int MinTap = -8;
        public const int MaxTap = 8;
        public const double StepPercent = 0.0125;

        public string Id { get; }
        public string PrimaryNodeId { get; }
        public string SecondaryNodeId { get; }
        public double RatedPowerMva { get; }
        public double NominalPrimaryKv { get; }
        public double NominalSecondaryKv { get; }
        public double ImpedancePercent { get; }
        public double XOverRRatio { get; }
        public EquipmentNameplate Nameplate { get; }

        public int TapPosition { get; internal set; }
        public bool IsEnergized { get; internal set; }
        public double PrimaryCurrentAmps { get; internal set; }
        public double SecondaryCurrentAmps { get; internal set; }
        public double ActivePowerMw { get; internal set; }
        public double ReactivePowerMvar { get; internal set; }
        public double LoadingMva { get; internal set; }
        public double LoadingPercent { get; internal set; }
        public double CirculatingCurrentAmps { get; internal set; }
        public double CirculatingReactivePowerMvar { get; internal set; }
        public double TopOilTemperatureC { get; internal set; } = ThermalModel.AmbientTemperatureC;
        public double HotSpotTemperatureC { get; internal set; } = ThermalModel.AmbientTemperatureC;
        public bool HasInternalFault { get; internal set; }
        public double TemperatureC => HotSpotTemperatureC;
        public bool IsThermalWarning => HotSpotTemperatureC >= ThermalModel.TransformerWarningTempC;
        public bool IsOverloaded => LoadingPercent > 100.0;

        /// <summary>
        /// Secondary voltage boost factor from the OLTC (-10% at tap -8 to +10% at tap +8).
        /// </summary>
        public double SecondaryBoostFactor => 1.0 + (TapPosition * StepPercent);

        /// <summary>
        /// Effective HV/LV turns ratio accounting for the active OLTC tap position.
        /// </summary>
        public double EffectiveTurnsRatio => (NominalPrimaryKv / NominalSecondaryKv) / SecondaryBoostFactor;

        public double ImpedancePu => ImpedancePercent / 100.0;

        public double ResistancePu => ImpedancePu / Math.Sqrt(1.0 + (XOverRRatio * XOverRRatio));

        public double ReactancePu => ResistancePu * XOverRRatio;

        public TransformerDevice(
            string id,
            string primaryNodeId,
            string secondaryNodeId,
            double ratedPowerMva,
            double nominalPrimaryKv,
            double nominalSecondaryKv,
            double impedancePercent,
            double xOverRRatio,
            int initialTapPosition,
            EquipmentNameplate nameplate)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("TransformerDevice ID cannot be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(primaryNodeId))
            {
                throw new ArgumentException("PrimaryNodeId cannot be empty.", nameof(primaryNodeId));
            }

            if (string.IsNullOrWhiteSpace(secondaryNodeId))
            {
                throw new ArgumentException("SecondaryNodeId cannot be empty.", nameof(secondaryNodeId));
            }

            Id = id;
            PrimaryNodeId = primaryNodeId;
            SecondaryNodeId = secondaryNodeId;
            RatedPowerMva = Math.Max(0.1, ratedPowerMva);
            NominalPrimaryKv = Math.Max(0.1, nominalPrimaryKv);
            NominalSecondaryKv = Math.Max(0.1, nominalSecondaryKv);
            ImpedancePercent = Math.Max(0.01, impedancePercent);
            XOverRRatio = Math.Max(0.1, xOverRRatio);
            TapPosition = Math.Max(MinTap, Math.Min(MaxTap, initialTapPosition));
            Nameplate = nameplate ?? throw new ArgumentNullException(nameof(nameplate));

            ResetComputedState();
        }

        internal void ResetComputedState()
        {
            IsEnergized = false;
            PrimaryCurrentAmps = 0.0;
            SecondaryCurrentAmps = 0.0;
            ActivePowerMw = 0.0;
            ReactivePowerMvar = 0.0;
            LoadingMva = 0.0;
            LoadingPercent = 0.0;
            CirculatingCurrentAmps = 0.0;
            CirculatingReactivePowerMvar = 0.0;
        }

        internal bool TrySetTap(int newTap)
        {
            if (newTap < MinTap || newTap > MaxTap || newTap == TapPosition)
            {
                return false;
            }

            TapPosition = newTap;
            return true;
        }
    }
}
