using SELab.Player;
using SELab.Sim;
using SELab.World;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Screen-space HUD displaying crosshair, context prompt, top-left status bar, and auto-fading toast alerts.
    /// </summary>
    public sealed class InteractionHUD : MonoBehaviour
    {
        private static readonly Color ToastBlockedColor = new Color(0.65f, 0.25f, 0.08f, 0.92f);
        private static readonly Color ToastLiveColor = new Color(0.75f, 0.14f, 0.14f, 0.92f);
        private static readonly Color ToastSafeColor = new Color(0.12f, 0.50f, 0.22f, 0.92f);
        private static readonly Color ToastInfoColor = new Color(0.14f, 0.26f, 0.42f, 0.92f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private FocusCameraController focusCameraController;

        [Header("HUD Elements")]
        [SerializeField] private GameObject crosshairObject;
        [SerializeField] private GameObject promptContainer;
        [SerializeField] private Text promptText;
        [SerializeField] private Text statusBarText;
        [SerializeField] private GameObject toastContainer;
        [SerializeField] private Image toastBackground;
        [SerializeField] private Text toastText;
        [SerializeField] private GameObject warningBadgeContainer;
        [SerializeField] private Image warningBadgeBackground;
        [SerializeField] private Text warningBadgeText;
        [SerializeField] private float toastDuration = 3.2f;

        private float _toastTimer;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (playerInteractor == null)
            {
                playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            }

            if (toolManager == null)
            {
                toolManager = FindFirstObjectByType<ToolManager>();
            }

            if (focusCameraController == null)
            {
                focusCameraController = FindFirstObjectByType<FocusCameraController>();
            }
        }

        private void OnEnable()
        {
            if (playerInteractor != null)
            {
                playerInteractor.OnPromptChanged += HandlePromptChanged;
                playerInteractor.OnVoltageTested += HandleVoltageTested;
            }

            if (toolManager != null)
            {
                toolManager.OnToolChanged += HandleToolChanged;
                toolManager.OnXRayToggled += HandleXRayToggled;
            }

            if (focusCameraController != null)
            {
                focusCameraController.OnFocusModeChanged += HandleFocusModeChanged;
            }

            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnOperationBlocked += HandleOperationBlocked;
                substationController.OnInterlocksChanged += HandleInterlocksChanged;
                substationController.OnStationReset += HandleStationReset;
            }
        }

        private void OnDisable()
        {
            if (playerInteractor != null)
            {
                playerInteractor.OnPromptChanged -= HandlePromptChanged;
                playerInteractor.OnVoltageTested -= HandleVoltageTested;
            }

            if (toolManager != null)
            {
                toolManager.OnToolChanged -= HandleToolChanged;
                toolManager.OnXRayToggled -= HandleXRayToggled;
            }

            if (focusCameraController != null)
            {
                focusCameraController.OnFocusModeChanged -= HandleFocusModeChanged;
            }

            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnOperationBlocked -= HandleOperationBlocked;
                substationController.OnInterlocksChanged -= HandleInterlocksChanged;
                substationController.OnStationReset -= HandleStationReset;
            }
        }

        private void Start()
        {
            if (toastContainer != null)
            {
                toastContainer.SetActive(false);
            }

            UpdateStatusBar();
            UpdateWarningBadge();
            HandlePromptChanged(string.Empty);
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && toastContainer != null)
                {
                    toastContainer.SetActive(false);
                }
            }
        }

        public void Configure(
            SubstationController controller,
            PlayerInteractor interactor,
            ToolManager tools,
            FocusCameraController focusController,
            GameObject crosshair,
            GameObject promptBox,
            Text promptTxt,
            Text statusTxt,
            GameObject toastBox,
            Image toastBg,
            Text toastTxt,
            GameObject warningBox = null,
            Image warningBg = null,
            Text warningTxt = null)
        {
            substationController = controller;
            playerInteractor = interactor;
            toolManager = tools;
            focusCameraController = focusController;
            crosshairObject = crosshair;
            promptContainer = promptBox;
            promptText = promptTxt;
            statusBarText = statusTxt;
            toastContainer = toastBox;
            toastBackground = toastBg;
            toastText = toastTxt;
            warningBadgeContainer = warningBox;
            warningBadgeBackground = warningBg;
            warningBadgeText = warningTxt;
        }

        private void HandlePromptChanged(string prompt)
        {
            if (focusCameraController != null && focusCameraController.IsFocused)
            {
                SetPromptVisible("FOCUS MODE — Click panel controls  |  [Esc / RMB] Exit");
                return;
            }

            SetPromptVisible(prompt);
        }

        private void HandleFocusModeChanged(bool isFocused)
        {
            UpdateCrosshairVisibility();

            if (isFocused)
            {
                SetPromptVisible("FOCUS MODE — Click panel controls  |  [Esc / RMB] Exit");
            }
            else
            {
                SetPromptVisible(string.Empty);
            }
        }

        private void HandleToolChanged(ToolType tool)
        {
            UpdateStatusBar();
            UpdateCrosshairVisibility();
        }

        private void UpdateCrosshairVisibility()
        {
            if (crosshairObject == null)
            {
                return;
            }

            bool isFocused = focusCameraController != null && focusCameraController.IsFocused;
            bool isThermal = toolManager != null && toolManager.ActiveTool == ToolType.ThermalCamera;
            crosshairObject.SetActive(!isFocused && !isThermal);
        }

        private void HandleXRayToggled(bool enabled)
        {
            UpdateStatusBar();
            ShowToast(enabled ? "Engineering X-Ray: ON (Red=69kV, Amber=13.8kV, Blue=Dead, Green=GND)" : "Engineering X-Ray: OFF", ToastInfoColor);
        }

        private void HandleInterlocksChanged(bool enabled)
        {
            UpdateStatusBar();
            ShowToast(
                enabled ? "Interlocks ENABLED (Safe Mode)" : "WARNING: Interlocks BYPASSED (Sandbox Mode)",
                enabled ? ToastSafeColor : ToastBlockedColor);
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            UpdateWarningBadge();
        }

        private void HandleStationReset(SubstationEngine engine)
        {
            UpdateStatusBar();
            UpdateWarningBadge();
            ShowToast("Substation Reset to Normal Energized State", ToastInfoColor);
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            if (result != null)
            {
                ShowToast(result.Reason, ToastBlockedColor);
            }
        }

        private void HandleVoltageTested(string nodeId, EnergizationState state)
        {
            string msg;
            Color color;

            switch (state)
            {
                case EnergizationState.Energized69kV:
                    msg = $"VOLTAGE DETECTOR [{nodeId}]: LIVE 69 kV — DANGER!";
                    color = ToastLiveColor;
                    break;
                case EnergizationState.Energized13kV:
                    msg = $"VOLTAGE DETECTOR [{nodeId}]: LIVE 13.8 kV — DANGER!";
                    color = ToastLiveColor;
                    break;
                case EnergizationState.Grounded:
                    msg = $"VOLTAGE DETECTOR [{nodeId}]: DEAD / EARTHED (0 V)";
                    color = ToastSafeColor;
                    break;
                case EnergizationState.DeEnergized:
                default:
                    msg = $"VOLTAGE DETECTOR [{nodeId}]: DE-ENERGIZED (0 V)";
                    color = ToastSafeColor;
                    break;
            }

            ShowToast(msg, color);
        }

        private void SetPromptVisible(string text)
        {
            bool visible = !string.IsNullOrEmpty(text);
            if (promptContainer != null)
            {
                promptContainer.SetActive(visible);
            }

            if (promptText != null)
            {
                promptText.text = text ?? string.Empty;
            }
        }

        private void ShowToast(string message, Color bgColor)
        {
            if (toastContainer != null)
            {
                toastContainer.SetActive(true);
            }

            if (toastBackground != null)
            {
                toastBackground.color = bgColor;
            }

            if (toastText != null)
            {
                toastText.text = message;
            }

            _toastTimer = toastDuration;
        }

        private void UpdateStatusBar()
        {
            if (statusBarText == null)
            {
                return;
            }

            string toolLabel;
            ToolType activeTool = toolManager != null ? toolManager.ActiveTool : ToolType.Hands;
            switch (activeTool)
            {
                case ToolType.VoltageDetector:
                    toolLabel = "[2] Voltage Detector";
                    break;
                case ToolType.ThermalCamera:
                    toolLabel = "[4] Thermal IR";
                    break;
                case ToolType.PhasorProbe:
                    toolLabel = "[5] Phasor Probe";
                    break;
                case ToolType.Hands:
                default:
                    toolLabel = "[1] Hands";
                    break;
            }

            string xrayLabel = toolManager != null && toolManager.IsXRayEnabled ? "ON" : "OFF";
            string interlockLabel = substationController != null && substationController.Engine.InterlocksEnabled
                ? "ON"
                : "OFF (BYPASSED)";

            statusBarText.text =
                $"SE-Lab 69/13.8 kV   |   Tool: {toolLabel}   |   X-Ray [X]: {xrayLabel}   |   Interlocks: {interlockLabel}\n" +
                "Keys: [1] Hands  [2] Hot Stick  [Tab/3] SLD  [4] Thermal IR  [5] Phasor  [F1] Labs  [L] LOTO  [M] Loc/Rem  [I] Info  [T] Drone  [Q] Ask Drone";
        }

        private void UpdateWarningBadge()
        {
            if (warningBadgeContainer == null || substationController == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;
            System.Collections.Generic.List<string> alarms = new System.Collections.Generic.List<string>();

            if (!engine.IsDcControlPowerAvailable)
            {
                alarms.Add("125 V DC LOST — BREAKER COILS DEAD");
            }

            foreach (TransformerDevice xfmr in engine.Transformers.Values)
            {
                if (xfmr.IsOverloaded)
                {
                    alarms.Add($"{xfmr.Id} OVERLOAD ({xfmr.LoadingPercent:F0}%)");
                }
                else if (xfmr.IsThermalWarning)
                {
                    alarms.Add($"{xfmr.Id} HOT-SPOT {xfmr.HotSpotTemperatureC:F0}°C");
                }
            }

            bool hasAlarms = alarms.Count > 0;
            warningBadgeContainer.SetActive(hasAlarms);

            if (hasAlarms)
            {
                if (warningBadgeBackground != null)
                {
                    warningBadgeBackground.color = new Color(0.82f, 0.12f, 0.10f, 0.95f);
                }

                if (warningBadgeText != null)
                {
                    warningBadgeText.text = "ALARM: " + string.Join("   |   ", alarms);
                }
            }
        }
    }
}
