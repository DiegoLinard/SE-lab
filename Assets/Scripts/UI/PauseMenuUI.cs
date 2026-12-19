using SELab.Player;
using SELab.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// In-game Pause &amp; Settings Menu toggled by [Esc] only when no Focus Mode
    /// or blocking modal (SLD, Nameplate, Lab Selector, Fault Report) is active.
    /// </summary>
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private SubstationController substationController;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private TabletSldUI tabletSld;
        [SerializeField] private NameplateModal nameplateModal;
        [SerializeField] private LabScenarioHUD labScenarioHud;
        [SerializeField] private FaultReportModal faultReportModal;
        [SerializeField] private GuideDroneVoicePlayer droneVoicePlayer;

        [Header("UI Elements")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Slider droneVoiceSlider;
        [SerializeField] private Text droneVoiceValueText;
        [SerializeField] private Button languageButton;
        [SerializeField] private Text languageButtonText;
        [SerializeField] private Button resetStationButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button quitButton;

        private InputAction _escapeAction;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (firstPersonController == null) firstPersonController = FindFirstObjectByType<FirstPersonController>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
            if (tabletSld == null) tabletSld = FindFirstObjectByType<TabletSldUI>();
            if (nameplateModal == null) nameplateModal = FindFirstObjectByType<NameplateModal>();
            if (labScenarioHud == null) labScenarioHud = FindFirstObjectByType<LabScenarioHUD>();
            if (faultReportModal == null) faultReportModal = FindFirstObjectByType<FaultReportModal>();
            if (droneVoicePlayer == null) droneVoicePlayer = FindFirstObjectByType<GuideDroneVoicePlayer>();

            _escapeAction = new InputAction("PauseEscape", InputActionType.Button);
            _escapeAction.AddBinding("<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _escapeAction?.Enable();
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            _escapeAction?.Disable();
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            _escapeAction?.Dispose();
        }

        private void Start()
        {
            float savedSens = SessionLaunchConfig.MouseSensitivity;
            float savedVol = SessionLaunchConfig.MasterVolume;
            float savedVoice = SessionLaunchConfig.DroneVoiceVolume;
            SessionLaunchConfig.ApplyAudioSettings();

            if (firstPersonController != null)
            {
                firstPersonController.MouseSensitivity = savedSens;
            }

            if (droneVoicePlayer != null)
            {
                droneVoicePlayer.SetVolume(savedVoice);
            }

            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.04f;
                sensitivitySlider.maxValue = 0.50f;
                sensitivitySlider.SetValueWithoutNotify(savedSens);
                sensitivitySlider.onValueChanged.RemoveAllListeners();
                sensitivitySlider.onValueChanged.AddListener(HandleSensitivityChanged);
            }
            UpdateSensitivityLabel(savedSens);

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0.0f;
                volumeSlider.maxValue = 1.0f;
                volumeSlider.SetValueWithoutNotify(savedVol);
                volumeSlider.onValueChanged.RemoveAllListeners();
                volumeSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }
            UpdateVolumeLabel(savedVol);

            if (droneVoiceSlider != null)
            {
                droneVoiceSlider.minValue = 0.0f;
                droneVoiceSlider.maxValue = 1.0f;
                droneVoiceSlider.SetValueWithoutNotify(savedVoice);
                droneVoiceSlider.onValueChanged.RemoveAllListeners();
                droneVoiceSlider.onValueChanged.AddListener(HandleDroneVoiceChanged);
            }
            UpdateDroneVoiceLabel(savedVoice);

            WireButton(resumeButton, Close);
            WireButton(languageButton, LocalizationManager.ToggleLanguage);
            WireButton(resetStationButton, HandleResetStationClicked);
            WireButton(mainMenuButton, HandleMainMenuClicked);
            WireButton(quitButton, HandleQuitClicked);
            UpdateLanguageButtonLabel();

            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (_escapeAction == null || !_escapeAction.WasPressedThisFrame())
            {
                return;
            }

            if (_isOpen)
            {
                Close();
                return;
            }

            if (faultReportModal != null && faultReportModal.IsOpen)
            {
                faultReportModal.Close();
                return;
            }

            if (IsAnyOverlayActiveOrJustClosed())
            {
                return;
            }

            Open();
        }

        public void Configure(
            SubstationController controller,
            FirstPersonController fps,
            FocusCameraController focusCam,
            PlayerInteractor interactor,
            ToolManager tools,
            TabletSldUI sld,
            NameplateModal nameplate,
            LabScenarioHUD labHud,
            FaultReportModal faultModal,
            GameObject root,
            Button resumeBtn,
            Slider sensSlider,
            Text sensTxt,
            Slider volSlider,
            Text volTxt,
            Button resetBtn,
            Button menuBtn,
            Button quitBtn,
            GuideDroneVoicePlayer voicePlayer = null,
            Slider voiceSlider = null,
            Text voiceTxt = null,
            Button langBtn = null,
            Text langTxt = null)
        {
            substationController = controller;
            firstPersonController = fps;
            focusCameraController = focusCam;
            playerInteractor = interactor;
            toolManager = tools;
            tabletSld = sld;
            nameplateModal = nameplate;
            labScenarioHud = labHud;
            faultReportModal = faultModal;
            menuRoot = root;
            resumeButton = resumeBtn;
            sensitivitySlider = sensSlider;
            sensitivityValueText = sensTxt;
            volumeSlider = volSlider;
            volumeValueText = volTxt;
            resetStationButton = resetBtn;
            mainMenuButton = menuBtn;
            quitButton = quitBtn;
            droneVoicePlayer = voicePlayer;
            droneVoiceSlider = voiceSlider;
            droneVoiceValueText = voiceTxt;
            languageButton = langBtn;
            languageButtonText = langTxt;
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            UpdateLanguageButtonLabel();
        }

        private void UpdateLanguageButtonLabel()
        {
            if (languageButtonText != null)
            {
                languageButtonText.text = LocalizationManager.GetLanguageButtonLabel();
            }
        }

        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            if (menuRoot != null)
            {
                menuRoot.SetActive(true);
            }

            firstPersonController?.SetMovementEnabled(false);
            if (playerInteractor != null) playerInteractor.InteractionEnabled = false;
            if (toolManager != null) toolManager.InputEnabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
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

        private bool IsAnyOverlayActiveOrJustClosed()
        {
            int frame = Time.frameCount;

            if (focusCameraController != null &&
                (focusCameraController.IsFocused || focusCameraController.IsTransitioning || focusCameraController.LastExitedFrame == frame))
            {
                return true;
            }

            if (tabletSld != null && (tabletSld.IsOpen || tabletSld.LastClosedFrame == frame))
            {
                return true;
            }

            if (nameplateModal != null && (nameplateModal.IsOpen || nameplateModal.LastClosedFrame == frame))
            {
                return true;
            }

            if (labScenarioHud != null && (labScenarioHud.IsSelectorOpen || labScenarioHud.LastClosedFrame == frame))
            {
                return true;
            }

            if (faultReportModal != null && (faultReportModal.IsOpen || faultReportModal.LastClosedFrame == frame))
            {
                return true;
            }

            return false;
        }

        private void HandleSensitivityChanged(float value)
        {
            SessionLaunchConfig.MouseSensitivity = value;
            if (firstPersonController != null)
            {
                firstPersonController.MouseSensitivity = value;
            }
            UpdateSensitivityLabel(value);
        }

        private void HandleVolumeChanged(float value)
        {
            SessionLaunchConfig.MasterVolume = value;
            UpdateVolumeLabel(value);
        }

        private void HandleDroneVoiceChanged(float value)
        {
            SessionLaunchConfig.DroneVoiceVolume = value;
            if (droneVoicePlayer != null)
            {
                droneVoicePlayer.SetVolume(value);
            }
            UpdateDroneVoiceLabel(value);
        }

        private void UpdateSensitivityLabel(float value)
        {
            if (sensitivityValueText != null)
            {
                sensitivityValueText.text = $"{value:F2}";
            }
        }

        private void UpdateVolumeLabel(float value)
        {
            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
            }
        }

        private void UpdateDroneVoiceLabel(float value)
        {
            if (droneVoiceValueText != null)
            {
                droneVoiceValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
            }
        }

        private void HandleResetStationClicked()
        {
            substationController?.ResetStation();
            Close();
        }

        private void HandleMainMenuClicked()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SessionLaunchConfig.MainMenuSceneName);
        }

        private void HandleQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void WireButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null)
            {
                return;
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
    }
}
