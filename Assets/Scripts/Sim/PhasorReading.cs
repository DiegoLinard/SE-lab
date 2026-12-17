using System;

namespace SELab.Sim
{
    /// <summary>
    /// Balanced 3-phase phasor telemetry (A/B/C magnitudes and phase angles in degrees).
    /// </summary>
    public sealed class PhasorReading
    {
        public double Magnitude { get; }
        public double PhaseAAngleDeg { get; }
        public double PhaseBAngleDeg { get; }
        public double PhaseCAngleDeg { get; }
        public double PowerFactor { get; }
        public bool IsLeading { get; }

        private PhasorReading(
            double magnitude,
            double phaseAAngleDeg,
            double phaseBAngleDeg,
            double phaseCAngleDeg,
            double powerFactor,
            bool isLeading)
        {
            Magnitude = magnitude;
            PhaseAAngleDeg = phaseAAngleDeg;
            PhaseBAngleDeg = phaseBAngleDeg;
            PhaseCAngleDeg = phaseCAngleDeg;
            PowerFactor = powerFactor;
            IsLeading = isLeading;
        }

        public static PhasorReading Zero()
        {
            return new PhasorReading(0.0, 0.0, 0.0, 0.0, 1.0, false);
        }

        public static PhasorReading FromPhaseA(
            double magnitude,
            double phaseAAngleDeg,
            double powerFactor = 1.0,
            bool isLeading = false)
        {
            if (magnitude <= 1e-6)
            {
                return Zero();
            }

            double a = NormalizeAngle(phaseAAngleDeg);
            double b = NormalizeAngle(phaseAAngleDeg - 120.0);
            double c = NormalizeAngle(phaseAAngleDeg + 120.0);
            double clampedPf = Math.Max(0.0, Math.Min(1.0, powerFactor));
            return new PhasorReading(magnitude, a, b, c, clampedPf, isLeading);
        }

        public static double NormalizeAngle(double angleDeg)
        {
            double normalized = angleDeg % 360.0;
            if (normalized > 180.0)
            {
                normalized -= 360.0;
            }
            else if (normalized <= -180.0)
            {
                normalized += 360.0;
            }

            return normalized;
        }
    }
}
