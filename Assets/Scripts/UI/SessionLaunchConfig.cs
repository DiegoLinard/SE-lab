using UnityEngine;

namespace SELab.UI
{
    /// <summary>
    /// Lightweight static launch configuration and persisted PlayerPrefs settings
    /// shared between MainMenu and Substation_Slice2.
    /// </summary>
    public static class SessionLaunchConfig
    {
        public const string MainMenuSceneName = "MainMenu";
        public const string SubstationSceneName = "Substation_Slice2";

        private const string SensitivityPrefKey = "SELab_MouseSensitivity";
        private const string VolumePrefKey = "SELab_MasterVolume";
        private const string DroneVoicePrefKey = "SELab_DroneVoiceVolume";
        private const float DefaultSensitivity = 0.15f;
        private const float DefaultVolume = 0.85f;
        private const float DefaultDroneVoiceVolume = 0.90f;

        public static SessionEntryMode PendingEntryMode { get; private set; } = SessionEntryMode.Sandbox;
        public static bool HasPendingLaunchMode { get; private set; }

        public static float MouseSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPrefKey, DefaultSensitivity), 0.04f, 0.50f);
            set
            {
                PlayerPrefs.SetFloat(SensitivityPrefKey, Mathf.Clamp(value, 0.04f, 0.50f));
                PlayerPrefs.Save();
            }
        }

        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, DefaultVolume));
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(VolumePrefKey, clamped);
                PlayerPrefs.Save();
                AudioListener.volume = clamped;
            }
        }

        public static float DroneVoiceVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(DroneVoicePrefKey, DefaultDroneVoiceVolume));
            set
            {
                PlayerPrefs.SetFloat(DroneVoicePrefKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }
        }

        public static void SetPendingLaunch(SessionEntryMode mode)
        {
            PendingEntryMode = mode;
            HasPendingLaunchMode = true;
        }

        public static bool TryConsumePendingLaunch(out SessionEntryMode mode)
        {
            if (HasPendingLaunchMode)
            {
                mode = PendingEntryMode;
                HasPendingLaunchMode = false;
                return true;
            }

            mode = SessionEntryMode.Sandbox;
            return false;
        }

        public static void ApplyAudioSettings()
        {
            AudioListener.volume = MasterVolume;
        }
    }
}
