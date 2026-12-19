using SELab.Player;
using SELab.Sim;
using SELab.World;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Automatically opens on OnFaultTriggered to present the fault telemetry and EE post-mortem.
    /// </summary>
    public sealed class FaultReportModal : MonoBehaviour
    {
        [SerializeField] private SubstationController substationController;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ToolManager toolManager;

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private Text summaryText;
        [SerializeField] private Text detailsText;
        [SerializeField] private Text postMortemText;
        [SerializeField] private Button resetStationButton;
        [SerializeField] private Button dismissButton;

        private bool _isOpen;
        private FaultEvent _currentFault;

        public bool IsOpen => _isOpen;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (firstPersonController == null)
            {
                firstPersonController = FindFirstObjectByType<FirstPersonController>();
            }

            if (focusCameraController == null)
            {
                focusCameraController = FindFirstObjectByType<FocusCameraController>();
            }

            if (playerInteractor == null)
            {
                playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            }

            if (toolManager == null)
            {
                toolManager = FindFirstObjectByType<ToolManager>();
            }
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnFaultTriggered += Open;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            if (substationController != null)
            {
                substationController.OnFaultTriggered -= Open;
            }
        }

        private void Start()
        {
            if (resetStationButton != null)
            {
                resetStationButton.onClick.RemoveAllListeners();
                resetStationButton.onClick.AddListener(HandleResetStationClicked);
            }

            if (dismissButton != null)
            {
                dismissButton.onClick.RemoveAllListeners();
                dismissButton.onClick.AddListener(Close);
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Configure(
            SubstationController controller,
            FirstPersonController fpsController,
            FocusCameraController focusController,
            PlayerInteractor interactor,
            ToolManager tools,
            GameObject root,
            Text header,
            Text summary,
            Text details,
            Text postMortem,
            Button resetBtn,
            Button dismissBtn)
        {
            substationController = controller;
            firstPersonController = fpsController;
            focusCameraController = focusController;
            playerInteractor = interactor;
            toolManager = tools;
            modalRoot = root;
            headerText = header;
            summaryText = summary;
            detailsText = details;
            postMortemText = postMortem;
            resetStationButton = resetBtn;
            dismissButton = dismissBtn;
        }

        public void Open(FaultEvent fault)
        {
            if (fault == null)
            {
                return;
            }

            _currentFault = fault;
            RenderFault(fault);

            _isOpen = true;
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }

            firstPersonController?.SetMovementEnabled(false);
            if (playerInteractor != null)
            {
                playerInteractor.InteractionEnabled = false;
            }

            if (toolManager != null)
            {
                toolManager.InputEnabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            if (_isOpen && _currentFault != null)
            {
                RenderFault(_currentFault);
            }
        }

        private void RenderFault(FaultEvent fault)
        {
            if (headerText != null)
            {
                headerText.text = LocalizationManager.Format("modal.fr.title", fault.FaultType);
            }

            if (summaryText != null)
            {
                summaryText.text = fault.Summary;
            }

            if (detailsText != null)
            {
                string tripped = fault.TrippedBreakerIds != null && fault.TrippedBreakerIds.Count > 0
                    ? string.Join(", ", fault.TrippedBreakerIds)
                    : LocalizationManager.Get("modal.fr.none");

                detailsText.text = LocalizationManager.Format("modal.fr.details",
                    fault.TriggeringDeviceId, fault.AttemptedState, fault.FaultLocationNodeId, fault.FaultCurrentKa.ToString("F3"), tripped);
            }

            if (postMortemText != null)
            {
                postMortemText.text = LocalizationManager.Format("modal.fr.postmortem", fault.EngineeringPostMortem);
            }
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            LastClosedFrame = Time.frameCount;
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }

            if (playerInteractor != null)
            {
                playerInteractor.InteractionEnabled = true;
            }

            if (toolManager != null)
            {
                toolManager.InputEnabled = true;
            }

            bool stayUnlocked = focusCameraController != null && focusCameraController.IsFocused;
            if (!stayUnlocked)
            {
                firstPersonController?.SetMovementEnabled(true);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleResetStationClicked()
        {
            substationController?.ResetStation();
            Close();
        }
    }
}
