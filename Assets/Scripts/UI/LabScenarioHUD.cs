using System.Text;
using SELab.Player;
using SELab.Sim.Labs;
using SELab.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Lab Scenario Selector ([F1]) and non-blocking top-right Objective Checklist HUD.
    /// </summary>
    public sealed class LabScenarioHUD : MonoBehaviour
    {
        [SerializeField] private SubstationController substationController;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ToolManager toolManager;

        [Header("Checklist Overlay")]
        [SerializeField] private GameObject checklistRoot;
        [SerializeField] private Text checklistHeaderText;
        [SerializeField] private Text checklistBodyText;

        [Header("Lab Selector Modal [F1]")]
        [SerializeField] private GameObject selectorModalRoot;
        [SerializeField] private Button btnSandbox;
        [SerializeField] private Button btnLab1;
        [SerializeField] private Button btnLab2;
        [SerializeField] private Button btnLab3;
        [SerializeField] private Button btnLab4;
        [SerializeField] private Button btnCloseSelector;

        private InputAction _toggleMenuAction;
        private InputAction _escapeAction;
        private bool _isMenuOpen;
        private int _openedFrame = -1;

        public bool IsSelectorOpen => _isMenuOpen;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (firstPersonController == null) firstPersonController = FindFirstObjectByType<FirstPersonController>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();

            _toggleMenuAction = new InputAction("ToggleLabSelector", InputActionType.Button);
            _toggleMenuAction.AddBinding("<Keyboard>/f1");
            _toggleMenuAction.performed += OnToggleMenuPerformed;

            _escapeAction = new InputAction("CloseLabSelector", InputActionType.Button);
            _escapeAction.AddBinding("<Keyboard>/escape");
            _escapeAction.performed += OnEscapePerformed;
        }

        private void OnEnable()
        {
            _toggleMenuAction?.Enable();
            _escapeAction?.Enable();
            if (substationController != null)
            {
                substationController.OnLabStateUpdated += HandleLabStateUpdated;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            _toggleMenuAction?.Disable();
            _escapeAction?.Disable();
            if (substationController != null)
            {
                substationController.OnLabStateUpdated -= HandleLabStateUpdated;
            }
        }

        private void OnDestroy()
        {
            if (_toggleMenuAction != null)
            {
                _toggleMenuAction.performed -= OnToggleMenuPerformed;
                _toggleMenuAction.Dispose();
            }

            if (_escapeAction != null)
            {
                _escapeAction.performed -= OnEscapePerformed;
                _escapeAction.Dispose();
            }
        }

        private void Start()
        {
            WireSelectorButton(btnSandbox, LabScenarioId.Sandbox);
            WireSelectorButton(btnLab1, LabScenarioId.Lab1SafeIsolationN1);
            WireSelectorButton(btnLab2, LabScenarioId.Lab2VoltageAndPowerFactor);
            WireSelectorButton(btnLab3, LabScenarioId.Lab3ThermalAndProtection);
            WireSelectorButton(btnLab4, LabScenarioId.Lab4ParallelSynchrocheck);

            if (btnCloseSelector != null)
            {
                btnCloseSelector.onClick.RemoveAllListeners();
                btnCloseSelector.onClick.AddListener(CloseSelector);
            }

            if (selectorModalRoot != null)
            {
                selectorModalRoot.SetActive(false);
            }

            RefreshChecklist();
        }

        public void Configure(
            SubstationController controller,
            FirstPersonController fpsController,
            FocusCameraController focusController,
            PlayerInteractor interactor,
            ToolManager tools,
            GameObject checklistBox,
            Text checklistHeader,
            Text checklistBody,
            GameObject modalRoot,
            Button sandboxBtn,
            Button lab1Btn,
            Button lab2Btn,
            Button lab3Btn,
            Button lab4Btn,
            Button closeBtn)
        {
            substationController = controller;
            firstPersonController = fpsController;
            focusCameraController = focusController;
            playerInteractor = interactor;
            toolManager = tools;
            checklistRoot = checklistBox;
            checklistHeaderText = checklistHeader;
            checklistBodyText = checklistBody;
            selectorModalRoot = modalRoot;
            btnSandbox = sandboxBtn;
            btnLab1 = lab1Btn;
            btnLab2 = lab2Btn;
            btnLab3 = lab3Btn;
            btnLab4 = lab4Btn;
            btnCloseSelector = closeBtn;
        }

        public void OpenSelector()
        {
            if (_isMenuOpen)
            {
                return;
            }

            _isMenuOpen = true;
            _openedFrame = Time.frameCount;

            if (selectorModalRoot != null)
            {
                selectorModalRoot.SetActive(true);
            }

            firstPersonController?.SetMovementEnabled(false);
            if (playerInteractor != null) playerInteractor.InteractionEnabled = false;
            if (toolManager != null) toolManager.InputEnabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseSelector()
        {
            if (!_isMenuOpen)
            {
                return;
            }

            _isMenuOpen = false;
            LastClosedFrame = Time.frameCount;
            if (selectorModalRoot != null)
            {
                selectorModalRoot.SetActive(false);
            }

            if (playerInteractor != null) playerInteractor.InteractionEnabled = true;
            if (toolManager != null) toolManager.InputEnabled = true;

            bool stayUnlocked = focusCameraController != null && focusCameraController.IsFocused;
            if (!stayUnlocked)
            {
                firstPersonController?.SetMovementEnabled(true);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void WireSelectorButton(Button btn, LabScenarioId scenarioId)
        {
            if (btn == null)
            {
                return;
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                substationController?.StartLabScenario(scenarioId);
                CloseSelector();
            });
        }

        private void OnToggleMenuPerformed(InputAction.CallbackContext context)
        {
            if (_isMenuOpen)
            {
                if (Time.frameCount > _openedFrame)
                {
                    CloseSelector();
                }
            }
            else
            {
                if (toolManager != null && !toolManager.InputEnabled)
                {
                    return;
                }

                OpenSelector();
            }
        }

        private void OnEscapePerformed(InputAction.CallbackContext context)
        {
            if (_isMenuOpen && Time.frameCount > _openedFrame)
            {
                CloseSelector();
            }
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            RefreshChecklist();
        }

        private void HandleLabStateUpdated(LabScenarioEngine labEngine)
        {
            RefreshChecklist();
        }

        private void RefreshChecklist()
        {
            if (checklistRoot == null || substationController == null)
            {
                return;
            }

            LabScenarioEngine lab = substationController.LabEngine;
            bool showChecklist = lab.ActiveScenario != LabScenarioId.Sandbox;
            checklistRoot.SetActive(showChecklist);

            if (!showChecklist)
            {
                return;
            }

            string labTitle = LocalizationManager.GetLabTitle(lab.ActiveScenario, lab.ActiveLabTitle);
            if (checklistHeaderText != null)
            {
                checklistHeaderText.text = lab.IsLabComplete
                    ? labTitle + LocalizationManager.Get("lab.checklist.complete_suffix")
                    : labTitle;
            }

            if (checklistBodyText != null)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < lab.Steps.Count; i++)
                {
                    LabStep step = lab.Steps[i];
                    string marker = step.IsCompleted ? "[OK]" : (i == lab.CurrentStepIndex ? "[>]" : "[ ]");
                    sb.AppendLine($"{marker} {LocalizationManager.GetLabStepTitle(step.StepId, step.Title)}");
                }

                sb.AppendLine();
                sb.AppendLine(LocalizationManager.Format("lab.checklist.violations", lab.SafetyViolations));

                if (lab.IsLabComplete)
                {
                    sb.Append(LocalizationManager.Get("lab.checklist.all_done"));
                }
                else if (lab.CurrentStep != null)
                {
                    sb.Append(LocalizationManager.Format("lab.checklist.hint",
                        LocalizationManager.GetLabStepHint(lab.CurrentStep.StepId, lab.CurrentStep.Hint)));
                }

                checklistBodyText.text = sb.ToString();
            }
        }
    }
}
