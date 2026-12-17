using System;
using System.Collections.Generic;
using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// 3D representation of TR-1 (10 MVA, 69/13.8 kV) supporting nameplate inspection,
    /// terminal voltage testing, and a load-scaled procedural 60 Hz hum.
    /// </summary>
    public sealed class Transformer3D : MonoBehaviour, IInteractable, IVoltageTestable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color HighlightEmission = new Color(0.25f, 0.35f, 0.45f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private string transformerId = "TR-1";
        [SerializeField] private string voltageTestNodeId = "NODE_TR1_HV";
        [SerializeField] private Renderer[] highlightRenderers;
        [SerializeField] private AudioSource humAudioSource;
        [SerializeField] private float baseEnergizedHumVolume = 0.08f;
        [SerializeField] private float maxLoadHumVolume = 0.35f;

        private readonly List<Material> _highlightMaterials = new List<Material>();
        private float _targetHumVolume;

        public string NodeId => voltageTestNodeId;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (humAudioSource == null)
            {
                humAudioSource = GetComponent<AudioSource>();
            }
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnStationReset += HandleGridUpdated;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnStationReset -= HandleGridUpdated;
            }
        }

        private void Start()
        {
            if (substationController != null && !string.IsNullOrEmpty(transformerId))
            {
                substationController.RegisterEquipmentTransform(transformerId, transform);
            }

            PrepareHighlightMaterials();
            SetupProceduralHumAudio();
            RefreshFromEngine();
        }

        private void Update()
        {
            if (humAudioSource != null)
            {
                humAudioSource.volume = Mathf.MoveTowards(humAudioSource.volume, _targetHumVolume, Time.deltaTime * 0.5f);
            }
        }

        public void Configure(
            SubstationController controller,
            string xfmrId,
            string testNodeId,
            Renderer[] highlights,
            AudioSource humSource)
        {
            substationController = controller;
            transformerId = xfmrId;
            voltageTestNodeId = testNodeId;
            highlightRenderers = highlights;
            humAudioSource = humSource;
        }

        public string GetInteractionPrompt(ToolType activeTool)
        {
            if (substationController == null || !substationController.Engine.TryGetTransformer(transformerId, out TransformerDevice xfmr))
            {
                return "[I] Inspect TR-1 Nameplate";
            }

            if (activeTool == ToolType.VoltageDetector)
            {
                return $"[LMB / E] Test Voltage ({voltageTestNodeId})  |  [I] Nameplate";
            }

            return $"{transformerId}: Tap {xfmr.TapPosition:+0;-0;0} | {xfmr.LoadingMva:F2} MVA ({xfmr.LoadingPercent:F0}%)  |  [I] Nameplate";
        }

        public void Interact(ToolType activeTool)
        {
            // Tap changes and switching are performed from the Control House panel.
        }

        public EquipmentNameplate GetNameplate()
        {
            if (substationController == null || string.IsNullOrEmpty(transformerId))
            {
                return null;
            }

            return substationController.Engine.Nameplates.TryGetValue(transformerId, out EquipmentNameplate np) ? np : null;
        }

        public void SetHighlighted(bool highlighted)
        {
            Color emission = highlighted ? HighlightEmission : Color.black;
            for (int i = 0; i < _highlightMaterials.Count; i++)
            {
                Material mat = _highlightMaterials[i];
                if (mat != null)
                {
                    mat.SetColor(EmissionColorId, emission);
                }
            }
        }

        public EnergizationState GetEnergizationState()
        {
            if (substationController == null || string.IsNullOrEmpty(voltageTestNodeId))
            {
                return EnergizationState.DeEnergized;
            }

            return substationController.Engine.TryGetNode(voltageTestNodeId, out BusNode node)
                ? node.State
                : EnergizationState.DeEnergized;
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            RefreshFromEngine();
        }

        private void RefreshFromEngine()
        {
            if (substationController == null || !substationController.Engine.TryGetTransformer(transformerId, out TransformerDevice xfmr))
            {
                _targetHumVolume = 0f;
                return;
            }

            if (!xfmr.IsEnergized)
            {
                _targetHumVolume = 0f;
                return;
            }

            float loadRatio = Mathf.Clamp01((float)(xfmr.LoadingPercent / 100.0));
            _targetHumVolume = Mathf.Lerp(baseEnergizedHumVolume, maxLoadHumVolume, loadRatio);
        }

        private void PrepareHighlightMaterials()
        {
            _highlightMaterials.Clear();
            if (highlightRenderers == null)
            {
                return;
            }

            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                Renderer r = highlightRenderers[i];
                if (r == null)
                {
                    continue;
                }

                Material mat = r.material;
                if (mat != null)
                {
                    mat.EnableKeyword("_EMISSION");
                    _highlightMaterials.Add(mat);
                }
            }
        }

        private void SetupProceduralHumAudio()
        {
            if (humAudioSource == null)
            {
                humAudioSource = gameObject.AddComponent<AudioSource>();
            }

            const int sampleRate = 22050;
            const int sampleCount = sampleRate; // Exactly 1.0s -> integer cycles of 60, 120, 240 Hz
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double wave = (0.55 * Math.Sin(2.0 * Math.PI * 60.0 * t))
                            + (0.30 * Math.Sin(2.0 * Math.PI * 120.0 * t))
                            + (0.15 * Math.Sin(2.0 * Math.PI * 240.0 * t));
                samples[i] = (float)(wave * 0.45);
            }

            AudioClip clip = AudioClip.Create("TR1_60Hz_Hum", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);

            humAudioSource.clip = clip;
            humAudioSource.loop = true;
            humAudioSource.spatialBlend = 1.0f;
            humAudioSource.minDistance = 2.5f;
            humAudioSource.maxDistance = 22f;
            humAudioSource.rolloffMode = AudioRolloffMode.Linear;
            humAudioSource.volume = 0f;
            humAudioSource.Play();
        }
    }
}
