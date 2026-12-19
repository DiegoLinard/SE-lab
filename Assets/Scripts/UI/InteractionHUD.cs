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

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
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

        private void HandleLanguageChanged(AppLanguage language)
        {
            UpdateStatusBar();
            UpdateWarningBadge();
            if (focusCameraController != null && focusCameraController.IsFocused)
            {
                SetPromptVisible(LocalizationManager.Get("hud.focus_prompt"));
            }
        }

        private void HandlePromptChanged(string prompt)
        {
            if (focusCameraController != null && focusCameraController.IsFocused)
            {
                SetPromptVisible(LocalizationManager.Get("hud.focus_prompt"));
                return;
            }

            SetPromptVisible(prompt);
        }

        private void HandleFocusModeChanged(bool isFocused)
        {
            UpdateCrosshairVisibility();

            if (isFocused)
            {
                SetPromptVisible(LocalizationManager.Get("hud.focus_prompt"));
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
            ShowToast(LocalizationManager.Get(enabled ? "hud.toast.xray_on" : "hud.toast.xray_off"), ToastInfoColor);
        }

        private void HandleInterlocksChanged(bool enabled)
        {
            UpdateStatusBar();
            ShowToast(
                LocalizationManager.Get(enabled ? "hud.toast.interlocks_on" : "hud.toast.interlocks_off"),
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
            ShowToast(LocalizationManager.Get("hud.toast.reset"), ToastInfoColor);
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            if (result != null)
            {
                ShowToast(LocalizationManager.TranslateInterlockReason(result.Reason, result.DeviceId), ToastBlockedColor);
            }
        }

        private void HandleVoltageTested(string nodeId, EnergizationState state)
        {
            string msg;
            Color color;

            switch (state)
            {
                case EnergizationState.Energized69kV:
                    msg = LocalizationManager.Format("hud.toast.vdet_69", nodeId);
                    color = ToastLiveColor;
                    break;
                case EnergizationState.Energized13kV:
                    msg = LocalizationManager.Format("hud.toast.vdet_13", nodeId);
                    color = ToastLiveColor;
                    break;
                case EnergizationState.Grounded:
                    msg = LocalizationManager.Format("hud.toast.vdet_gnd", nodeId);
                    color = ToastSafeColor;
                    break;
                case EnergizationState.DeEnergized:
                default:
                    msg = LocalizationManager.Format("hud.toast.vdet_dead", nodeId);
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
                    toolLabel = LocalizationManager.Get("hud.tool.hotstick");
                    break;
                case ToolType.ThermalCamera:
                    toolLabel = LocalizationManager.Get("hud.tool.thermal");
                    break;
                case ToolType.PhasorProbe:
                    toolLabel = LocalizationManager.Get("hud.tool.phasor");
                    break;
                case ToolType.Hands:
                default:
                    toolLabel = LocalizationManager.Get("hud.tool.hands");
                    break;
            }

            string xrayLabel = LocalizationManager.Get(toolManager != null && toolManager.IsXRayEnabled ? "hud.on" : "hud.off");
            string interlockLabel = LocalizationManager.Get(
                substationController != null && substationController.Engine.InterlocksEnabled
                    ? "hud.on"
                    : "hud.off_bypassed");

            statusBarText.text = LocalizationManager.Format("hud.statusbar", toolLabel, xrayLabel, interlockLabel);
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
                alarms.Add(LocalizationManager.Get("hud.alarm.dc_lost"));
            }

            foreach (TransformerDevice xfmr in engine.Transformers.Values)
            {
                if (xfmr.IsOverloaded)
                {
                    alarms.Add(LocalizationManager.Format("hud.alarm.overload", xfmr.Id, xfmr.LoadingPercent.ToString("F0")));
                }
                else if (xfmr.IsThermalWarning)
                {
                    alarms.Add(LocalizationManager.Format("hud.alarm.hotspot", xfmr.Id, xfmr.HotSpotTemperatureC.ToString("F0")));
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
                    warningBadgeText.text = LocalizationManager.Format("hud.alarm.prefix", string.Join("   |   ", alarms));
                }
            }
        }
    }
}
