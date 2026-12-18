using System;

namespace SELab.Sim
{
    /// <summary>
    /// Evaluates ANSI 50/51, 87T, 27/59, 25 (Synchrocheck), and 63 (Buchholz) protection functions.
    /// </summary>
    public sealed class ProtectionRelayEngine
    {
        public const double SynchrocheckMaxDeltaPu = 0.035; // <= 3.5% (~2 OLTC tap steps)
        public const double UndervoltageAlarmPu = 0.92;
        public const double UndervoltageTripPu = 0.85;
        public const double OvervoltageAlarmPu = 1.06;

        public bool EvaluateSynchrocheck(SubstationEngine engine, out double deltaPu, out double deltaPercent)
        {
            deltaPu = 0.0;
            deltaPercent = 0.0;

            if (engine == null)
            {
                return true;
            }

            if (!engine.TryGetNode("BUS_A_13KV", out BusNode busA) || !engine.TryGetNode("BUS_B_13KV", out BusNode busB))
            {
                return true;
            }

            if (busA.State != EnergizationState.Energized13kV || busB.State != EnergizationState.Energized13kV)
            {
                // Dead-bus / live-bus transfer does not require two-source synchrocheck
                return true;
            }

            deltaPu = Math.Abs(busA.VoltagePu - busB.VoltagePu);
            deltaPercent = deltaPu * 100.0;
            return deltaPu <= SynchrocheckMaxDeltaPu;
        }

        public void EvaluateGridProtection(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            AlarmAnnunciator ann = engine.Annunciator;
            bool undervoltage = false;
            bool overvoltage = false;
            string uvDetail = string.Empty;
            string ovDetail = string.Empty;

            CheckBusVoltage(engine, "BUS_A_13KV", ref undervoltage, ref overvoltage, ref uvDetail, ref ovDetail);
            CheckBusVoltage(engine, "BUS_B_13KV", ref undervoltage, ref overvoltage, ref uvDetail, ref ovDetail);

            ann.SetCondition("ALM_27_UV", undervoltage, uvDetail);
            ann.SetCondition("ALM_59_OV", overvoltage, ovDetail);
            ann.SetCondition("ALM_DC_FAIL", !engine.IsDcControlPowerAvailable, "125 V DC control power lost (DC-MAIN OPEN).");

            bool anyOverload = false;
            string ovldDetail = string.Empty;
            foreach (TransformerDevice xfmr in engine.Transformers.Values)
            {
                if (xfmr.IsOverloaded)
                {
                    anyOverload = true;
                    ovldDetail = $"{xfmr.Id} at {xfmr.LoadingPercent:F1}% MVA";
                    break;
                }
            }
            ann.SetCondition("ALM_OVLD", anyOverload, ovldDetail);

            if (EvaluateSynchrocheck(engine, out _, out _))
            {
                ann.SetCondition("ALM_25_SYNC", false);
            }
        }

        public void EvaluateThermalProtection(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            if (engine.TryGetTransformer("TR-1", out TransformerDevice tr1))
            {
                bool active = tr1.IsThermalWarning || tr1.HasInternalFault;
                engine.Annunciator.SetCondition("ALM_63_TR1", active,
                    active ? $"TR-1 Hot-Spot {tr1.HotSpotTemperatureC:F1} C" : string.Empty);
            }

            if (engine.TryGetTransformer("TR-2", out TransformerDevice tr2))
            {
                bool active = tr2.IsThermalWarning || tr2.HasInternalFault;
                engine.Annunciator.SetCondition("ALM_63_TR2", active,
                    active ? $"TR-2 Hot-Spot {tr2.HotSpotTemperatureC:F1} C" : string.Empty);
            }
        }

        private static void CheckBusVoltage(
            SubstationEngine engine,
            string busId,
            ref bool undervoltage,
            ref bool overvoltage,
            ref string uvDetail,
            ref string ovDetail)
        {
            if (!engine.TryGetNode(busId, out BusNode bus) || bus.State != EnergizationState.Energized13kV)
            {
                return;
            }

            if (bus.VoltagePu < UndervoltageAlarmPu)
            {
                undervoltage = true;
                uvDetail = $"{bus.Id} at {bus.VoltagePu:F3} pu ({bus.VoltageKv:F2} kV)";
            }

            if (bus.VoltagePu > OvervoltageAlarmPu)
            {
                overvoltage = true;
                ovDetail = $"{bus.Id} at {bus.VoltagePu:F3} pu ({bus.VoltageKv:F2} kV)";
            }
        }
    }
}
