using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SELab.Player
{
    /// <summary>
    /// Smoothly tweens the Main Camera between the player's eye pivot and a target focus anchor
    /// (e.g., Control Panel or inspection close-up), managing cursor lock and movement state.
    /// </summary>
    public sealed class FocusCameraController : MonoBehaviour
    {
        private enum FocusState
        {
            Idle = 0,
            Focusing = 1,
            Focused = 2,
            Returning = 3
        }

        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform eyePivot;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private float transitionDuration = 0.45f;

        private InputAction _exitFocusAction;
        private FocusState _state = FocusState.Idle;
        private Transform _activeFocusAnchor;
        private Vector3 _startWorldPosition;
        private Quaternion _startWorldRotation;
        private float _tweenElapsed;

        public bool IsFocused { get; private set; }
        public bool IsTransitioning => _state == FocusState.Focusing || _state == FocusState.Returning;
        public Transform CurrentFocusAnchor => _activeFocusAnchor;
        public int LastExitedFrame { get; private set; } = -1;

        public event Action<bool> OnFocusModeChanged;

        private void Awake()
        {
            ResolveDependencies();

            _exitFocusAction = new InputAction("ExitFocusMode", InputActionType.Button);
            _exitFocusAction.AddBinding("<Keyboard>/escape");
            _exitFocusAction.AddBinding("<Mouse>/rightButton");
            _exitFocusAction.performed += OnExitFocusPerformed;
        }

        private void OnEnable()
        {
            _exitFocusAction?.Enable();
        }

        private void OnDisable()
        {
            _exitFocusAction?.Disable();
        }

        private void OnDestroy()
        {
            if (_exitFocusAction != null)
            {
                _exitFocusAction.performed -= OnExitFocusPerformed;
                _exitFocusAction.Dispose();
            }
        }

        private void LateUpdate()
        {
            if (_state == FocusState.Idle || targetCamera == null)
            {
                return;
            }

            if (_state == FocusState.Focusing)
            {
                if (_activeFocusAnchor == null)
                {
                    ExitFocusMode();
                    return;
                }

                float duration = Mathf.Max(0.01f, transitionDuration);
                _tweenElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_tweenElapsed / duration);
                float smooth = t * t * (3f - (2f * t));

                targetCamera.transform.SetPositionAndRotation(
                    Vector3.Lerp(_startWorldPosition, _activeFocusAnchor.position, smooth),
                    Quaternion.Slerp(_startWorldRotation, _activeFocusAnchor.rotation, smooth));

                if (t >= 1f)
                {
                    _state = FocusState.Focused;
                }
            }
            else if (_state == FocusState.Focused)
            {
                if (_activeFocusAnchor == null)
                {
                    ExitFocusMode();
                    return;
                }

                targetCamera.transform.SetPositionAndRotation(_activeFocusAnchor.position, _activeFocusAnchor.rotation);
            }
            else if (_state == FocusState.Returning)
            {
                if (eyePivot == null)
                {
                    CompleteReturn();
                    return;
                }

                float duration = Mathf.Max(0.01f, transitionDuration);
                _tweenElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_tweenElapsed / duration);
                float smooth = t * t * (3f - (2f * t));

                targetCamera.transform.SetPositionAndRotation(
                    Vector3.Lerp(_startWorldPosition, eyePivot.position, smooth),
                    Quaternion.Slerp(_startWorldRotation, eyePivot.rotation, smooth));

                if (t >= 1f)
                {
                    CompleteReturn();
                }
            }
        }

        public void Configure(Camera cameraRef, Transform pivot, FirstPersonController fpsController)
        {
            targetCamera = cameraRef;
            eyePivot = pivot;
            firstPersonController = fpsController;
        }

        public void EnterFocus(Transform focusAnchor)
        {
            EnterFocusMode(focusAnchor);
        }

        public void EnterFocusMode(Transform focusAnchor)
        {
            ResolveDependencies();

            if (focusAnchor == null || targetCamera == null)
            {
                return;
            }

            if (eyePivot == null)
            {
                eyePivot = targetCamera.transform.parent != null
                    ? targetCamera.transform.parent
                    : transform;
            }

            targetCamera.transform.SetParent(null, worldPositionStays: true);
            _startWorldPosition = targetCamera.transform.position;
            _startWorldRotation = targetCamera.transform.rotation;

            firstPersonController?.SetMovementEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _activeFocusAnchor = focusAnchor;
            _tweenElapsed = 0f;
            _state = FocusState.Focusing;

            if (!IsFocused)
            {
                IsFocused = true;
                OnFocusModeChanged?.Invoke(true);
            }
        }

        public void ExitFocusMode()
        {
            if (_state != FocusState.Focused && _state != FocusState.Focusing)
            {
                return;
            }

            if (targetCamera != null)
            {
                _startWorldPosition = targetCamera.transform.position;
                _startWorldRotation = targetCamera.transform.rotation;
            }

            _activeFocusAnchor = null;
            _tweenElapsed = 0f;
            _state = FocusState.Returning;
            LastExitedFrame = Time.frameCount;
        }

        private void CompleteReturn()
        {
            if (targetCamera != null && eyePivot != null)
            {
                targetCamera.transform.SetParent(eyePivot, worldPositionStays: false);
                targetCamera.transform.localPosition = Vector3.zero;
                targetCamera.transform.localRotation = Quaternion.identity;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            firstPersonController?.SetMovementEnabled(true);

            _state = FocusState.Idle;

            if (IsFocused)
            {
                IsFocused = false;
                OnFocusModeChanged?.Invoke(false);
            }
        }

        private void OnExitFocusPerformed(InputAction.CallbackContext context)
        {
            if (_state == FocusState.Focused || _state == FocusState.Focusing)
            {
                ExitFocusMode();
            }
        }

        private void ResolveDependencies()
        {
            if (firstPersonController == null)
            {
                firstPersonController = GetComponent<FirstPersonController>();
            }

            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }

            if (eyePivot == null)
            {
                if (firstPersonController != null && firstPersonController.CameraPivot != null)
                {
                    eyePivot = firstPersonController.CameraPivot;
                }
                else if (targetCamera != null && targetCamera.transform.parent != null)
                {
                    eyePivot = targetCamera.transform.parent;
                }
            }
        }
    }
}
