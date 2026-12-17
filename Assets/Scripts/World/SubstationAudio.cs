using System;
using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Synthesizes lightweight procedural audio feedback for switching, interlock blocks,
    /// Voltage Detector readings, and arc-flash/ground-fault trips.
    /// </summary>
    public sealed class SubstationAudio : MonoBehaviour
    {
        [SerializeField] private SubstationController substationController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private AudioSource sfxSource;

        private readonly Dictionary<string, SwitchState> _lastSwitchStates = new Dictionary<string, SwitchState>(StringComparer.Ordinal);
        private AudioClip _breakerClunkClip;
        private AudioClip _interlockBuzzClip;
        private AudioClip _voltageLiveBeepClip;
        private AudioClip _voltageDeadToneClip;
        private AudioClip _arcFlashCrackClip;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (playerInteractor == null)
            {
                playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            }

            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
                if (sfxSource == null)
                {
                    sfxSource = gameObject.AddComponent<AudioSource>();
                }
            }

            sfxSource.spatialBlend = 0f;
            sfxSource.playOnAwake = false;

            BuildProceduralClips();
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnOperationBlocked += HandleOperationBlocked;
                substationController.OnFaultTriggered += HandleFaultTriggered;
                substationController.OnStationReset += HandleStationReset;
            }

            if (playerInteractor != null)
            {
                playerInteractor.OnVoltageTested += HandleVoltageTested;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnOperationBlocked -= HandleOperationBlocked;
                substationController.OnFaultTriggered -= HandleFaultTriggered;
                substationController.OnStationReset -= HandleStationReset;
            }

            if (playerInteractor != null)
            {
                playerInteractor.OnVoltageTested -= HandleVoltageTested;
            }
        }

        private void Start()
        {
            if (substationController != null)
            {
                CacheSwitchStates(substationController.Engine);
            }
        }

        public void Configure(SubstationController controller, PlayerInteractor interactor)
        {
            substationController = controller;
            playerInteractor = interactor;
        }

        private void HandleStationReset(SubstationEngine engine)
        {
            CacheSwitchStates(engine);
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            bool anySwitchChanged = false;
            foreach (SwitchDevice sw in engine.Switches.Values)
            {
                if (_lastSwitchStates.TryGetValue(sw.Id, out SwitchState prev) && prev != sw.State)
                {
                    anySwitchChanged = true;
                }

                _lastSwitchStates[sw.Id] = sw.State;
            }

            if (anySwitchChanged && _breakerClunkClip != null)
            {
                sfxSource.PlayOneShot(_breakerClunkClip, 0.75f);
            }
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            if (_interlockBuzzClip != null)
            {
                sfxSource.PlayOneShot(_interlockBuzzClip, 0.65f);
            }
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            if (_arcFlashCrackClip != null)
            {
                sfxSource.PlayOneShot(_arcFlashCrackClip, 0.90f);
            }
        }

        private void HandleVoltageTested(string nodeId, EnergizationState state)
        {
            bool isLive = state == EnergizationState.Energized69kV || state == EnergizationState.Energized13kV;
            AudioClip clip = isLive ? _voltageLiveBeepClip : _voltageDeadToneClip;
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip, isLive ? 0.65f : 0.45f);
            }
        }

        private void CacheSwitchStates(SubstationEngine engine)
        {
            if (engine == null)
            {
                return;
            }

            _lastSwitchStates.Clear();
            foreach (SwitchDevice sw in engine.Switches.Values)
            {
                _lastSwitchStates[sw.Id] = sw.State;
            }
        }

        private void BuildProceduralClips()
        {
            _breakerClunkClip = CreateClunkClip();
            _interlockBuzzClip = CreateBuzzClip();
            _voltageLiveBeepClip = CreateToneClip("VoltageLiveBeep", 2400f, 0.14f, 0.45f);
            _voltageDeadToneClip = CreateToneClip("VoltageDeadTone", 640f, 0.14f, 0.35f);
            _arcFlashCrackClip = CreateArcFlashClip();
        }

        private static AudioClip CreateClunkClip()
        {
            const int sampleRate = 22050;
            int count = (int)(sampleRate * 0.18f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(101);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 28f);
                float thud = Mathf.Sin(2f * Mathf.PI * 115f * t);
                float click = (float)((rng.NextDouble() * 2.0) - 1.0) * Mathf.Exp(-t * 85f);
                samples[i] = ((thud * 0.7f) + (click * 0.45f)) * env * 0.8f;
            }

            AudioClip clip = AudioClip.Create("BreakerClunk", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateBuzzClip()
        {
            const int sampleRate = 22050;
            int count = (int)(sampleRate * 0.26f);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((0.26f - t) * 20f);
                float gate = (t < 0.11f || t > 0.14f) ? 1f : 0.1f;
                float wave = Mathf.Sin(2f * Mathf.PI * 190f * t) + (0.5f * Mathf.Sin(2f * Mathf.PI * 380f * t));
                samples[i] = wave * env * gate * 0.35f;
            }

            AudioClip clip = AudioClip.Create("InterlockBuzz", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float frequency, float duration, float amplitude)
        {
            const int sampleRate = 22050;
            int count = (int)(sampleRate * duration);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(t * 80f) * Mathf.Clamp01((duration - t) * 40f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateArcFlashClip()
        {
            const int sampleRate = 22050;
            int count = (int)(sampleRate * 0.55f);
            float[] samples = new float[count];
            System.Random rng = new System.Random(404);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 6.5f);
                float noise = (float)((rng.NextDouble() * 2.0) - 1.0);
                float hum = Mathf.Sin(2f * Mathf.PI * 120f * t);
                samples[i] = ((noise * 0.8f) + (hum * 0.35f)) * env * 0.85f;
            }

            AudioClip clip = AudioClip.Create("ArcFlashCrack", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
