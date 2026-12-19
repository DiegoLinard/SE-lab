using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Front-end Main Menu controller for SE-Lab 69/13.8 kV.
    /// Launches Substation_Slice2 in Sandbox, GuidedTour, or Lab 1-4 via SessionLaunchConfig.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainButtonsRoot;
        [SerializeField] private GameObject labsSubPanel;
        [SerializeField] private GameObject controlsModal;

        [Header("Main Buttons")]
        [SerializeField] private Button btnGuidedTour;
        [SerializeField] private Button btnLabsMenu;
        [SerializeField] private Button btnSandbox;
        [SerializeField] private Button btnControls;
        [SerializeField] private Button btnLanguage;
        [SerializeField] private Text btnLanguageText;
        [SerializeField] private Button btnQuit;

        [Header("Labs Sub-Panel")]
        [SerializeField] private Button btnLab1;
        [SerializeField] private Button btnLab2;
        [SerializeField] private Button btnLab3;
        [SerializeField] private Button btnLab4;
        [SerializeField] private Button btnLabsBack;

        [Header("Controls Modal")]
        [SerializeField] private Button btnControlsClose;

        [Header("Backdrop Camera")]
        [SerializeField] private Transform backgroundCameraTransform;

        private InputAction _escapeAction;
        private Vector3 _camBasePos;
        private Quaternion _camBaseRot;

        private void Awake()
        {
            _escapeAction = new InputAction("MainMenuEscape", InputActionType.Button);
            _escapeAction.AddBinding("<Keyboard>/escape");
            _escapeAction.performed += OnEscapePerformed;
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
            if (_escapeAction != null)
            {
                _escapeAction.performed -= OnEscapePerformed;
                _escapeAction.Dispose();
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            SessionLaunchConfig.ApplyAudioSettings();

            if (backgroundCameraTransform != null)
            {
                _camBasePos = backgroundCameraTransform.position;
                _camBaseRot = backgroundCameraTransform.rotation;
            }

            ShowMainPanel();

            WireButton(btnGuidedTour, () => LaunchSubstation(SessionEntryMode.GuidedTour));
            WireButton(btnSandbox, () => LaunchSubstation(SessionEntryMode.Sandbox));
            WireButton(btnLabsMenu, ShowLabsSubPanel);
            WireButton(btnControls, ShowControlsModal);
            WireButton(btnLanguage, LocalizationManager.ToggleLanguage);
            WireButton(btnQuit, QuitApplication);
            UpdateLanguageButtonLabel();

            WireButton(btnLab1, () => LaunchSubstation(SessionEntryMode.Lab1));
            WireButton(btnLab2, () => LaunchSubstation(SessionEntryMode.Lab2));
            WireButton(btnLab3, () => LaunchSubstation(SessionEntryMode.Lab3));
            WireButton(btnLab4, () => LaunchSubstation(SessionEntryMode.Lab4));
            WireButton(btnLabsBack, ShowMainPanel);
            WireButton(btnControlsClose, ShowMainPanel);
        }

        private void Update()
        {
            if (backgroundCameraTransform == null)
            {
                return;
            }

            float sway = Mathf.Sin(Time.time * 0.25f);
            backgroundCameraTransform.position = _camBasePos + new Vector3(sway * 0.75f, Mathf.Cos(Time.time * 0.18f) * 0.18f, 0f);
            backgroundCameraTransform.rotation = _camBaseRot * Quaternion.Euler(0f, sway * 1.8f, 0f);
        }

        public void Configure(
            GameObject mainRoot,
            GameObject labsPanel,
            GameObject controlsRoot,
            Button guidedTourBtn,
            Button labsMenuBtn,
            Button sandboxBtn,
            Button controlsBtn,
            Button quitBtn,
            Button lab1Btn,
            Button lab2Btn,
            Button lab3Btn,
            Button lab4Btn,
            Button labsBackBtn,
            Button controlsCloseBtn,
            Transform camTransform,
            Button languageBtn = null,
            Text languageBtnText = null)
        {
            mainButtonsRoot = mainRoot;
            labsSubPanel = labsPanel;
            controlsModal = controlsRoot;
            btnGuidedTour = guidedTourBtn;
            btnLabsMenu = labsMenuBtn;
            btnSandbox = sandboxBtn;
            btnControls = controlsBtn;
            btnLanguage = languageBtn;
            btnLanguageText = languageBtnText;
            btnQuit = quitBtn;
            btnLab1 = lab1Btn;
            btnLab2 = lab2Btn;
            btnLab3 = lab3Btn;
            btnLab4 = lab4Btn;
            btnLabsBack = labsBackBtn;
            btnControlsClose = controlsCloseBtn;
            backgroundCameraTransform = camTransform;
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            UpdateLanguageButtonLabel();
        }

        private void UpdateLanguageButtonLabel()
        {
            if (btnLanguageText != null)
            {
                btnLanguageText.text = LocalizationManager.GetLanguageButtonLabel();
            }
        }

        private void OnEscapePerformed(InputAction.CallbackContext ctx)
        {
            if ((labsSubPanel != null && labsSubPanel.activeSelf) ||
                (controlsModal != null && controlsModal.activeSelf))
            {
                ShowMainPanel();
            }
        }

        private void ShowMainPanel()
        {
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(true);
            if (labsSubPanel != null) labsSubPanel.SetActive(false);
            if (controlsModal != null) controlsModal.SetActive(false);
        }

        private void ShowLabsSubPanel()
        {
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (labsSubPanel != null) labsSubPanel.SetActive(true);
            if (controlsModal != null) controlsModal.SetActive(false);
        }

        private void ShowControlsModal()
        {
            if (mainButtonsRoot != null) mainButtonsRoot.SetActive(false);
            if (labsSubPanel != null) labsSubPanel.SetActive(false);
            if (controlsModal != null) controlsModal.SetActive(true);
        }

        private static void LaunchSubstation(SessionEntryMode mode)
        {
            SessionLaunchConfig.SetPendingLaunch(mode);
            SceneManager.LoadScene(SessionLaunchConfig.SubstationSceneName);
        }

        private static void QuitApplication()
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
