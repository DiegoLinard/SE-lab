using System;
using System.Collections.Generic;
using SELab.Sim;
using SELab.Sim.Labs;
using UnityEngine;

namespace SELab.UI
{
    /// <summary>
    /// Static bilingual localization manager (en-US and pt-BR) backed by UTF-8 JSON tables
    /// in Assets/Resources/Localization/ using Unity's built-in JsonUtility (zero external deps).
    /// </summary>
    public static class LocalizationManager
    {
        private const string LanguagePrefsKey = "SELab_Language";
        private const string EnResourcePath = "Localization/en";
        private const string PtBrResourcePath = "Localization/pt-br";

        [Serializable]
        private sealed class LocalizationEntry
        {
            public string key;
            public string value;
        }

        [Serializable]
        private sealed class LocalizationTable
        {
            public LocalizationEntry[] entries;
        }

        private static bool _initialized;
        private static AppLanguage _currentLanguage = AppLanguage.EnUS;
        private static Dictionary<string, string> _enTable = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Dictionary<string, string> _ptBrTable = new Dictionary<string, string>(StringComparer.Ordinal);

        public static event Action<AppLanguage> OnLanguageChanged;

        public static AppLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        public static void SetLanguage(AppLanguage language)
        {
            EnsureInitialized();
            if (_currentLanguage == language)
            {
                return;
            }

            _currentLanguage = language;
            PlayerPrefs.SetInt(LanguagePrefsKey, (int)language);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(_currentLanguage);
        }

        public static void ToggleLanguage()
        {
            EnsureInitialized();
            SetLanguage(_currentLanguage == AppLanguage.EnUS ? AppLanguage.PtBR : AppLanguage.EnUS);
        }

        public static string Get(string key, string fallback = null)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(key))
            {
                return fallback ?? string.Empty;
            }

            if (_currentLanguage == AppLanguage.PtBR && _ptBrTable.TryGetValue(key, out string ptVal))
            {
                return ptVal;
            }

            if (_enTable.TryGetValue(key, out string enVal))
            {
                return enVal;
            }

            return fallback ?? key;
        }

        public static string Format(string key, params object[] args)
        {
            string pattern = Get(key, key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }

            try
            {
                return string.Format(pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        public static string GetLanguageButtonLabel()
        {
            return CurrentLanguage == AppLanguage.PtBR
                ? Get("lang.btn.ptbr", "Idioma: Português (Mudar para EN)")
                : Get("lang.btn.enus", "Language: English (Switch to PT-BR)");
        }

        public static string TranslateEnergizationState(EnergizationState state)
        {
            switch (state)
            {
                case EnergizationState.Energized69kV:
                    return Get("state.energized_69kv", "Energized69kV");
                case EnergizationState.Energized13kV:
                    return Get("state.energized_13kv", "Energized13kV");
                case EnergizationState.Grounded:
                    return Get("state.grounded", "Grounded");
                case EnergizationState.DeEnergized:
                default:
                    return Get("state.deenergized", "DeEnergized");
            }
        }

        public static string TranslateSwitchState(SwitchState state)
        {
            return state == SwitchState.Closed
                ? Get("state.closed", "CLOSED")
                : Get("state.open", "OPEN");
        }

        public static string TranslateAlarmLabel(string tileId, string fallback)
        {
            if (string.IsNullOrEmpty(tileId))
            {
                return fallback ?? string.Empty;
            }

            return Get($"alarm.{tileId}", fallback ?? tileId);
        }

        public static string TranslateInterlockReason(string rawReason, string deviceId)
        {
            if (string.IsNullOrEmpty(rawReason))
            {
                return Format("interlock.generic", deviceId ?? string.Empty);
            }

            if (rawReason.IndexOf("ANSI 25", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Get("interlock.ansi25", rawReason);
            }

            if (rawReason.IndexOf("LOTO", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Format("interlock.loto", deviceId ?? string.Empty);
            }

            if (rawReason.IndexOf("125 V DC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawReason.IndexOf("DC-MAIN", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Get("interlock.dc_lost", rawReason);
            }

            if (rawReason.IndexOf("Local", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawReason.IndexOf("Remote", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Format("interlock.mode", deviceId ?? string.Empty);
            }

            if (rawReason.IndexOf("load", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawReason.IndexOf("breaker", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Format("interlock.load_break", deviceId ?? string.Empty);
            }

            return rawReason;
        }

        public static string GetLabTitle(LabScenarioId id, string fallback)
        {
            switch (id)
            {
                case LabScenarioId.Lab1SafeIsolationN1:
                    return Get("lab.1.title", fallback);
                case LabScenarioId.Lab2VoltageAndPowerFactor:
                    return Get("lab.2.title", fallback);
                case LabScenarioId.Lab3ThermalAndProtection:
                    return Get("lab.3.title", fallback);
                case LabScenarioId.Lab4ParallelSynchrocheck:
                    return Get("lab.4.title", fallback);
                case LabScenarioId.Sandbox:
                default:
                    return Get("lab.sandbox.title", fallback);
            }
        }

        public static string GetLabStepTitle(string stepId, string fallback)
        {
            if (string.IsNullOrEmpty(stepId))
            {
                return fallback ?? string.Empty;
            }

            return Get($"lab.step.{stepId}.title", fallback ?? stepId);
        }

        public static string GetLabStepHint(string stepId, string fallback)
        {
            if (string.IsNullOrEmpty(stepId))
            {
                return fallback ?? string.Empty;
            }

            return Get($"lab.step.{stepId}.hint", fallback ?? string.Empty);
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _enTable = LoadTable(EnResourcePath);
            _ptBrTable = LoadTable(PtBrResourcePath);

            int saved = PlayerPrefs.GetInt(LanguagePrefsKey, (int)AppLanguage.EnUS);
            _currentLanguage = saved == (int)AppLanguage.PtBR ? AppLanguage.PtBR : AppLanguage.EnUS;
        }

        private static Dictionary<string, string> LoadTable(string resourcePath)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.Ordinal);
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null || string.IsNullOrEmpty(asset.text))
            {
                return dict;
            }

            LocalizationTable table = JsonUtility.FromJson<LocalizationTable>(asset.text);
            if (table == null || table.entries == null)
            {
                return dict;
            }

            for (int i = 0; i < table.entries.Length; i++)
            {
                LocalizationEntry entry = table.entries[i];
                if (entry != null && !string.IsNullOrEmpty(entry.key))
                {
                    dict[entry.key] = entry.value ?? string.Empty;
                }
            }

            return dict;
        }
    }
}
