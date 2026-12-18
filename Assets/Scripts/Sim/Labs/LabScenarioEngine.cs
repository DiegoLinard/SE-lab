using System;
using System.Collections.Generic;

namespace SELab.Sim.Labs
{
    /// <summary>
    /// Pure C# structured EE Lab Scenario Engine supporting Sandbox + 4 guided laboratory exercises.
    /// </summary>
    public sealed class LabScenarioEngine
    {
        private readonly List<LabStep> _steps = new List<LabStep>();
        private readonly HashSet<string> _verifiedDeadNodes = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _scannedHotspots = new HashSet<string>(StringComparer.Ordinal);

        private SubstationEngine _engine;
        private bool _lab3FaultInjected;
        private bool _lab4SyncBlockObserved;

        public LabScenarioId ActiveScenario { get; private set; } = LabScenarioId.Sandbox;
        public string ActiveLabTitle { get; private set; } = "Sandbox Mode (Free Operation)";
        public string ActiveLabObjective { get; private set; } = "Explore the 69/13.8 kV substation freely.";
        public IReadOnlyList<LabStep> Steps => _steps;
        public int CurrentStepIndex { get; private set; }
        public LabStep CurrentStep => CurrentStepIndex >= 0 && CurrentStepIndex < _steps.Count ? _steps[CurrentStepIndex] : null;
        public int SafetyViolations { get; private set; }
        public bool IsLabComplete { get; private set; }

        public event Action<LabScenarioEngine> OnLabStateUpdated;

        public void StartScenario(LabScenarioId scenarioId, SubstationEngine engine)
        {
            UnsubscribeEngine();

            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            ActiveScenario = scenarioId;
            _steps.Clear();
            _verifiedDeadNodes.Clear();
            _scannedHotspots.Clear();
            _lab3FaultInjected = false;
            _lab4SyncBlockObserved = false;
            CurrentStepIndex = 0;
            SafetyViolations = 0;
            IsLabComplete = false;

            SubscribeEngine();
            ConfigureScenario(scenarioId);
            EvaluateSteps();
            OnLabStateUpdated?.Invoke(this);
        }

        public void NotifyVoltageTested(string nodeId, EnergizationState state)
        {
            if (ActiveScenario == LabScenarioId.Sandbox || string.IsNullOrEmpty(nodeId))
            {
                return;
            }

            if (state == EnergizationState.DeEnergized || state == EnergizationState.Grounded)
            {
                if (_verifiedDeadNodes.Add(nodeId))
                {
                    EvaluateSteps();
                    OnLabStateUpdated?.Invoke(this);
                }
            }
        }

        public void NotifyThermalScanned(string deviceId, double temperatureC)
        {
            if (ActiveScenario == LabScenarioId.Sandbox || string.IsNullOrEmpty(deviceId))
            {
                return;
            }

            if (temperatureC >= 60.0 && _scannedHotspots.Add(deviceId))
            {
                if (ActiveScenario == LabScenarioId.Lab3ThermalAndProtection
                    && string.Equals(deviceId, "89-L2", StringComparison.Ordinal)
                    && !_lab3FaultInjected
                    && _engine != null)
                {
                    _lab3FaultInjected = true;
                    _engine.InjectTransformerInternalFault("TR-1");
                }

                EvaluateSteps();
                OnLabStateUpdated?.Invoke(this);
            }
        }

