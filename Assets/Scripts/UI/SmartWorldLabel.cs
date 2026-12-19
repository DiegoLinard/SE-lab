using SELab.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Lightweight horizontal Y-axis billboard for equipment world-space labels.
    /// Fades out between 14m and 16m from the player camera and supports global toggle via [H]
    /// ([L] is reserved for LOTO padlock toggling).
    /// </summary>
    public sealed class SmartWorldLabel : MonoBehaviour
    {
        [SerializeField] private float visibleDistance = 14f;
        [SerializeField] private float hiddenDistance = 16f;
        [SerializeField] private float rotateSpeed = 10f;
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text labelText;
        [SerializeField] private string localizationKey;
        [SerializeField] private string fallbackText;

        private static bool s_labelsVisible = true;
        private static InputAction s_toggleAction;
        private static int s_activeInstanceCount;
        private static bool s_loggedHotkey;
        private static ToolManager s_cachedToolManager;

        public void Configure(Canvas canvas, CanvasGroup group, Text text = null, string locKey = null, string fallback = null)
        {
            targetCanvas = canvas;
            canvasGroup = group;
            labelText = text;
            localizationKey = locKey;
            fallbackText = fallback ?? (text != null ? text.text : string.Empty);
            RefreshLocalizedText();
        }

        private void Awake()
        {
            if (targetCanvas == null)
            {
                targetCanvas = GetComponent<Canvas>();
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (labelText == null)
            {
                labelText = GetComponentInChildren<Text>(true);
            }
        }

        private void Start()
        {
            RefreshLocalizedText();
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            RefreshLocalizedText();
        }

        private void RefreshLocalizedText()
        {
            if (labelText != null && !string.IsNullOrEmpty(localizationKey))
            {
                labelText.text = LocalizationManager.Get(localizationKey, fallbackText);
            }
        }

        private void OnEnable()
        {
            if (s_activeInstanceCount == 0)
            {
                s_toggleAction = new InputAction("ToggleWorldLabels", InputActionType.Button);
                s_toggleAction.AddBinding("<Keyboard>/h");
                s_toggleAction.performed += OnTogglePerformed;
                s_toggleAction.Enable();

                if (!s_loggedHotkey)
                {
                    s_loggedHotkey = true;
                    Debug.Log("[SE-Lab] World labels toggle hotkey: [H] (L is reserved for LOTO).");
                }
            }

            s_activeInstanceCount++;
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            s_activeInstanceCount = Mathf.Max(0, s_activeInstanceCount - 1);
            if (s_activeInstanceCount == 0 && s_toggleAction != null)
            {
                s_toggleAction.performed -= OnTogglePerformed;
                s_toggleAction.Disable();
                s_toggleAction.Dispose();
                s_toggleAction = null;
                s_cachedToolManager = null;
            }
        }

        private void LateUpdate()
        {
            if (targetCanvas == null || canvasGroup == null)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            if (!s_labelsVisible)
            {
                canvasGroup.alpha = 0f;
                if (targetCanvas.enabled)
                {
                    targetCanvas.enabled = false;
                }
                return;
            }

            Vector3 camPos = cam.transform.position;
            float dist = Vector3.Distance(camPos, transform.position);

            if (dist >= hiddenDistance)
            {
                canvasGroup.alpha = 0f;
                if (targetCanvas.enabled)
                {
                    targetCanvas.enabled = false;
                }
                return;
            }

            if (!targetCanvas.enabled)
            {
                targetCanvas.enabled = true;
            }

            if (dist <= visibleDistance)
            {
                canvasGroup.alpha = 1f;
            }
            else
            {
                float span = Mathf.Max(0.01f, hiddenDistance - visibleDistance);
                canvasGroup.alpha = Mathf.Clamp01(1f - ((dist - visibleDistance) / span));
            }

            // WorldSpace uGUI Canvas front face points along local -Z, so LookRotation along (label - cam) keeps text unmirrored.
            Vector3 toLabel = transform.position - camPos;
            toLabel.y = 0f;
            if (toLabel.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toLabel.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotateSpeed);
            }
        }

        private static void OnTogglePerformed(InputAction.CallbackContext ctx)
        {
            if (s_cachedToolManager == null)
            {
                s_cachedToolManager = FindFirstObjectByType<ToolManager>();
            }

            if (s_cachedToolManager != null && !s_cachedToolManager.InputEnabled)
            {
                return;
            }

            s_labelsVisible = !s_labelsVisible;
            Debug.Log($"[SE-Lab] World Labels: {(s_labelsVisible ? "ON" : "OFF")} [H]");
        }
    }
}
