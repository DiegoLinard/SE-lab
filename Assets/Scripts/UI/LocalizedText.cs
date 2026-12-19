using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Attaches to any static uGUI Text component to keep it live-localized across en-US and pt-BR.
    /// </summary>
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private Text targetText;
        [SerializeField] private string localizationKey;
        [SerializeField] private string fallbackText;

        public void Configure(Text text, string key, string fallback = null)
        {
            targetText = text;
            localizationKey = key;
            fallbackText = fallback ?? (text != null ? text.text : string.Empty);
            Refresh();
        }

        private void Awake()
        {
            if (targetText == null)
            {
                targetText = GetComponent<Text>();
            }
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void Start()
        {
            Refresh();
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            Refresh();
        }

        public void Refresh()
        {
            if (targetText == null || string.IsNullOrEmpty(localizationKey))
            {
                return;
            }

            targetText.text = LocalizationManager.Get(localizationKey, fallbackText);
        }
    }
}
