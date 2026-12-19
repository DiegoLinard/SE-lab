using System;
using System.Collections;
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
        private const float SequenceGapSeconds = 0.18f;

        [SerializeField] private AudioSource voiceAudioSource;

        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        private readonly HashSet<string> _missingClipIds = new HashSet<string>(StringComparer.Ordinal);

        private Coroutine _sequenceCoroutine;
        private bool _isSequencePlaying;

        public bool IsSpeaking => _isSequencePlaying || (voiceAudioSource != null && voiceAudioSource.isPlaying);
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

            AudioClip clip = LoadClip(clipId);
            if (clip == null)
            {
                return;
            }

            voiceAudioSource.clip = clip;
            voiceAudioSource.volume = Volume;
            voiceAudioSource.Play();
        }

        /// <summary>
        /// Plays a sequence of voice clips back-to-back with a short natural gap, keeping
        /// IsSpeaking true across the entire sequence so hover-hum ducking stays smooth.
        /// Returns total sequence duration in seconds (0 if no clips loaded).
        /// </summary>
        public float PlayClipSequence(params string[] clipIds)
        {
            StopVoice();

            if (voiceAudioSource == null || clipIds == null || clipIds.Length == 0)
            {
                return 0f;
            }

            List<AudioClip> clips = new List<AudioClip>(clipIds.Length);
            float totalDuration = 0f;
            for (int i = 0; i < clipIds.Length; i++)
            {
                string id = clipIds[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                AudioClip clip = LoadClip(id);
                if (clip == null)
                {
                    continue;
                }

                if (clips.Count > 0)
                {
                    totalDuration += SequenceGapSeconds;
                }
                clips.Add(clip);
                totalDuration += clip.length;
            }

            if (clips.Count == 0)
            {
                return 0f;
            }

            if (clips.Count == 1)
            {
                voiceAudioSource.clip = clips[0];
                voiceAudioSource.volume = Volume;
                voiceAudioSource.Play();
                return totalDuration;
            }

            _isSequencePlaying = true;
            _sequenceCoroutine = StartCoroutine(PlaySequenceRoutine(clips));
            return totalDuration;
        }

        public float GetSequenceDuration(params string[] clipIds)
        {
            if (clipIds == null || clipIds.Length == 0)
            {
                return 0f;
            }

            float totalDuration = 0f;
            int validCount = 0;
            for (int i = 0; i < clipIds.Length; i++)
            {
                string id = clipIds[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                AudioClip clip = LoadClip(id);
                if (clip == null)
                {
                    continue;
                }

                if (validCount > 0)
                {
                    totalDuration += SequenceGapSeconds;
                }
                totalDuration += clip.length;
                validCount++;
            }

            return totalDuration;
        }

        public void StopVoice()
        {
            if (_sequenceCoroutine != null)
            {
                StopCoroutine(_sequenceCoroutine);
                _sequenceCoroutine = null;
            }

            _isSequencePlaying = false;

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

        private AudioClip LoadClip(string clipId)
        {
            if (!_clipCache.TryGetValue(clipId, out AudioClip clip))
            {
                if (_missingClipIds.Contains(clipId))
                {
                    return null;
                }

                clip = Resources.Load<AudioClip>(ResourcesFolder + clipId);
                if (clip == null)
                {
                    _missingClipIds.Add(clipId);
                    return null;
                }

                _clipCache[clipId] = clip;
            }

            return clip;
        }

        private IEnumerator PlaySequenceRoutine(List<AudioClip> clips)
        {
            for (int i = 0; i < clips.Count; i++)
            {
                AudioClip clip = clips[i];
                if (clip != null && voiceAudioSource != null)
                {
                    voiceAudioSource.clip = clip;
                    voiceAudioSource.volume = Volume;
                    voiceAudioSource.Play();
                    yield return new WaitForSeconds(clip.length);
                }

                if (i < clips.Count - 1)
                {
                    yield return new WaitForSeconds(SequenceGapSeconds);
                }
            }

            _isSequencePlaying = false;
            _sequenceCoroutine = null;
        }
    }
}
