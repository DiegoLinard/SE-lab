using System;
using System.Collections.Generic;
using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Bridges the pure C# SubstationEngine with Unity 3D equipment, audio, and UI.
    /// </summary>
    public sealed class SubstationController : MonoBehaviour
    {
        [SerializeField] private StationPreset stationPreset = StationPreset.Slice1SingleBay;

        private SubstationEngine _engine;
        private readonly Dictionary<string, Transform> _equipmentAnchors = new Dictionary<string, Transform>(StringComparer.Ordinal);
        private float _thermalBroadcastTimer;

        public StationPreset Preset => stationPreset;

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

        private void Awake()
        {
            EnsureInitialized();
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
            UnsubscribeEngine(_engine);
            _engine = CreateEngineForPreset();
            SubscribeEngine(_engine);

            OnStationReset?.Invoke(_engine);
            OnInterlocksChanged?.Invoke(_engine.InterlocksEnabled);
            OnGridUpdated?.Invoke(_engine);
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
