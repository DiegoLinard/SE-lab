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
        private SubstationEngine _engine;
        private readonly Dictionary<string, Transform> _equipmentAnchors = new Dictionary<string, Transform>(StringComparer.Ordinal);

        public SubstationEngine Engine
        {
            get
            {
                EnsureInitialized();
                return _engine;
            }
        }

        public event Action<SubstationEngine> OnGridUpdated;
        public event Action<InterlockResult> OnOperationBlocked;
        public event Action<FaultEvent> OnFaultTriggered;
        public event Action<bool> OnInterlocksChanged;
        public event Action<SubstationEngine> OnStationReset;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            UnsubscribeEngine(_engine);
        }

        public bool RequestSwitchState(string deviceId, SwitchState targetState)
        {
            return Engine.RequestSwitchState(deviceId, targetState);
        }

        public bool ToggleSwitch(string deviceId)
        {
            SwitchDevice sw = Engine.GetSwitch(deviceId);
            SwitchState target = sw.IsClosed ? SwitchState.Open : SwitchState.Closed;
            return Engine.RequestSwitchState(deviceId, target);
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

        public void ResetStation()
        {
            UnsubscribeEngine(_engine);
            _engine = SubstationFactory.CreateSlice1Station();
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

            _engine = SubstationFactory.CreateSlice1Station();
            SubscribeEngine(_engine);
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
