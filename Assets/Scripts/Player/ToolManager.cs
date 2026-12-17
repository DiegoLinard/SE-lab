using System;
using SELab.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SELab.Player
{
    /// <summary>
    /// Manages the active field tool (Hands / Voltage Detector) and Engineering X-Ray mode.
    /// </summary>
    public sealed class ToolManager : MonoBehaviour
    {
        private InputAction _selectHandsAction;
        private InputAction _selectDetectorAction;
        private InputAction _toggleXRayAction;

        public ToolType ActiveTool { get; private set; } = ToolType.Hands;
        public bool IsXRayEnabled { get; private set; }
        public bool InputEnabled { get; set; } = true;

        public event Action<ToolType> OnToolChanged;
        public event Action<bool> OnXRayToggled;

        private void Awake()
        {
            _selectHandsAction = new InputAction("SelectHands", InputActionType.Button);
            _selectHandsAction.AddBinding("<Keyboard>/1");
            _selectHandsAction.AddBinding("<Keyboard>/numpad1");
            _selectHandsAction.performed += OnSelectHandsPerformed;

            _selectDetectorAction = new InputAction("SelectVoltageDetector", InputActionType.Button);
            _selectDetectorAction.AddBinding("<Keyboard>/2");
            _selectDetectorAction.AddBinding("<Keyboard>/numpad2");
            _selectDetectorAction.performed += OnSelectDetectorPerformed;

            _toggleXRayAction = new InputAction("ToggleXRay", InputActionType.Button);
            _toggleXRayAction.AddBinding("<Keyboard>/x");
            _toggleXRayAction.performed += OnToggleXRayPerformed;
        }

        private void OnEnable()
        {
            _selectHandsAction?.Enable();
            _selectDetectorAction?.Enable();
            _toggleXRayAction?.Enable();
        }

        private void OnDisable()
        {
            _selectHandsAction?.Disable();
            _selectDetectorAction?.Disable();
            _toggleXRayAction?.Disable();
        }

        private void OnDestroy()
        {
            if (_selectHandsAction != null)
            {
                _selectHandsAction.performed -= OnSelectHandsPerformed;
                _selectHandsAction.Dispose();
            }

            if (_selectDetectorAction != null)
            {
                _selectDetectorAction.performed -= OnSelectDetectorPerformed;
                _selectDetectorAction.Dispose();
            }

            if (_toggleXRayAction != null)
            {
                _toggleXRayAction.performed -= OnToggleXRayPerformed;
                _toggleXRayAction.Dispose();
            }
        }

        public void SelectTool(ToolType tool)
        {
            if (ActiveTool == tool)
            {
                return;
            }

            ActiveTool = tool;
            OnToolChanged?.Invoke(ActiveTool);
        }

        public void SetXRayEnabled(bool enabled)
        {
            if (IsXRayEnabled == enabled)
            {
                return;
            }

            IsXRayEnabled = enabled;
            OnXRayToggled?.Invoke(IsXRayEnabled);
        }

        public void ToggleXRay()
        {
            SetXRayEnabled(!IsXRayEnabled);
        }

        private void OnSelectHandsPerformed(InputAction.CallbackContext context)
        {
            if (InputEnabled)
            {
                SelectTool(ToolType.Hands);
            }
        }

        private void OnSelectDetectorPerformed(InputAction.CallbackContext context)
        {
            if (InputEnabled)
            {
                SelectTool(ToolType.VoltageDetector);
            }
        }

        private void OnToggleXRayPerformed(InputAction.CallbackContext context)
        {
            if (InputEnabled)
            {
                ToggleXRay();
            }
        }
    }
}