        private void ConfigureScenario(LabScenarioId scenarioId)
        {
            switch (scenarioId)
            {
                case LabScenarioId.Lab1SafeIsolationN1:
                    ActiveLabTitle = "Lab 1 — Safe N-1 Isolation & Grounding (TR-1)";
                    ActiveLabObjective = "Transfer Bus A to TR-2 without blackout, isolate TR-1, apply LOTO, verify dead, and earth NODE_TR1_HV.";
                    _steps.Add(new LabStep("L1_TIE", "Close Bus-Tie Breaker 52-T", "Use Panel 3 in Control House to close 52-T for N-1 transfer.", "52-T"));
                    _steps.Add(new LabStep("L1_BRK", "Open 52-T1 and 52-L1", "Use Panel 1 in Control House to open both 52-T1 and 52-L1.", "52-L1"));
                    _steps.Add(new LabStep("L1_DISC", "Open Disconnector 89-L1 in Yard", "Walk to Bay 1 and press [E] on 89-L1 to create visible air gap.", "89-L1"));
                    _steps.Add(new LabStep("L1_LOTO", "Apply LOTO Padlock on 89-L1", "Aim at open 89-L1 and press [L] to apply personal LOTO padlock.", "89-L1"));
                    _steps.Add(new LabStep("L1_DEAD", "Verify Dead on NODE_TR1_HV", "Equip Voltage Detector [2] and test NODE_TR1_HV (0 V).", "89G-HV1"));
                    _steps.Add(new LabStep("L1_GND", "Close Earthing Switch 89G-HV1", "Switch to Hands [1] and close 89G-HV1 to ground TR-1 HV.", "89G-HV1"));
                    break;

                case LabScenarioId.Lab2VoltageAndPowerFactor:
                    ActiveLabTitle = "Lab 2 — Peak Voltage & Power Factor Regulation";
                    ActiveLabObjective = "Switch in 2.4 Mvar cap bank 52-F3 and regulate Bus A & Bus B to 0.98–1.02 pu with I_circ < 5 A.";
                    _steps.Add(new LabStep("L2_CAP", "Close Capacitor Bank 52-F3", "Use Panel 2 in Control House to close 52-F3 (-2.4 Mvar).", "52-F3"));
                    _steps.Add(new LabStep("L2_REG", "Regulate Bus A & B (0.98–1.02 pu)", "Adjust TR-1 and TR-2 OLTC taps on Panels 1 & 2 so both buses are 0.98–1.02 pu and I_circ < 5 A.", "ControlPanel_1_Bay1"));
                    break;

                case LabScenarioId.Lab3ThermalAndProtection:
                    ActiveLabTitle = "Lab 3 — Thermal & Protection Fault Hunting";
                    ActiveLabObjective = "Locate the 89-L2 thermal hotspot, then clear and isolate the 87T/63 fault on TR-1.";
                    for (int i = 0; i < 60; i++)
                    {
                        _engine.StepThermal(1.0f);
                    }
                    _steps.Add(new LabStep("L3_IR", "Scan 89-L2 Hotspot with Thermal IR [4]", "Equip Thermal IR [4] and aim at 89-L2 in Bay 2 to detect the +45 C loose-clamp fault.", "89-L2"));
                    _steps.Add(new LabStep("L3_ACK", "Acknowledge 87T/63 Alarms on Panel 4", "Go to Panel 4 in Control House and click ACK ALARMS.", "ControlPanel_4_Protection"));
                    _steps.Add(new LabStep("L3_ISO", "Open 89-L1 and Apply LOTO", "Walk to Bay 1, open 89-L1, and press [L] to lock it out.", "89-L1"));
                    _steps.Add(new LabStep("L3_TIE", "Close 52-T to Restore Bus A", "Use Panel 3 to close 52-T and re-energize Bus A from TR-2.", "52-T"));
                    break;

                case LabScenarioId.Lab4ParallelSynchrocheck:
                    ActiveLabTitle = "Lab 4 — Parallel Operation & Synchrocheck (ANSI 25)";
                    ActiveLabObjective = "Observe ANSI 25 blocking with mismatched taps, match OLTC taps, close 52-T, and zero circulating current.";
                    _engine.RequestTapChange("TR-1", 4);
                    _engine.RequestTapChange("TR-2", 0);
                    _steps.Add(new LabStep("L4_BLK", "Attempt Closing 52-T (Observe ANSI 25 Block)", "On Panel 3, click CLOSE on 52-T while TR-1 (+4) and TR-2 (0) are out of sync.", "ControlPanel_3_TieAndDc"));
                    _steps.Add(new LabStep("L4_SYNC", "Match TR-1 & TR-2 Taps Within 3.5%", "Adjust TR-1 / TR-2 OLTC taps on Panels 1 & 2 until Panel 4 shows IN SYNC.", "ControlPanel_1_Bay1"));
                    _steps.Add(new LabStep("L4_TIE", "Close 52-T to Parallel Transformers", "On Panel 3, close 52-T cleanly.", "ControlPanel_3_TieAndDc"));
                    _steps.Add(new LabStep("L4_ZERO", "Zero Out Circulating Current (< 2 A)", "Match TR-1 and TR-2 taps identically so I_circ < 2 A.", "ControlPanel_2_Bay2"));
                    break;

                case LabScenarioId.Sandbox:
                default:
                    ActiveLabTitle = "Sandbox Mode (Free Operation)";
                    ActiveLabObjective = "Operate any breaker, disconnector, OLTC tap, LOTO lock, or fault test freely.";
                    IsLabComplete = false;
                    break;
            }
        }

