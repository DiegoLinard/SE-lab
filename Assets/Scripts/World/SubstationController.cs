using System;
using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using SELab.Sim.Labs;
using SELab.UI;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Bridges the pure C# SubstationEngine with Unity 3D equipment, audio, and UI.
    /// </summary>
    public sealed class SubstationController : MonoBehaviour
    {
        [SerializeField] private StationPreset stationPreset = StationPreset.Slice1SingleBay;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ThermalCameraHUD thermalCameraHud;

        private SubstationEngine _engine;
        private readonly LabScenarioEngine _labEngine = new LabScenarioEngine();
        private readonly Dictionary<string, Transform> _equipmentAnchors = new Dictionary<string, Transform>(StringComparer.Ordinal);
        private float _thermalBroadcastTimer;

        public StationPreset Preset => stationPreset;
        public LabScenarioEngine LabEngine => _labEngine;

        public SubstationEngine Engine
        {
            get
            {
                EnsureInitialized();
                return _engine;
            }
        }

        public event Action<SubstationEngine> OnGridUpdated;
        public event Action<SubstationEngine> OnThermalUpdated;
        public event Action<InterlockResult> OnOperationBlocked;
        public event Action<FaultEvent> OnFaultTriggered;
        public event Action<bool> OnInterlocksChanged;
        public event Action<SubstationEngine> OnStationReset;
        public event Action<AlarmAnnunciator> OnAlarmsUpdated;
        public event Action<LabScenarioEngine> OnLabStateUpdated;

        private void Awake()
        {
            EnsureInitialized();
            _labEngine.OnLabStateUpdated += HandleLabStateUpdated;
        }

        private void Start()
        {
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (thermalCameraHud == null) thermalCameraHud = FindFirstObjectByType<ThermalCameraHUD>();

            if (playerInteractor != null)
            {
                playerInteractor.OnVoltageTested += NotifyVoltageTested;
            }

            if (thermalCameraHud != null)
            {
                thermalCameraHud.OnThermalTargetScanned += NotifyThermalScanned;
            }

            if (SessionLaunchConfig.TryConsumePendingLaunch(out SessionEntryMode entryMode))
            {
                ApplySessionEntryMode(entryMode);
            }
        }

        private void ApplySessionEntryMode(SessionEntryMode entryMode)
        {
            switch (entryMode)
            {
                case SessionEntryMode.GuidedTour:
                    GuideDroneController drone = FindFirstObjectByType<GuideDroneController>();
                    if (drone != null)
                    {
                        drone.StartGuidedTour();
                    }
                    break;
                case SessionEntryMode.Lab1:
                    StartLabScenario(LabScenarioId.Lab1SafeIsolationN1);
                    break;
                case SessionEntryMode.Lab2:
                    StartLabScenario(LabScenarioId.Lab2VoltageAndPowerFactor);
                    break;
                case SessionEntryMode.Lab3:
                    StartLabScenario(LabScenarioId.Lab3ThermalAndProtection);
                    break;
                case SessionEntryMode.Lab4:
                    StartLabScenario(LabScenarioId.Lab4ParallelSynchrocheck);
                    break;
                case SessionEntryMode.Sandbox:
                default:
                    break;
            }
        }

        private void Update()
        {
            if (_engine == null)
            {
                return;
            }

            _engine.StepThermal(Time.deltaTime);
            _thermalBroadcastTimer += Time.deltaTime;
            if (_thermalBroadcastTimer >= 0.25f)
            {
                _thermalBroadcastTimer = 0f;
                OnThermalUpdated?.Invoke(_engine);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEngine(_engine);
            _labEngine.OnLabStateUpdated -= HandleLabStateUpdated;

            if (playerInteractor != null)
            {
                playerInteractor.OnVoltageTested -= NotifyVoltageTested;
            }

            if (thermalCameraHud != null)
            {
                thermalCameraHud.OnThermalTargetScanned -= NotifyThermalScanned;
            }
        }

        public void ConfigureDiagnostics(PlayerInteractor interactor, ThermalCameraHUD thermalHud)
        {
            playerInteractor = interactor;
            thermalCameraHud = thermalHud;
        }

        public bool RequestSwitchState(
            string deviceId,
            SwitchState targetState,
            OperationOrigin origin = OperationOrigin.RemotePanel)
        {
            return Engine.RequestSwitchState(deviceId, targetState, origin);
        }

        public bool ToggleSwitch(string deviceId, OperationOrigin origin = OperationOrigin.LocalYard)
        {
            SwitchDevice sw = Engine.GetSwitch(deviceId);
            SwitchState target = sw.IsClosed ? SwitchState.Open : SwitchState.Closed;
            return Engine.RequestSwitchState(deviceId, target, origin);
        }

        public bool RequestLotoToggle(string deviceId)
        {
            return Engine.RequestLotoToggle(deviceId);
        }

        public bool RequestControlModeToggle(string deviceId)
        {
            return Engine.RequestControlModeToggle(deviceId);
        }

        public bool StepTapUp(string transformerId = "TR-1")
        {
            return Engine.StepTapUp(transformerId);
        }

        public bool StepTapDown(string transformerId = "TR-1")
        {
            return Engine.StepTapDown(transformerId);
        }

        public void SetInterlocksEnabled(bool enabled)
        {
            if (Engine.InterlocksEnabled == enabled)
            {
                return;
            }

            Engine.InterlocksEnabled = enabled;
            OnInterlocksChanged?.Invoke(enabled);
            OnGridUpdated?.Invoke(Engine);
        }

        public void SetStationPreset(StationPreset preset)
        {
            stationPreset = preset;
        }

        public void ResetStation()
        {
            LabScenarioId activeLab = _labEngine.ActiveScenario;
            UnsubscribeEngine(_engine);
            _engine = CreateEngineForPreset();
            SubscribeEngine(_engine);
            _labEngine.StartScenario(activeLab, _engine);

            OnStationReset?.Invoke(_engine);
            OnInterlocksChanged?.Invoke(_engine.InterlocksEnabled);
            OnAlarmsUpdated?.Invoke(_engine.Annunciator);
            OnGridUpdated?.Invoke(_engine);
        }

        public void StartLabScenario(LabScenarioId scenarioId)
        {
            UnsubscribeEngine(_engine);
            _engine = CreateEngineForPreset();
            SubscribeEngine(_engine);
            _labEngine.StartScenario(scenarioId, _engine);

            OnStationReset?.Invoke(_engine);
            OnInterlocksChanged?.Invoke(_engine.InterlocksEnabled);
            OnAlarmsUpdated?.Invoke(_engine.Annunciator);
            OnGridUpdated?.Invoke(_engine);
        }

        public void AcknowledgeAllAlarms()
        {
            Engine.Annunciator.AcknowledgeAll();
        }

        public void ResetClearedAlarms()
        {
            Engine.Annunciator.ResetClearedAlarms();
        }

        public void InjectFeederOvercurrentFault(string breakerId)
        {
            Engine.InjectFeederOvercurrentFault(breakerId);
        }

        public void InjectTransformerInternalFault(string transformerId)
        {
            Engine.InjectTransformerInternalFault(transformerId);
        }

        public void ClearInjectedFaults()
        {
            Engine.ClearInjectedFaults();
        }

        public void NotifyVoltageTested(string nodeId, EnergizationState state)
        {
            _labEngine.NotifyVoltageTested(nodeId, state);
        }

        public void NotifyThermalScanned(string deviceId, double tempC)
        {
            _labEngine.NotifyThermalScanned(deviceId, tempC);
        }

        public void RegisterEquipmentTransform(string deviceId, Transform anchor)
        {
            if (string.IsNullOrWhiteSpace(deviceId) || anchor == null)
            {
                return;
            }

            _equipmentAnchors[deviceId] = anchor;
        }

        public bool TryGetEquipmentPosition(string deviceId, out Vector3 worldPos)
        {
            if (!string.IsNullOrEmpty(deviceId)
                && _equipmentAnchors.TryGetValue(deviceId, out Transform anchor)
                && anchor != null)
            {
                worldPos = anchor.position;
                return true;
            }

            worldPos = Vector3.zero;
            return false;
        }

        private void EnsureInitialized()
        {
            if (_engine != null)
            {
                return;
            }

            _engine = CreateEngineForPreset();
            SubscribeEngine(_engine);
        }

        private SubstationEngine CreateEngineForPreset()
        {
            return stationPreset == StationPreset.Slice2DualBay
                ? SubstationFactory.CreateSlice2Station()
                : SubstationFactory.CreateSlice1Station();
        }

        private void SubscribeEngine(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            engine.OnGridUpdated += HandleGridUpdated;
            engine.OnOperationBlocked += HandleOperationBlocked;
            engine.OnFaultTriggered += HandleFaultTriggered;
            engine.Annunciator.OnAlarmsUpdated += HandleAlarmsUpdated;
        }

        private void UnsubscribeEngine(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            engine.OnGridUpdated -= HandleGridUpdated;
            engine.OnOperationBlocked -= HandleOperationBlocked;
            engine.OnFaultTriggered -= HandleFaultTriggered;
            engine.Annunciator.OnAlarmsUpdated -= HandleAlarmsUpdated;
        }

        private void HandleAlarmsUpdated(AlarmAnnunciator annunciator)
        {
            OnAlarmsUpdated?.Invoke(annunciator);
        }

        private void HandleLabStateUpdated(LabScenarioEngine labEngine)
        {
            OnLabStateUpdated?.Invoke(labEngine);
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            OnGridUpdated?.Invoke(engine);
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            OnOperationBlocked?.Invoke(result);
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            OnFaultTriggered?.Invoke(fault);
        }
    }
}
