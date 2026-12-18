using System;
using System.Collections.Generic;
using SELab.UI;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Plays pre-generated offline TTS voice clips for the Guide Drone from
    /// Resources/Audio/DroneVoice/, failing silently if clips are not yet generated.
    /// </summary>
    public sealed class GuideDroneVoicePlayer : MonoBehaviour
    {
        private const string ResourcesFolder = "Audio/DroneVoice/";

        [SerializeField] private AudioSource voiceAudioSource;

        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly HashSet<string> _missingClipIds = new HashSet<string>(StringComparer.Ordinal);

        public bool IsSpeaking => voiceAudioSource != null && voiceAudioSource.isPlaying;
        public float Volume { get; private set; } = 0.90f;

        private void Awake()
        {
            if (voiceAudioSource == null)
            {
                voiceAudioSource = GetComponent<AudioSource>();
            }

            if (voiceAudioSource != null)
            {
                voiceAudioSource.playOnAwake = false;
                voiceAudioSource.loop = false;
                voiceAudioSource.spatialBlend = 0.35f;
            }

            Volume = SessionLaunchConfig.DroneVoiceVolume;
        }

        public void Configure(AudioSource audioSource)
        {
            voiceAudioSource = audioSource;
            if (voiceAudioSource != null)
            {
                voiceAudioSource.playOnAwake = false;
                voiceAudioSource.loop = false;
                voiceAudioSource.spatialBlend = 0.35f;
            }
        }

        public void PlayClip(string clipId)
        {
            if (string.IsNullOrEmpty(clipId) || voiceAudioSource == null)
            {
                return;
            }

            StopVoice();

            if (!_clipCache.TryGetValue(clipId, out AudioClip clip))
            {
                if (_missingClipIds.Contains(clipId))
                {
                    return;
                }

                clip = Resources.Load<AudioClip>(ResourcesFolder + clipId);
                if (clip == null)
                {
                    _missingClipIds.Add(clipId);
                    return;
                }

                _clipCache[clipId] = clip;
            }

            voiceAudioSource.clip = clip;
            voiceAudioSource.volume = Volume;
            voiceAudioSource.Play();
        }

        public void StopVoice()
        {
            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
            {
                voiceAudioSource.Stop();
            }
        }

        public void SetVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            if (voiceAudioSource != null)
            {
                voiceAudioSource.volume = Volume;
            }
        }
    }
}
