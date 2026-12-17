using System;

namespace SELab.Sim
{
    /// <summary>
    /// Pure C# steady-state and exponential-approach thermal model for transformers, switches, and busbars.
    /// </summary>
    public static class ThermalModel
    {
        public const double AmbientTemperatureC = 28.0;
        public const double TransformerWarningTempC = 95.0;
        public const double HotspotFaultRiseC = 45.0;
        public const double TransformerTimeConstantSec = 25.0;
        public const double ConductorTimeConstantSec = 12.0;

        public static void ComputeTransformerTargetTemperatures(
            bool isEnergized,
            double loadingPercent,
            out double targetTopOilC,
            out double targetHotSpotC)
        {
            if (!isEnergized)
            {
                targetTopOilC = AmbientTemperatureC;
                targetHotSpotC = AmbientTemperatureC;
                return;
            }

            double loadRatio = Math.Max(0.0, Math.Min(2.5, loadingPercent / 100.0));
            double k2 = loadRatio * loadRatio;
            targetTopOilC = AmbientTemperatureC + 10.0 + (38.0 * k2);
            targetHotSpotC = AmbientTemperatureC + 12.0 + (48.0 * k2);
        }

        public static double ComputeSwitchOrBusTargetTemperature(
            double currentAmps,
            double ratedAmps,
            bool hasLooseClampFault)
        {
            double safeRated = Math.Max(1.0, ratedAmps);
            double ratio = Math.Max(0.0, Math.Min(2.5, currentAmps / safeRated));
            double target = AmbientTemperatureC + (18.0 * ratio * ratio);

            if (hasLooseClampFault && currentAmps > 0.5)
            {
                double loadFactor = 0.4 + (0.6 * Math.Min(1.0, currentAmps / 35.0));
                target += HotspotFaultRiseC * loadFactor;
            }

            return target;
        }

        public static double Approach(
            double currentC,
            double targetC,
            double deltaTimeSeconds,
            double timeConstantSeconds)
        {
            if (deltaTimeSeconds <= 0.0)
            {
                return currentC;
            }

            double safeTau = Math.Max(0.1, timeConstantSeconds);
            double alpha = 1.0 - Math.Exp(-deltaTimeSeconds / safeTau);
            return currentC + ((targetC - currentC) * alpha);
        }
    }
}
