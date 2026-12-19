using System;
using System.Collections.Generic;
using SELab.Sim;
using SELab.UI;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// 3D representation of a 10 MVA 69/13.8 kV power transformer (TR-1 or TR-2) supporting
    /// nameplate inspection, terminal voltage testing, overload warning lamp, and load-scaled 60 Hz hum.
    /// </summary>
    public sealed class Transformer3D : MonoBehaviour, IInteractable, IVoltageTestable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color HighlightEmission = new Color(0.25f, 0.35f, 0.45f, 1f);
        private static readonly Color OverloadBodyTint = new Color(0.32f, 0.06f, 0.02f, 1f);
        private static readonly Color NormalLampColor = new Color(0.14f, 0.80f, 0.30f, 1f);
        private static readonly Color DeEnergizedLampColor = new Color(0.15f, 0.18f, 0.22f, 1f);
        private static readonly Color OverloadAmberColor = new Color(1.0f, 0.55f, 0.05f, 1f);
        private static readonly Color OverloadRedColor = new Color(1.0f, 0.12f, 0.08f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private string transformerId = "TR-1";
        [SerializeField] private string voltageTestNodeId = "NODE_TR1_HV";
        [SerializeField] private Renderer[] highlightRenderers;
        [SerializeField] private Renderer overloadLampRenderer;
        [SerializeField] private AudioSource humAudioSource;
        [SerializeField] private float baseEnergizedHumVolume = 0.08f;
        [SerializeField] private float maxLoadHumVolume = 0.35f;

        private readonly List<Material> _highlightMaterials = new List<Material>();
        private Material _overloadLampMaterial;
        private float _targetHumVolume;
        private bool _isEnergized;
        private bool _isOverloaded;
        private bool _isHighlighted;

        public string TransformerId => transformerId;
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

            PrepareMaterials();
            SetupProceduralHumAudio();
            RefreshFromEngine();
        }

        private void Update()
        {
            if (humAudioSource != null)
            {
                humAudioSource.volume = Mathf.MoveTowards(humAudioSource.volume, _targetHumVolume, Time.deltaTime * 0.5f);
            }

            if (_isOverloaded && _overloadLampMaterial != null)
            {
                float pulse = 0.5f + (0.5f * Mathf.Sin(Time.time * 8f));
                Color c = Color.Lerp(OverloadAmberColor, OverloadRedColor, pulse);
                ApplyLampColor(c, 2.2f);
            }
        }

        public void Configure(
            SubstationController controller,
            string xfmrId,
            string testNodeId,
            Renderer[] highlights,
            AudioSource humSource,
            Renderer overloadLamp = null)
        {
            substationController = controller;
            transformerId = xfmrId;
            voltageTestNodeId = testNodeId;
            highlightRenderers = highlights;
            humAudioSource = humSource;
            overloadLampRenderer = overloadLamp;
        }

        public string GetInteractionPrompt(ToolType activeTool)
        {
            if (substationController == null || !substationController.Engine.TryGetTransformer(transformerId, out TransformerDevice xfmr))
            {
                return LocalizationManager.Format("prompt.xfmr_inspect", transformerId);
            }

            if (activeTool == ToolType.VoltageDetector)
            {
                return LocalizationManager.Format("prompt.test_voltage", voltageTestNodeId);
            }

            if (activeTool == ToolType.ThermalCamera)
            {
                return LocalizationManager.Format("prompt.ir_scan", transformerId);
            }

            if (activeTool == ToolType.PhasorProbe)
            {
                return LocalizationManager.Format("prompt.phasor_pin", transformerId);
            }

            string overloadTag = xfmr.IsOverloaded ? LocalizationManager.Get("prompt.overload_tag") : string.Empty;
            return LocalizationManager.Format("prompt.xfmr",
                transformerId, xfmr.TapPosition.ToString("+0;-0;0"),
                xfmr.LoadingMva.ToString("F2"), xfmr.LoadingPercent.ToString("F0"), overloadTag);
        }

        public void Interact(ToolType activeTool)
        {
            // Tap changes and switching are performed from the Control House panels.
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
            _isHighlighted = highlighted;
            ApplyBodyEmission();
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
                _isEnergized = false;
                _isOverloaded = false;
                UpdateStaticVisuals();
                return;
            }

            _isEnergized = xfmr.IsEnergized;
            _isOverloaded = xfmr.IsOverloaded;

            if (!_isEnergized)
            {
                _targetHumVolume = 0f;
            }
            else
            {
                float loadRatio = Mathf.Clamp01((float)(xfmr.LoadingPercent / 100.0));
                _targetHumVolume = _isOverloaded
                    ? maxLoadHumVolume * 1.25f
                    : Mathf.Lerp(baseEnergizedHumVolume, maxLoadHumVolume, loadRatio);
            }

            UpdateStaticVisuals();
        }

        private void UpdateStaticVisuals()
        {
            ApplyBodyEmission();

            if (_overloadLampMaterial != null && !_isOverloaded)
            {
                if (_isEnergized)
                {
                    ApplyLampColor(NormalLampColor, 1.1f);
                }
                else
                {
                    ApplyLampColor(DeEnergizedLampColor, 0.0f);
                }
            }
        }

        private void ApplyBodyEmission()
        {
            Color emission = _isHighlighted
                ? HighlightEmission
                : (_isOverloaded ? OverloadBodyTint : Color.black);

            for (int i = 0; i < _highlightMaterials.Count; i++)
            {
                Material mat = _highlightMaterials[i];
                if (mat != null)
                {
                    mat.SetColor(EmissionColorId, emission);
                }
            }
        }

        private void ApplyLampColor(Color baseColor, float emissionMultiplier)
        {
            if (_overloadLampMaterial == null)
            {
                return;
            }

            if (_overloadLampMaterial.HasProperty(BaseColorId))
            {
                _overloadLampMaterial.SetColor(BaseColorId, baseColor);
            }
            _overloadLampMaterial.color = baseColor;
            _overloadLampMaterial.SetColor(EmissionColorId, baseColor * emissionMultiplier);
        }

        private void PrepareMaterials()
        {
            _highlightMaterials.Clear();
            if (highlightRenderers != null)
            {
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

            if (overloadLampRenderer != null)
            {
                _overloadLampMaterial = overloadLampRenderer.material;
                if (_overloadLampMaterial != null)
                {
                    _overloadLampMaterial.EnableKeyword("_EMISSION");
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

            AudioClip clip = AudioClip.Create($"{transformerId}_60Hz_Hum", sampleCount, 1, sampleRate, false);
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
