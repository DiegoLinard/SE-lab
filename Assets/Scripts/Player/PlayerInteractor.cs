using System;
using SELab.Sim;
using SELab.UI;
using SELab.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SELab.Player
{
    /// <summary>
    /// Casts a center-screen interaction ray (3.5m), manages hover highlights, HUD prompts,
    /// equipment nameplate inspection, and Voltage Detector (Hot Stick) testing.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private float interactionRange = 3.5f;
        [SerializeField] private LayerMask interactionLayers = ~0;
        [SerializeField] private float voltageTestRepeatInterval = 0.35f;

        private InputAction _interactAction;
        private InputAction _inspectAction;
        private InputAction _lotoAction;
        private InputAction _controlModeAction;

        private IInteractable _currentInteractable;
        private IVoltageTestable _currentVoltageTestable;
        private string _currentPrompt = string.Empty;
        private float _voltageTestHoldTimer;

        public bool InteractionEnabled { get; set; } = true;
        public IInteractable CurrentInteractable => IsUnityObjectAlive(_currentInteractable) ? _currentInteractable : null;
        public IVoltageTestable CurrentVoltageTestable => IsUnityObjectAlive(_currentVoltageTestable) ? _currentVoltageTestable : null;

        public event Action<string> OnPromptChanged;
        public event Action<EquipmentNameplate> OnInspectNameplate;
        public event Action<string, EnergizationState> OnVoltageTested;
        public event Action OnPhasorProbePinToggled;

        private void Awake()
        {
            ResolveDependencies();

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Mouse>/leftButton");
            _interactAction.performed += OnInteractPerformed;

            _inspectAction = new InputAction("InspectNameplate", InputActionType.Button);
            _inspectAction.AddBinding("<Keyboard>/i");
            _inspectAction.performed += OnInspectPerformed;

            _lotoAction = new InputAction("ToggleLoto", InputActionType.Button);
            _lotoAction.AddBinding("<Keyboard>/l");
            _lotoAction.performed += OnLotoPerformed;

            _controlModeAction = new InputAction("ToggleControlMode", InputActionType.Button);
            _controlModeAction.AddBinding("<Keyboard>/m");
            _controlModeAction.performed += OnControlModePerformed;
        }

        private void OnEnable()
        {
            _interactAction?.Enable();
            _inspectAction?.Enable();
            _lotoAction?.Enable();
            _controlModeAction?.Enable();
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            _interactAction?.Disable();
            _inspectAction?.Disable();
            _lotoAction?.Disable();
            _controlModeAction?.Disable();
            ClearTargets();
        }

        private void OnDestroy()
        {
            if (_interactAction != null)
            {
                _interactAction.performed -= OnInteractPerformed;
                _interactAction.Dispose();
            }

            if (_inspectAction != null)
            {
                _inspectAction.performed -= OnInspectPerformed;
                _inspectAction.Dispose();
            }

            if (_lotoAction != null)
            {
                _lotoAction.performed -= OnLotoPerformed;
                _lotoAction.Dispose();
            }

            if (_controlModeAction != null)
            {
                _controlModeAction.performed -= OnControlModePerformed;
                _controlModeAction.Dispose();
            }
        }

        private void Update()
        {
            if (IsInteractionBlocked() || targetCamera == null)
            {
                ClearTargets();
                _voltageTestHoldTimer = 0f;
                return;
            }

            Ray ray = targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            IInteractable hitInteractable = null;
            IVoltageTestable hitTestable = null;

            if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactionLayers, QueryTriggerInteraction.Ignore))
            {
                hitInteractable = hit.collider.GetComponentInParent<IInteractable>();
                hitTestable = hit.collider.GetComponentInParent<IVoltageTestable>();
            }

            UpdateInteractableTarget(hitInteractable);

            bool testableChanged = !ReferenceEquals(_currentVoltageTestable, hitTestable);
            _currentVoltageTestable = hitTestable;

            ToolType activeTool = GetActiveTool();
            SetPrompt(BuildCurrentPrompt(activeTool));

            if (activeTool == ToolType.VoltageDetector
                && _interactAction != null
                && _interactAction.IsPressed()
                && IsUnityObjectAlive(_currentVoltageTestable))
            {
                if (testableChanged)
                {
                    EmitVoltageTest(_currentVoltageTestable);
                    _voltageTestHoldTimer = 0f;
                }
                else
                {
                    _voltageTestHoldTimer += Time.deltaTime;
                    if (_voltageTestHoldTimer >= voltageTestRepeatInterval)
                    {
                        EmitVoltageTest(_currentVoltageTestable);
                        _voltageTestHoldTimer = 0f;
                    }
                }
            }
            else
            {
                _voltageTestHoldTimer = 0f;
            }
        }

        public void Configure(Camera cameraRef, ToolManager tools, FocusCameraController focusController)
        {
            targetCamera = cameraRef;
            toolManager = tools;
            focusCameraController = focusController;
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (IsInteractionBlocked())
            {
                return;
            }

            ToolType activeTool = GetActiveTool();

            if (activeTool == ToolType.VoltageDetector && IsUnityObjectAlive(_currentVoltageTestable))
            {
                EmitVoltageTest(_currentVoltageTestable);
                _voltageTestHoldTimer = 0f;
            }
            else if (activeTool == ToolType.PhasorProbe)
            {
                OnPhasorProbePinToggled?.Invoke();
            }

            if (IsUnityObjectAlive(_currentInteractable))
            {
                _currentInteractable.Interact(activeTool);
            }
        }

        private void OnInspectPerformed(InputAction.CallbackContext context)
        {
            if (IsInteractionBlocked())
            {
                return;
            }

            if (!IsUnityObjectAlive(_currentInteractable))
            {
                return;
            }

            EquipmentNameplate nameplate = _currentInteractable.GetNameplate();
            if (nameplate != null)
            {
                OnInspectNameplate?.Invoke(nameplate);
            }
        }

        private void OnLotoPerformed(InputAction.CallbackContext context)
        {
            if (IsInteractionBlocked())
            {
                return;
            }

            if (CurrentInteractable is SwitchEquipment3D switchEq)
            {
                switchEq.ToggleLoto();
            }
        }

        private void OnControlModePerformed(InputAction.CallbackContext context)
        {
            if (IsInteractionBlocked())
            {
                return;
            }

            if (CurrentInteractable is SwitchEquipment3D switchEq)
            {
                switchEq.ToggleControlMode();
            }
        }

        private void UpdateInteractableTarget(IInteractable hitInteractable)
        {
            if (ReferenceEquals(_currentInteractable, hitInteractable))
            {
                return;
            }

            if (IsUnityObjectAlive(_currentInteractable))
            {
                _currentInteractable.SetHighlighted(false);
            }

            _currentInteractable = hitInteractable;

            if (IsUnityObjectAlive(_currentInteractable))
            {
                _currentInteractable.SetHighlighted(true);
            }
        }

        private string BuildCurrentPrompt(ToolType activeTool)
        {
            if (IsUnityObjectAlive(_currentInteractable))
            {
                string prompt = _currentInteractable.GetInteractionPrompt(activeTool);
                if (!string.IsNullOrEmpty(prompt))
                {
                    return prompt;
                }
            }

            if (activeTool == ToolType.VoltageDetector && IsUnityObjectAlive(_currentVoltageTestable))
            {
                return LocalizationManager.Format("prompt.test_voltage_node", _currentVoltageTestable.NodeId);
            }

            return string.Empty;
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            if (!IsInteractionBlocked())
            {
                SetPrompt(BuildCurrentPrompt(GetActiveTool()));
            }
        }

        private void EmitVoltageTest(IVoltageTestable testable)
        {
            if (!IsUnityObjectAlive(testable))
            {
                return;
            }

            OnVoltageTested?.Invoke(testable.NodeId, testable.GetEnergizationState());
        }

        private void ClearTargets()
        {
            UpdateInteractableTarget(null);
            _currentVoltageTestable = null;
            SetPrompt(string.Empty);
        }

        private void SetPrompt(string prompt)
        {
            string normalized = prompt ?? string.Empty;
            if (string.Equals(_currentPrompt, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _currentPrompt = normalized;
            OnPromptChanged?.Invoke(_currentPrompt);
        }

        private bool IsInteractionBlocked()
        {
            if (!InteractionEnabled)
            {
                return true;
            }

            return focusCameraController != null && focusCameraController.IsFocused;
        }

        private ToolType GetActiveTool()
        {
            return toolManager != null ? toolManager.ActiveTool : ToolType.Hands;
        }

        private void ResolveDependencies()
        {
            if (toolManager == null)
            {
                toolManager = GetComponent<ToolManager>();
            }

            if (focusCameraController == null)
            {
                focusCameraController = GetComponent<FocusCameraController>();
            }

            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }
        }

        private static bool IsUnityObjectAlive(object instance)
        {
            if (instance == null)
            {
                return false;
            }

            if (instance is UnityEngine.Object unityObj)
            {
                return unityObj != null;
            }

            return true;
        }
    }
}