        private void EvaluateSteps()
        {
            if (_engine == null || _steps.Count == 0)
            {
                return;
            }

            switch (ActiveScenario)
            {
                case LabScenarioId.Lab1SafeIsolationN1:
                    _steps[0].IsCompleted = _engine.GetSwitch("52-T").IsClosed;
                    _steps[1].IsCompleted = _engine.GetSwitch("52-T1").IsOpen && _engine.GetSwitch("52-L1").IsOpen;
                    _steps[2].IsCompleted = _engine.GetSwitch("89-L1").IsOpen;
                    _steps[3].IsCompleted = _engine.GetSwitch("89-L1").IsLockedOut;
                    _steps[4].IsCompleted = _verifiedDeadNodes.Contains("NODE_TR1_HV");
                    _steps[5].IsCompleted = _steps[4].IsCompleted && _engine.GetSwitch("89G-HV1").IsClosed;
                    break;

                case LabScenarioId.Lab2VoltageAndPowerFactor:
                    _steps[0].IsCompleted = _engine.GetSwitch("52-F3").IsClosed;
                    BusNode busA = _engine.GetNode("BUS_A_13KV");
                    BusNode busB = _engine.GetNode("BUS_B_13KV");
                    bool busAOk = busA.State == EnergizationState.Energized13kV && busA.VoltagePu >= 0.98 && busA.VoltagePu <= 1.02;
                    bool busBOk = busB.State == EnergizationState.Energized13kV && busB.VoltagePu >= 0.98 && busB.VoltagePu <= 1.02;
                    _steps[1].IsCompleted = _steps[0].IsCompleted && busAOk && busBOk && _engine.CirculatingCurrentAmps < 5.0;
                    break;

                case LabScenarioId.Lab3ThermalAndProtection:
                    _steps[0].IsCompleted = _scannedHotspots.Contains("89-L2");
                    _steps[1].IsCompleted = _steps[0].IsCompleted && !_engine.Annunciator.HasAnyActiveUnacked;
                    SwitchDevice sw89L1 = _engine.GetSwitch("89-L1");
                    _steps[2].IsCompleted = _steps[0].IsCompleted && sw89L1.IsOpen && sw89L1.IsLockedOut;
                    _steps[3].IsCompleted = _steps[2].IsCompleted
                        && _engine.GetSwitch("52-T").IsClosed
                        && _engine.GetNode("BUS_A_13KV").State == EnergizationState.Energized13kV;
                    break;

                case LabScenarioId.Lab4ParallelSynchrocheck:
                    _steps[0].IsCompleted = _lab4SyncBlockObserved;
                    bool inSync = _engine.ProtectionRelays.EvaluateSynchrocheck(_engine, out _, out _);
                    _steps[1].IsCompleted = _steps[0].IsCompleted && inSync;
                    _steps[2].IsCompleted = _steps[1].IsCompleted && _engine.GetSwitch("52-T").IsClosed;
                    _steps[3].IsCompleted = _steps[2].IsCompleted && _engine.CirculatingCurrentAmps < 2.0;
                    break;
            }

            int nextIndex = _steps.Count;
            for (int i = 0; i < _steps.Count; i++)
            {
                if (!_steps[i].IsCompleted)
                {
                    nextIndex = i;
                    break;
                }
            }

            CurrentStepIndex = nextIndex;
            IsLabComplete = _steps.Count > 0 && nextIndex >= _steps.Count;
        }

        private void SubscribeEngine()
        {
            if (_engine == null)
            {
                return;
            }

            _engine.OnGridUpdated += HandleGridUpdated;
            _engine.OnOperationBlocked += HandleOperationBlocked;
            _engine.OnFaultTriggered += HandleFaultTriggered;
            _engine.Annunciator.OnAlarmsUpdated += HandleAlarmsUpdated;
        }

        private void UnsubscribeEngine()
        {
            if (_engine == null)
            {
                return;
            }

            _engine.OnGridUpdated -= HandleGridUpdated;
            _engine.OnOperationBlocked -= HandleOperationBlocked;
            _engine.OnFaultTriggered -= HandleFaultTriggered;
            _engine.Annunciator.OnAlarmsUpdated -= HandleAlarmsUpdated;
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            if (ActiveScenario == LabScenarioId.Sandbox)
            {
                return;
            }

            EvaluateSteps();
            OnLabStateUpdated?.Invoke(this);
        }

        private void HandleAlarmsUpdated(AlarmAnnunciator annunciator)
        {
            if (ActiveScenario == LabScenarioId.Sandbox)
            {
                return;
            }

            EvaluateSteps();
            OnLabStateUpdated?.Invoke(this);
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            if (ActiveScenario == LabScenarioId.Sandbox || result == null)
            {
                return;
            }

            if (ActiveScenario == LabScenarioId.Lab4ParallelSynchrocheck
                && string.Equals(result.DeviceId, "52-T", StringComparison.Ordinal)
                && result.Reason.IndexOf("ANSI 25", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _lab4SyncBlockObserved = true;
                EvaluateSteps();
                OnLabStateUpdated?.Invoke(this);
                return;
            }

            if (result.WouldTriggerFault)
            {
                SafetyViolations++;
                OnLabStateUpdated?.Invoke(this);
            }
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            if (ActiveScenario == LabScenarioId.Sandbox || fault == null)
            {
                return;
            }

            if (fault.FaultType == FaultType.ArcFlashDisconnector || fault.FaultType == FaultType.BoltedGroundFault)
            {
                SafetyViolations++;
                OnLabStateUpdated?.Invoke(this);
            }
        }
    }
}
