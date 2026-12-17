using System;
using SELab.Sim;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    public static class SimSmokeTest
    {
        [MenuItem("Tools/SE-Lab/Run Sim Smoke Test")]
        public static void RunSmokeTest()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================================");
            Debug.Log("[SE-Lab SmokeTest] Starting Slice 1A Pure C# Simulation Smoke Test");
            Debug.Log("=================================================================");

            RunSteadyStateAndOltcTest(ref passed, ref failed);
            RunInterlockAndIsolationSequenceTest(ref passed, ref failed);
            RunBypassedArcFlashTest(ref passed, ref failed);
            RunBypassedGroundFaultTest(ref passed, ref failed);

            Debug.Log("=================================================================");
            if (failed == 0)
            {
                Debug.Log($"[SE-Lab SmokeTest] COMPLETE: {passed} passed, {failed} failed.");
            }
            else
            {
                Debug.LogError($"[SE-Lab SmokeTest] COMPLETE WITH FAILURES: {passed} passed, {failed} failed.");
            }
            Debug.Log("=================================================================");
        }

        private static void RunSteadyStateAndOltcTest(ref int passed, ref int failed)
        {
            Debug.Log("[Section 1] Initial Steady State & OLTC Tap Change");
            SubstationEngine engine = SubstationFactory.CreateSlice1Station();

            int gridUpdateCount = 0;
            engine.OnGridUpdated += _ => gridUpdateCount++;

            BusNode src = engine.GetNode("SRC_69KV");
            BusNode busA = engine.GetNode("BUS_A_13KV");
            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            SwitchDevice swF1 = engine.GetSwitch("52-F1");
            SwitchDevice sw89L1 = engine.GetSwitch("89-L1");

            Debug.Log($"Initial: SRC_69KV={src.VoltageKv:F2} kV ({src.State}), BUS_A_13KV={busA.VoltageKv:F3} kV ({busA.State}), " +
                      $"TR-1={tr1.LoadingMva:F2} MVA ({tr1.LoadingPercent:F1}%), 52-F1={swF1.CurrentAmps:F1} A, 89-L1={sw89L1.CurrentAmps:F1} A");

            Assert(Math.Abs(src.VoltageKv - 69.0) < 0.01, "SRC_69KV nominal 69.0 kV", ref passed, ref failed);
            Assert(busA.State == EnergizationState.Energized13kV && busA.VoltageKv > 13.0 && busA.VoltageKv < 13.8,
                "BUS_A_13KV energized with realistic impedance voltage drop (< 13.8 kV)", ref passed, ref failed);
            Assert(tr1.LoadingMva > 4.9 && tr1.LoadingMva < 5.1, "TR-1 loading ~5.0 MVA (4.5 MW / 0.90 PF)", ref passed, ref failed);

            double initialBusKv = busA.VoltageKv;
            bool step1 = engine.StepTapUp("TR-1");
            bool step2 = engine.StepTapUp("TR-1");
            double boostedBusKv = busA.VoltageKv;

            Debug.Log($"OLTC Tap +2: TapPosition={tr1.TapPosition}, BUS_A_13KV rose {initialBusKv:F3} kV -> {boostedBusKv:F3} kV (updates={gridUpdateCount})");
            Assert(step1 && step2 && tr1.TapPosition == 2, "OLTC stepped to +2", ref passed, ref failed);
            Assert(boostedBusKv > initialBusKv + 0.25, "BUS_A_13KV voltage increased after OLTC +2", ref passed, ref failed);
            Assert(gridUpdateCount == 2, "OnGridUpdated fired twice for 2 tap changes", ref passed, ref failed);

            bool outOfRange = engine.RequestTapChange("TR-1", 9);
            Assert(!outOfRange, "Out-of-range OLTC tap (+9) rejected", ref passed, ref failed);
        }

        private static void RunInterlockAndIsolationSequenceTest(ref int passed, ref int failed)
        {
            Debug.Log("[Section 2] Interlock Blocks & Full Safe Isolation Sequence (TR-1)");
            SubstationEngine engine = SubstationFactory.CreateSlice1Station();

            int blockedCount = 0;
            engine.OnOperationBlocked += result =>
            {
                blockedCount++;
                Debug.LogWarning($"[Interlock Blocked #{blockedCount}] {result.Reason}");
            };

            bool open89UnderLoad = engine.RequestSwitchState("89-L1", SwitchState.Open);
            Assert(!open89UnderLoad, "89-L1 blocked from opening under load", ref passed, ref failed);

            bool close89GOnLive = engine.RequestSwitchState("89G-HV", SwitchState.Closed);
            Assert(!close89GOnLive, "89G-HV blocked from closing onto live bus", ref passed, ref failed);

            bool okF1 = engine.RequestSwitchState("52-F1", SwitchState.Open);
            bool okT1 = engine.RequestSwitchState("52-T1", SwitchState.Open);
            bool ok52L1 = engine.RequestSwitchState("52-L1", SwitchState.Open);
            bool ok89L1 = engine.RequestSwitchState("89-L1", SwitchState.Open);
            bool ok89G = engine.RequestSwitchState("89G-HV", SwitchState.Closed);

            Assert(okF1 && okT1 && ok52L1 && ok89L1 && ok89G, "Safe isolation sequence completed (52-F1 -> 52-T1 -> 52-L1 -> 89-L1 -> 89G-HV)", ref passed, ref failed);

            bool close52L1OntoGround = engine.RequestSwitchState("52-L1", SwitchState.Closed);
            Assert(!close52L1OntoGround, "52-L1 blocked from closing onto grounded bus", ref passed, ref failed);
            Assert(blockedCount == 3, "Three interlock blocks logged as expected", ref passed, ref failed);

            Assert(engine.GetNode("SRC_69KV").State == EnergizationState.Energized69kV, "SRC_69KV remains Energized69kV", ref passed, ref failed);
            Assert(engine.GetNode("NODE_HV_LINE").State == EnergizationState.DeEnergized, "NODE_HV_LINE is DeEnergized", ref passed, ref failed);
            Assert(engine.GetNode("NODE_TR1_HV").State == EnergizationState.Grounded, "NODE_TR1_HV is Grounded", ref passed, ref failed);
            Assert(engine.GetNode("NODE_TR1_LV").State == EnergizationState.DeEnergized, "NODE_TR1_LV is DeEnergized", ref passed, ref failed);
            Assert(engine.GetNode("BUS_A_13KV").State == EnergizationState.DeEnergized, "BUS_A_13KV is DeEnergized", ref passed, ref failed);
            Assert(engine.GetNode("NODE_F1_LOAD").State == EnergizationState.DeEnergized, "NODE_F1_LOAD is DeEnergized", ref passed, ref failed);
            Assert(engine.GetNode("GND").State == EnergizationState.Grounded, "GND is Grounded", ref passed, ref failed);
        }

        private static void RunBypassedArcFlashTest(ref int passed, ref int failed)
        {
            Debug.Log("[Section 3] Bypassed-Interlock Arc Flash Test (89-L1 under load)");
            SubstationEngine engine = SubstationFactory.CreateSlice1Station();
            engine.InterlocksEnabled = false;

            FaultEvent capturedFault = null;
            engine.OnFaultTriggered += fault => capturedFault = fault;

            bool result = engine.RequestSwitchState("89-L1", SwitchState.Open);
            Assert(!result, "Bypassed 89-L1 open under load returns false due to fault trip", ref passed, ref failed);
            Assert(capturedFault != null && capturedFault.FaultType == FaultType.ArcFlashDisconnector,
                "OnFaultTriggered emitted FaultType.ArcFlashDisconnector", ref passed, ref failed);
            Assert(engine.GetSwitch("52-L1").IsOpen, "52-L1 tripped OPEN after arc flash", ref passed, ref failed);

            if (capturedFault != null)
            {
                Debug.LogError($"[Fault Post-Mortem] {capturedFault.Summary}\n{capturedFault.EngineeringPostMortem}");
            }
        }

        private static void RunBypassedGroundFaultTest(ref int passed, ref int failed)
        {
            Debug.Log("[Section 4] Bypassed-Interlock Bolted Ground Fault Test (89G-HV onto live bus)");
            SubstationEngine engine = SubstationFactory.CreateSlice1Station();
            engine.InterlocksEnabled = false;

            FaultEvent capturedFault = null;
            engine.OnFaultTriggered += fault => capturedFault = fault;

            bool result = engine.RequestSwitchState("89G-HV", SwitchState.Closed);
            Assert(!result, "Bypassed 89G-HV close onto live bus returns false due to fault trip", ref passed, ref failed);
            Assert(capturedFault != null && capturedFault.FaultType == FaultType.BoltedGroundFault,
                "OnFaultTriggered emitted FaultType.BoltedGroundFault", ref passed, ref failed);
            Assert(engine.GetSwitch("52-L1").IsOpen, "52-L1 tripped OPEN to clear bolted ground fault", ref passed, ref failed);
            Assert(engine.GetNode("NODE_TR1_HV").State == EnergizationState.Grounded, "NODE_TR1_HV is Grounded after 89G-HV closed", ref passed, ref failed);

            if (capturedFault != null)
            {
                Debug.LogError($"[Fault Post-Mortem] {capturedFault.Summary}\n{capturedFault.EngineeringPostMortem}");
            }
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
