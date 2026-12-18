using UnityEngine;
using UnityEngine.InputSystem;

namespace SELab.Player
{
    /// <summary>
    /// CharacterController-based first-person movement and smooth mouse look using UnityEngine.InputSystem.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float lookSmoothing = 18f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;
        [SerializeField] private bool lockCursorOnStart = true;

        private CharacterController _characterController;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;

        private float _targetYaw;
        private float _targetPitch;
        private float _currentYaw;
        private float _currentPitch;
        private float _verticalVelocity;

        public Transform CameraPivot => cameraPivot;
        public bool IsMovementEnabled { get; private set; } = true;
        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set => mouseSensitivity = Mathf.Clamp(value, 0.04f, 0.50f);
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            if (cameraPivot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraPivot = childCam.transform;
                }
            }

            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            _lookAction = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            _lookAction.AddBinding("<Mouse>/delta");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Keyboard>/rightShift");
        }

        private void Start()
        {
            SyncLookAnglesFromTransform();

            if (lockCursorOnStart && IsMovementEnabled)
            {
                SetCursorLocked(true);
            }
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            _sprintAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            _sprintAction?.Disable();
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _lookAction?.Dispose();
            _sprintAction?.Dispose();
        }

        private void Update()
        {
            if (!IsMovementEnabled)
            {
                return;
            }

            UpdateLook();
            UpdateMovement();
        }

        public void Configure(Transform pivot)
        {
            cameraPivot = pivot;
            SyncLookAnglesFromTransform();
        }

        public void SetMovementEnabled(bool enabled)
        {
            if (IsMovementEnabled == enabled)
            {
                return;
            }

            IsMovementEnabled = enabled;

            if (enabled)
            {
                SyncLookAnglesFromTransform();
            }
            else
            {
                _verticalVelocity = 0f;
            }
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void UpdateLook()
        {
            if (Cursor.lockState == CursorLockMode.Locked && _lookAction != null)
            {
                Vector2 lookDelta = _lookAction.ReadValue<Vector2>();
                _targetYaw += lookDelta.x * mouseSensitivity;
                _targetPitch = Mathf.Clamp(_targetPitch - (lookDelta.y * mouseSensitivity), minPitch, maxPitch);
            }

            if (lookSmoothing > 0f)
            {
                float alpha = 1f - Mathf.Exp(-lookSmoothing * Time.deltaTime);
                _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, alpha);
                _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, alpha);
            }
            else
            {
                _currentYaw = _targetYaw;
                _currentPitch = _targetPitch;
            }

            transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);

            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_currentPitch, 0f, 0f);
            }
        }

        private void UpdateMovement()
        {
            Vector2 moveInput = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector3 moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            bool isSprinting = _sprintAction != null && _sprintAction.IsPressed();
            float speed = isSprinting ? sprintSpeed : walkSpeed;

            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = (moveDirection * speed) + (Vector3.up * _verticalVelocity);
            _characterController.Move(velocity * Time.deltaTime);
        }

        private void SyncLookAnglesFromTransform()
        {
            _targetYaw = transform.eulerAngles.y;
            _currentYaw = _targetYaw;

            if (cameraPivot != null)
            {
                float rawPitch = cameraPivot.localEulerAngles.x;
                if (rawPitch > 180f)
                {
                    rawPitch -= 360f;
                }

                _targetPitch = Mathf.Clamp(rawPitch, minPitch, maxPitch);
                _currentPitch = _targetPitch;
            }
        }
    }
}
