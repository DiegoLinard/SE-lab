using SELab.Player;
using SELab.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Modal displaying equipment nameplate specifications and engineering notes on [I].
    /// </summary>
    public sealed class NameplateModal : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private ToolManager toolManager;

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text specsText;
        [SerializeField] private Text noteText;
        [SerializeField] private Button closeButton;

        private InputAction _closeAction;
        private bool _isOpen;
        private int _openedFrame = -1;
        private EquipmentNameplate _currentNameplate;

        public bool IsOpen => _isOpen;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (playerInteractor == null)
            {
                playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            }

            if (firstPersonController == null)
            {
                firstPersonController = FindFirstObjectByType<FirstPersonController>();
            }

            if (focusCameraController == null)
            {
                focusCameraController = FindFirstObjectByType<FocusCameraController>();
            }

            if (toolManager == null)
            {
                toolManager = FindFirstObjectByType<ToolManager>();
            }

            _closeAction = new InputAction("CloseNameplateModal", InputActionType.Button);
            _closeAction.AddBinding("<Keyboard>/i");
            _closeAction.AddBinding("<Keyboard>/escape");
            _closeAction.performed += OnCloseKeyPerformed;
        }

        private void OnEnable()
        {
            _closeAction?.Enable();
            if (playerInteractor != null)
            {
                playerInteractor.OnInspectNameplate += Open;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            _closeAction?.Disable();
            if (playerInteractor != null)
            {
                playerInteractor.OnInspectNameplate -= Open;
            }
        }

        private void OnDestroy()
        {
            if (_closeAction != null)
            {
                _closeAction.performed -= OnCloseKeyPerformed;
                _closeAction.Dispose();
            }
        }

        private void Start()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Configure(
            PlayerInteractor interactor,
            FirstPersonController fpsController,
            FocusCameraController focusController,
            ToolManager tools,
            GameObject root,
            Text title,
            Text specs,
            Text note,
            Button closeBtn)
        {
            playerInteractor = interactor;
            firstPersonController = fpsController;
            focusCameraController = focusController;
            toolManager = tools;
            modalRoot = root;
            titleText = title;
            specsText = specs;
            noteText = note;
            closeButton = closeBtn;
        }

        public void Open(EquipmentNameplate nameplate)
        {
            if (nameplate == null)
            {
                return;
            }

            _currentNameplate = nameplate;
            RenderNameplate(nameplate);

            _isOpen = true;
            _openedFrame = Time.frameCount;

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
            if (_isOpen && _currentNameplate != null)
            {
                RenderNameplate(_currentNameplate);
            }
        }

        private void RenderNameplate(EquipmentNameplate nameplate)
        {
            if (titleText != null)
            {
                titleText.text = LocalizationManager.Format("modal.np.title", nameplate.EquipmentId, nameplate.DisplayName);
            }

            if (specsText != null)
            {
                specsText.text = LocalizationManager.Format("modal.np.specs",
                    nameplate.AnsiCode, nameplate.RatedVoltage, nameplate.RatedPowerOrCurrent, nameplate.ImpedanceSpec);
            }

            if (noteText != null)
            {
                noteText.text = LocalizationManager.Format("modal.np.note", nameplate.EngineeringNote);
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

        private void OnCloseKeyPerformed(InputAction.CallbackContext context)
        {
            if (_isOpen && Time.frameCount > _openedFrame)
            {
                Close();
            }
        }
    }
}
