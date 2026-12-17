using System;
using SELab.Sim;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    public static class Slice2SimSmokeTest
    {
        [MenuItem("Tools/SE-Lab/Run Slice 2 Sim Smoke Test")]
        public static void RunSlice2SmokeTest()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================================");
            Debug.Log("[SE-Lab Slice 2 SmokeTest] Starting Dual-Transformer Sim Verification");
            Debug.Log("=================================================================");

            RunIndependentDualBusTest(ref passed, ref failed);
            RunCapacitorBankTest(ref passed, ref failed);
            RunNMinus1TransferTest(ref passed, ref failed);
            RunParallelCirculatingCurrentTest(ref passed, ref failed);
            RunDcBusAndSymmetricalInterlockTest(ref passed, ref failed);
            RunSlice1CompatibilityTest(ref passed, ref failed);

            Debug.Log("=================================================================");
            if (failed == 0)
            {
                Debug.Log($"[SE-Lab Slice 2 SmokeTest] COMPLETE: {passed} passed, {failed} failed.");
            }
            else
            {
                Debug.LogError($"[SE-Lab Slice 2 SmokeTest] COMPLETE WITH FAILURES: {passed} passed, {failed} failed.");
            }
            Debug.Log("=================================================================");
        }

        private static void RunIndependentDualBusTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test A] Independent Bus A & Bus B Steady-State (F2 Industrial Sag)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            BusNode busA = engine.GetNode("BUS_A_13KV");
            BusNode busB = engine.GetNode("BUS_B_13KV");
            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            TransformerDevice tr2 = engine.GetTransformer("TR-2");

            Debug.Log($"  Bus A = {busA.VoltageKv:F3} kV ({busA.VoltagePu:F3} pu), TR-1 = {tr1.LoadingMva:F2} MVA ({tr1.LoadingPercent:F1}%)");
            Debug.Log($"  Bus B = {busB.VoltageKv:F3} kV ({busB.VoltagePu:F3} pu), TR-2 = {tr2.LoadingMva:F2} MVA ({tr2.LoadingPercent:F1}%)");

            Assert(busA.State == EnergizationState.Energized13kV && busB.State == EnergizationState.Energized13kV,
                "Both Bus A and Bus B are Energized13kV", ref passed, ref failed);
            Assert(busB.VoltageKv < busA.VoltageKv,
                "Bus B has greater voltage sag than Bus A due to 5.5 MW / 0.78 PF industrial load", ref passed, ref failed);
            Assert(tr2.LoadingPercent > tr1.LoadingPercent,
                "TR-2 loading > TR-1 loading", ref passed, ref failed);
        }

        private static void RunCapacitorBankTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test B] Switched Capacitor Bank (52-F3, -2.4 Mvar)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            BusNode busB = engine.GetNode("BUS_B_13KV");
            TransformerDevice tr2 = engine.GetTransformer("TR-2");
            SwitchDevice swF3 = engine.GetSwitch("52-F3");

            double beforeKv = busB.VoltageKv;
            double beforeAmps = tr2.SecondaryCurrentAmps;
            double beforeMvar = tr2.ReactivePowerMvar;

            bool closed = engine.RequestSwitchState("52-F3", SwitchState.Closed);
            Debug.Log($"  52-F3 Closed={closed}: Bus B {beforeKv:F3} -> {busB.VoltageKv:F3} kV | " +
                      $"TR-2 Q {beforeMvar:F2} -> {tr2.ReactivePowerMvar:F2} Mvar | " +
                      $"TR-2 I {beforeAmps:F1} -> {tr2.SecondaryCurrentAmps:F1} A | 52-F3 I={swF3.CurrentAmps:F1} A");

            Assert(closed, "52-F3 closed cleanly", ref passed, ref failed);
            Assert(busB.VoltageKv > beforeKv + 0.15, "Bus B voltage boosted by 2.4 Mvar capacitor bank", ref passed, ref failed);
            Assert(tr2.ReactivePowerMvar < beforeMvar - 2.0, "TR-2 reactive demand reduced by ~2.4 Mvar", ref passed, ref failed);
            Assert(tr2.SecondaryCurrentAmps < beforeAmps - 25.0, "TR-2 secondary current dropped significantly", ref passed, ref failed);
        }

        private static void RunNMinus1TransferTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test C] Seamless N-1 Transfer (Close 52-T -> Open 52-T1)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            bool tieClosed = engine.RequestSwitchState("52-T", SwitchState.Closed);
            bool t1Opened = engine.RequestSwitchState("52-T1", SwitchState.Open);

            BusNode busA = engine.GetNode("BUS_A_13KV");
            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            TransformerDevice tr2 = engine.GetTransformer("TR-2");
            SwitchDevice sw52T = engine.GetSwitch("52-T");

            Debug.Log($"  Bus A={busA.State} ({busA.VoltageKv:F3} kV), TR-1={tr1.LoadingPercent:F1}%, " +
                      $"TR-2={tr2.LoadingMva:F2} MVA ({tr2.LoadingPercent:F1}%, Overloaded={tr2.IsOverloaded}), 52-T={sw52T.CurrentAmps:F1} A");

            Assert(tieClosed && t1Opened, "52-T closed and 52-T1 opened", ref passed, ref failed);
            Assert(busA.State == EnergizationState.Energized13kV, "Bus A remained energized during N-1 transfer", ref passed, ref failed);
            Assert(tr1.LoadingMva < 0.01 && tr2.IsOverloaded, "TR-2 carries full combined load (>100% overload without 52-F3)", ref passed, ref failed);
            Assert(sw52T.CurrentAmps > 150.0, "52-T carries Bus A transfer current", ref passed, ref failed);
        }

        private static void RunParallelCirculatingCurrentTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test D] Parallel Transformer OLTC Tap-Mismatch Circulating Current");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            engine.RequestSwitchState("52-T", SwitchState.Closed);
            engine.RequestTapChange("TR-1", 2); // TR-1 at +2 (+2.5%), TR-2 at 0

            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            TransformerDevice tr2 = engine.GetTransformer("TR-2");
            SwitchDevice sw52T = engine.GetSwitch("52-T");

            Debug.Log($"  Tap Mismatch (TR-1=+2, TR-2=0): Engine I_circ={engine.CirculatingCurrentAmps:F1} A | " +
                      $"TR-1 Q={tr1.ReactivePowerMvar:F2} Mvar, TR-2 Q={tr2.ReactivePowerMvar:F2} Mvar | 52-T={sw52T.CurrentAmps:F1} A");

            Assert(engine.CirculatingCurrentAmps > 60.0, "Significant circulating reactive current (>60 A) with 2-step tap mismatch", ref passed, ref failed);
            Assert(tr1.ReactivePowerMvar > tr2.ReactivePowerMvar + 3.0, "Higher-tap TR-1 exports circulating Mvar into TR-2", ref passed, ref failed);

            engine.RequestTapChange("TR-2", 2); // Match taps
            Debug.Log($"  Taps Matched (TR-1=+2, TR-2=+2): Engine I_circ={engine.CirculatingCurrentAmps:F2} A");
            Assert(engine.CirculatingCurrentAmps < 0.01, "Circulating current drops to 0 A when taps match", ref passed, ref failed);
        }

        private static void RunDcBusAndSymmetricalInterlockTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test E] 125 V DC Control Bus & Symmetrical Bay 2 / 89-S Interlocks");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            // 1. Bay 2 interlocks
            bool open89L2 = engine.RequestSwitchState("89-L2", SwitchState.Open);
            bool close89GHv2 = engine.RequestSwitchState("89G-HV2", SwitchState.Closed);
            bool close89SUnderImbalance = engine.RequestSwitchState("89-S", SwitchState.Closed);
            Assert(!open89L2, "89-L2 blocked from opening under load", ref passed, ref failed);
            Assert(!close89GHv2, "89G-HV2 blocked from closing onto live bus", ref passed, ref failed);
            Assert(!close89SUnderImbalance, "89-S blocked when closing would make >0.5 A transfer current", ref passed, ref failed);

            // 2. DC-MAIN Open blocks all 52-* breakers even when InterlocksEnabled = false
            bool dcOpened = engine.RequestSwitchState("DC-MAIN", SwitchState.Open);
            Assert(dcOpened && !engine.IsDcControlPowerAvailable, "DC-MAIN opened and IsDcControlPowerAvailable is false", ref passed, ref failed);

            engine.InterlocksEnabled = false;
            bool breakerBlockedWithoutDc = !engine.RequestSwitchState("52-F1", SwitchState.Open);
            Assert(breakerBlockedWithoutDc, "52-F1 blocked without 125 V DC power even with InterlocksEnabled=false", ref passed, ref failed);

            // Restore DC-MAIN and verify 52-F1 works again
            bool dcClosed = engine.RequestSwitchState("DC-MAIN", SwitchState.Closed);
            engine.InterlocksEnabled = true;
            bool f1Opened = engine.RequestSwitchState("52-F1", SwitchState.Open);
            Assert(dcClosed && engine.IsDcControlPowerAvailable && f1Opened, "DC-MAIN restored 125 V DC power and 52-F1 operated", ref passed, ref failed);
        }

        private static void RunSlice1CompatibilityTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test F] Slice 1 Backward Compatibility Check");
            SubstationEngine slice1 = SubstationFactory.CreateSlice1Station();
            Assert(slice1.GetNode("BUS_A_13KV").State == EnergizationState.Energized13kV,
                "CreateSlice1Station() still initializes cleanly", ref passed, ref failed);
        }

        private static void Assert(bool condition, string description, ref int passed, ref int failed)
        {
            if (condition)
            {
                passed++;
                Debug.Log($"  PASS: {description}");
            }
            else
            {
                failed++;
                Debug.LogError($"  FAIL: {description}");
            }
        }
    }
}
