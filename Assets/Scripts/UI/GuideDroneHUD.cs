using SELab.Player;
using SELab.World;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Compact, non-blocking bottom-center dialogue card for the interactive Guide Drone.
    /// Shifts left automatically when the right-hand Phasor Probe panel is active.
    /// </summary>
    public sealed class GuideDroneHUD : MonoBehaviour
    {
        private static readonly Vector2 DefaultAnchorMin = new Vector2(0.23f, 0.125f);
        private static readonly Vector2 DefaultAnchorMax = new Vector2(0.77f, 0.270f);
        private static readonly Vector2 PhasorAnchorMin = new Vector2(0.14f, 0.125f);
        private static readonly Vector2 PhasorAnchorMax = new Vector2(0.655f, 0.270f);

        [SerializeField] private GuideDroneController droneController;
        [SerializeField] private ToolManager toolManager;

        [Header("Dialogue Card Elements")]
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private Image accentBarImage;
        [SerializeField] private Text modeBadgeText;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text footerText;

        private void Awake()
        {
            if (droneController == null) droneController = FindFirstObjectByType<GuideDroneController>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
        }

        private void OnEnable()
        {
            if (droneController != null)
            {
                droneController.OnDialogueUpdated += HandleDialogueUpdated;
            }

            if (toolManager != null)
            {
                toolManager.OnToolChanged += HandleToolChanged;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            if (droneController != null)
            {
                droneController.OnDialogueUpdated -= HandleDialogueUpdated;
            }

            if (toolManager != null)
            {
                toolManager.OnToolChanged -= HandleToolChanged;
            }
        }

        private void Start()
        {
            RefreshFooter();

            ApplyToolLayout(toolManager != null ? toolManager.ActiveTool : ToolType.Hands);

            if (cardRoot != null)
            {
                cardRoot.SetActive(droneController != null && droneController.State != GuideDroneState.Dismissed);
            }
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            RefreshFooter();
        }

        private void RefreshFooter()
        {
            if (footerText != null)
            {
                footerText.text = LocalizationManager.Get("drone.footer");
            }
        }

        public void Configure(
            GuideDroneController controller,
            ToolManager tools,
            GameObject root,
            RectTransform rect,
            Image accentBar,
            Text modeBadge,
            Text title,
            Text body,
            Text footer)
        {
            droneController = controller;
            toolManager = tools;
            cardRoot = root;
            cardRect = rect;
            accentBarImage = accentBar;
            modeBadgeText = modeBadge;
            titleText = title;
            bodyText = body;
            footerText = footer;
        }

        private void HandleDialogueUpdated(string modeBadge, string title, string body, Color accentColor, bool isVisible)
        {
            if (cardRoot != null)
            {
                cardRoot.SetActive(isVisible);
            }

            if (!isVisible)
            {
                return;
            }

            if (accentBarImage != null)
            {
                accentBarImage.color = accentColor;
            }

            if (modeBadgeText != null)
            {
                modeBadgeText.text = modeBadge ?? string.Empty;
                modeBadgeText.color = accentColor;
            }

            if (titleText != null)
            {
                titleText.text = title ?? string.Empty;
            }

            if (bodyText != null)
            {
                bodyText.text = body ?? string.Empty;
            }
        }

        private void HandleToolChanged(ToolType activeTool)
        {
            ApplyToolLayout(activeTool);
        }

        private void ApplyToolLayout(ToolType activeTool)
        {
            if (cardRect == null)
            {
                return;
            }

            bool isPhasor = activeTool == ToolType.PhasorProbe;
            cardRect.anchorMin = isPhasor ? PhasorAnchorMin : DefaultAnchorMin;
            cardRect.anchorMax = isPhasor ? PhasorAnchorMax : DefaultAnchorMax;
        }
    }
}
