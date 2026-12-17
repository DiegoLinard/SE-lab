using System;
using SELab.Sim;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    public static class Slice3SimSmokeTest
    {
        [MenuItem("Tools/SE-Lab/Run Slice 3 Sim Smoke Test")]
        public static void RunSlice3SmokeTest()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================================");
            Debug.Log("[SE-Lab Slice 3 SmokeTest] Starting Thermal, Phasor, LOTO & Loc/Rem Tests");
            Debug.Log("=================================================================");

            RunThermalTest(ref passed, ref failed);
            RunDyn1PhasorTest(ref passed, ref failed);
            RunLotoPadlockTest(ref passed, ref failed);
            RunLocalRemoteTest(ref passed, ref failed);

            Debug.Log("=================================================================");
            if (failed == 0)
            {
                Debug.Log($"[SE-Lab Slice 3 SmokeTest] COMPLETE: {passed} passed, {failed} failed.");
            }
            else
            {
                Debug.LogError($"[SE-Lab Slice 3 SmokeTest] COMPLETE WITH FAILURES: {passed} passed, {failed} failed.");
            }
            Debug.Log("=================================================================");
        }

        private static void RunThermalTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test A] Thermal Model (StepThermal, Loose Clamp Hotspot on 89-L2, TR-2 Overload > 95C)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            // Put TR-2 into N-1 overload by closing 52-T and opening 52-T1
            engine.RequestSwitchState("52-T", SwitchState.Closed);
            engine.RequestSwitchState("52-T1", SwitchState.Open);

            for (int i = 0; i < 120; i++)
            {
                engine.StepThermal(1.0f);
            }

            TransformerDevice tr2 = engine.GetTransformer("TR-2");
            SwitchDevice sw89L1 = engine.GetSwitch("89-L1");
            SwitchDevice sw89L2 = engine.GetSwitch("89-L2");

            Debug.Log($"  TR-2 TopOil={tr2.TopOilTemperatureC:F1} C, HotSpot={tr2.HotSpotTemperatureC:F1} C (Warning={tr2.IsThermalWarning})");
            Debug.Log($"  89-L1={sw89L1.TemperatureC:F1} C vs 89-L2 (Loose Clamp)={sw89L2.TemperatureC:F1} C");

            Assert(tr2.IsThermalWarning && tr2.HotSpotTemperatureC > 95.0,
                "TR-2 HotSpot exceeds 95 C warning threshold under N-1 overload", ref passed, ref failed);
            Assert(sw89L2.TemperatureC > sw89L1.TemperatureC + 35.0,
                "89-L2 loose clamp fault creates realistic +45 C hotspot over 89-L1", ref passed, ref failed);
        }

        private static void RunDyn1PhasorTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test B] 3-Phase Dyn1 -30 deg Phase Shift & Capacitive Lead");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();
            engine.RequestSwitchState("52-F3", SwitchState.Closed);

            BusNode src1 = engine.GetNode("SRC_69KV_1");
            BusNode busA = engine.GetNode("BUS_A_13KV");
            SwitchDevice f1 = engine.GetSwitch("52-F1");
            SwitchDevice f3 = engine.GetSwitch("52-F3");

            Debug.Log($"  SRC_69KV_1 Va={src1.VoltagePhasor.PhaseAAngleDeg:F1} deg, Vb={src1.VoltagePhasor.PhaseBAngleDeg:F1} deg, Vc={src1.VoltagePhasor.PhaseCAngleDeg:F1} deg");
            Debug.Log($"  BUS_A_13KV Va={busA.VoltagePhasor.PhaseAAngleDeg:F1} deg, Vb={busA.VoltagePhasor.PhaseBAngleDeg:F1} deg, Vc={busA.VoltagePhasor.PhaseCAngleDeg:F1} deg");
            Debug.Log($"  52-F1 Ia={f1.CurrentPhasor.PhaseAAngleDeg:F1} deg (Lagging={ !f1.CurrentPhasor.IsLeading }), 52-F3 Ia={f3.CurrentPhasor.PhaseAAngleDeg:F1} deg (Leading={f3.CurrentPhasor.IsLeading})");

            Assert(Math.Abs(src1.VoltagePhasor.PhaseAAngleDeg - 0.0) < 0.01, "69 kV primary Va at 0.0 deg", ref passed, ref failed);
            Assert(Math.Abs(busA.VoltagePhasor.PhaseAAngleDeg - (-30.0)) < 0.01, "13.8 kV secondary Va shifted -30.0 deg (Dyn1)", ref passed, ref failed);
            Assert(f1.CurrentPhasor.PhaseAAngleDeg < -30.0 && !f1.CurrentPhasor.IsLeading, "52-F1 inductive load current lags bus voltage", ref passed, ref failed);
            Assert(f3.CurrentPhasor.PhaseAAngleDeg > 50.0 && f3.CurrentPhasor.IsLeading, "52-F3 capacitor bank current leads bus voltage by +90 deg (+60 deg)", ref passed, ref failed);
        }

        private static void RunLotoPadlockTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test C] LOTO Padlock Application & Non-Bypassable Lockout");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            bool lockClosedBreaker = engine.RequestLotoToggle("52-F1");
            Assert(!lockClosedBreaker, "Cannot apply LOTO padlock to a CLOSED breaker", ref passed, ref failed);

            engine.RequestSwitchState("52-F1", SwitchState.Open);
            bool lockOpenBreaker = engine.RequestLotoToggle("52-F1");
            Assert(lockOpenBreaker && engine.GetSwitch("52-F1").IsLockedOut, "LOTO padlock applied to OPEN 52-F1", ref passed, ref failed);

            engine.InterlocksEnabled = false;
            bool closeWhileLocked = engine.RequestSwitchState("52-F1", SwitchState.Closed);
            Assert(!closeWhileLocked && engine.GetSwitch("52-F1").IsOpen, "LOTO non-bypassably blocks closing even with InterlocksEnabled=false", ref passed, ref failed);

            bool unlockOpenBreaker = engine.RequestLotoToggle("52-F1");
            engine.InterlocksEnabled = true;
            bool closeAfterUnlock = engine.RequestSwitchState("52-F1", SwitchState.Closed);
            Assert(unlockOpenBreaker && closeAfterUnlock, "Removing LOTO padlock restores switching", ref passed, ref failed);
        }

        private static void RunLocalRemoteTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test D] Local / Remote (43-LR) Control Origin Rules");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            // 52-F1 defaults to Remote
            bool yardBlocked = !engine.RequestSwitchState("52-F1", SwitchState.Open, OperationOrigin.LocalYard);
            Assert(yardBlocked, "Yard operation blocked on 52-F1 while in Remote mode", ref passed, ref failed);

            bool toggleToLocal = engine.RequestControlModeToggle("52-F1");
            bool panelBlocked = !engine.RequestSwitchState("52-F1", SwitchState.Open, OperationOrigin.RemotePanel);
            bool yardAllowed = engine.RequestSwitchState("52-F1", SwitchState.Open, OperationOrigin.LocalYard);

            Assert(toggleToLocal && engine.GetSwitch("52-F1").ControlMode == ControlMode.Local, "52-F1 toggled to Local mode", ref passed, ref failed);
            Assert(panelBlocked, "Panel operation blocked on 52-F1 while in Local mode", ref passed, ref failed);
            Assert(yardAllowed && engine.GetSwitch("52-F1").IsOpen, "Yard operation succeeded on 52-F1 in Local mode", ref passed, ref failed);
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
