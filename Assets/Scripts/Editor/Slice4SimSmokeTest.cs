using System;
using SELab.Sim;
using SELab.Sim.Labs;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    public static class Slice4SimSmokeTest
    {
        [MenuItem("Tools/SE-Lab/Run Slice 4 Sim Smoke Test")]
        public static void RunSlice4SmokeTest()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================================");
            Debug.Log("[SE-Lab Slice 4 SmokeTest] Starting Protection Relays & EE Labs Tests");
            Debug.Log("=================================================================");

            RunOvercurrent5051Test(ref passed, ref failed);
            RunDifferential87TAnd63Test(ref passed, ref failed);
            RunUnderOverVoltage2759Test(ref passed, ref failed);
            RunSynchrocheck25Test(ref passed, ref failed);
            RunLab1EndToEndTest(ref passed, ref failed);
            RunLab2EndToEndTest(ref passed, ref failed);

            Debug.Log("=================================================================");
            if (failed == 0)
            {
                Debug.Log($"[SE-Lab Slice 4 SmokeTest] COMPLETE: {passed} passed, {failed} failed.");
            }
            else
            {
                Debug.LogError($"[SE-Lab Slice 4 SmokeTest] COMPLETE WITH FAILURES: {passed} passed, {failed} failed.");
            }
            Debug.Log("=================================================================");
        }

        private static void RunOvercurrent5051Test(ref int passed, ref int failed)
        {
            Debug.Log("[Test A] ANSI 50/51 Overcurrent Trip & Annunciator Ack/Reset");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            FaultEvent fault = engine.InjectFeederOvercurrentFault("52-F2");
            Assert(fault != null && fault.FaultType == FaultType.OvercurrentTrip50_51, "50/51 fault emitted", ref passed, ref failed);
            Assert(engine.GetSwitch("52-F2").IsOpen, "52-F2 tripped OPEN", ref passed, ref failed);
            Assert(engine.Annunciator.GetTile("ALM_50_51").State == AlarmState.ActiveUnacked, "ALM_50_51 ActiveUnacked", ref passed, ref failed);

            engine.Annunciator.AcknowledgeAll();
            Assert(engine.Annunciator.GetTile("ALM_50_51").State == AlarmState.ActiveAcked, "ALM_50_51 ActiveAcked after AcknowledgeAll", ref passed, ref failed);

            engine.ClearInjectedFaults();
            engine.Annunciator.ResetClearedAlarms();
            Assert(engine.Annunciator.GetTile("ALM_50_51").State == AlarmState.Normal, "ALM_50_51 Normal after Clear + ResetClearedAlarms", ref passed, ref failed);
        }

        private static void RunDifferential87TAnd63Test(ref int passed, ref int failed)
        {
            Debug.Log("[Test B] ANSI 87T + 63 Transformer Differential & Buchholz Trip");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            FaultEvent fault = engine.InjectTransformerInternalFault("TR-1");
            Assert(fault != null && fault.FaultType == FaultType.TransformerDifferential87T, "87T fault emitted", ref passed, ref failed);
            Assert(engine.GetSwitch("52-L1").IsOpen && engine.GetSwitch("52-T1").IsOpen, "Both 52-L1 and 52-T1 tripped OPEN", ref passed, ref failed);
            Assert(engine.GetTransformer("TR-1").HasInternalFault, "TR-1 HasInternalFault latched", ref passed, ref failed);
            Assert(engine.Annunciator.GetTile("ALM_87T_TR1").State == AlarmState.ActiveUnacked, "ALM_87T_TR1 ActiveUnacked", ref passed, ref failed);
            Assert(engine.Annunciator.GetTile("ALM_63_TR1").State == AlarmState.ActiveUnacked, "ALM_63_TR1 ActiveUnacked", ref passed, ref failed);

            bool recloseBlocked = !engine.RequestSwitchState("52-L1", SwitchState.Closed);
            Assert(recloseBlocked, "86T lockout blocks closing 52-L1 until fault cleared", ref passed, ref failed);
        }

        private static void RunUnderOverVoltage2759Test(ref int passed, ref int failed)
        {
            Debug.Log("[Test C] ANSI 27 Undervoltage & ANSI 59 Overvoltage Alarms");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            engine.RequestTapChange("TR-2", -8); // drops Bus B < 0.92 pu under heavy industrial load
            Assert(engine.Annunciator.GetTile("ALM_27_UV").ConditionActive, "ALM_27_UV active when Bus B < 0.92 pu", ref passed, ref failed);

            engine.RequestSwitchState("52-F1", SwitchState.Open);
            engine.RequestTapChange("TR-1", 8); // raises unloaded Bus A > 1.06 pu
            Assert(engine.Annunciator.GetTile("ALM_59_OV").ConditionActive, "ALM_59_OV active when Bus A > 1.06 pu", ref passed, ref failed);
        }

        private static void RunSynchrocheck25Test(ref int passed, ref int failed)
        {
            Debug.Log("[Test D] ANSI 25 Synchrocheck on Bus-Tie 52-T");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();

            engine.RequestTapChange("TR-1", 4);
            engine.RequestTapChange("TR-2", 0);
            bool blocked = !engine.RequestSwitchState("52-T", SwitchState.Closed);
            Assert(blocked, "ANSI 25 blocked closing 52-T with 4-tap mismatch", ref passed, ref failed);

            engine.RequestTapChange("TR-2", 3); // within 3.5% window
            bool allowed = engine.RequestSwitchState("52-T", SwitchState.Closed);
            Assert(allowed && engine.GetSwitch("52-T").IsClosed, "ANSI 25 permitted closing 52-T once within 3.5%", ref passed, ref failed);
        }

        private static void RunLab1EndToEndTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test E] Lab 1 End-to-End (Safe N-1 Isolation & Grounding TR-1)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();
            LabScenarioEngine lab = new LabScenarioEngine();
            lab.StartScenario(LabScenarioId.Lab1SafeIsolationN1, engine);

            engine.RequestSwitchState("52-T", SwitchState.Closed);
            engine.RequestSwitchState("52-T1", SwitchState.Open);
            engine.RequestSwitchState("52-L1", SwitchState.Open);
            engine.RequestSwitchState("89-L1", SwitchState.Open, OperationOrigin.LocalYard);
            engine.RequestLotoToggle("89-L1");
            lab.NotifyVoltageTested("NODE_TR1_HV", engine.GetNode("NODE_TR1_HV").State);
            engine.RequestSwitchState("89G-HV1", SwitchState.Closed, OperationOrigin.LocalYard);

            Assert(lab.IsLabComplete && lab.SafetyViolations == 0, "Lab 1 completed cleanly with 0 safety violations", ref passed, ref failed);
        }

        private static void RunLab2EndToEndTest(ref int passed, ref int failed)
        {
            Debug.Log("[Test F] Lab 2 End-to-End (Peak Voltage & Power Factor Regulation)");
            SubstationEngine engine = SubstationFactory.CreateSlice2Station();
            LabScenarioEngine lab = new LabScenarioEngine();
            lab.StartScenario(LabScenarioId.Lab2VoltageAndPowerFactor, engine);

            engine.RequestSwitchState("52-F3", SwitchState.Closed);
            engine.RequestTapChange("TR-1", 2);
            engine.RequestTapChange("TR-2", 2);

            Assert(lab.IsLabComplete && lab.SafetyViolations == 0, "Lab 2 completed cleanly with 0 safety violations", ref passed, ref failed);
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
