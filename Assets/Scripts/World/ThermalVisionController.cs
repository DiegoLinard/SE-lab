using System;
using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Drives RenderGraph-safe Ironbow Thermal IR material overrides across the switchyard
    /// when ToolType.ThermalCamera is active, restoring original/X-Ray materials on exit.
    /// </summary>
    public sealed class ThermalVisionController : MonoBehaviour
    {
        private const int BucketCount = 64;
        private const double MinTempC = 20.0;
        private const double MaxTempC = 115.0;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private sealed class TrackedRenderer
        {
            public Renderer Renderer;
            public Material[] OriginalMaterials;
            public SwitchEquipment3D SwitchEq;
            public ConductorBus3D BusEq;
            public Transformer3D TransformerEq;
        }

        [SerializeField] private SubstationController substationController;
        [SerializeField] private ToolManager toolManager;

        private readonly List<TrackedRenderer> _tracked = new List<TrackedRenderer>();
        private Material[] _ironbowBuckets;
        private Material _backgroundColdMaterial;
        private bool _isThermalActive;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
            BuildIronbowPalette();
        }

        private void OnEnable()
        {
            if (toolManager != null)
            {
                toolManager.OnToolChanged += HandleToolChanged;
            }

            if (substationController != null)
            {
                substationController.OnThermalUpdated += HandleThermalUpdated;
                substationController.OnGridUpdated += HandleThermalUpdated;
                substationController.OnStationReset += HandleThermalUpdated;
            }
        }

        private void OnDisable()
        {
            if (toolManager != null)
            {
                toolManager.OnToolChanged -= HandleToolChanged;
            }

            if (substationController != null)
            {
                substationController.OnThermalUpdated -= HandleThermalUpdated;
                substationController.OnGridUpdated -= HandleThermalUpdated;
                substationController.OnStationReset -= HandleThermalUpdated;
            }

            RestoreOriginalMaterials();
        }

        private void OnDestroy()
        {
            RestoreOriginalMaterials();
        }

        public void Configure(SubstationController controller, ToolManager tools)
        {
            substationController = controller;
            toolManager = tools;
        }

        public static Color EvaluateIronbow(double tempC)
        {
            float t = Mathf.Clamp01((float)((tempC - MinTempC) / (MaxTempC - MinTempC)));

            // Ironbow stops: Indigo -> Purple/Magenta -> Bright Orange/Red -> Blazing Yellow -> White
            Color c0 = new Color(0.07f, 0.08f, 0.30f, 1f); // ~20-28 C
            Color c1 = new Color(0.62f, 0.13f, 0.51f, 1f); // ~48 C
            Color c2 = new Color(0.98f, 0.39f, 0.08f, 1f); // ~75 C
            Color c3 = new Color(1.00f, 0.91f, 0.19f, 1f); // ~96 C
            Color c4 = new Color(1.00f, 1.00f, 0.95f, 1f); // ~115 C

            if (t < 0.28f) return Color.Lerp(c0, c1, t / 0.28f);
            if (t < 0.58f) return Color.Lerp(c1, c2, (t - 0.28f) / 0.30f);
            if (t < 0.82f) return Color.Lerp(c2, c3, (t - 0.58f) / 0.24f);
            return Color.Lerp(c3, c4, (t - 0.82f) / 0.18f);
        }

        private void HandleToolChanged(ToolType activeTool)
        {
            if (activeTool == ToolType.ThermalCamera)
            {
                EnterThermalMode();
            }
            else
            {
                RestoreOriginalMaterials();
            }
        }

        private void HandleThermalUpdated(SubstationEngine engine)
        {
            if (_isThermalActive)
            {
                ApplyThermalColors();
            }
        }

        private void EnterThermalMode()
        {
            if (_isThermalActive)
            {
                return;
            }

            _isThermalActive = true;
            _tracked.Clear();

            MeshRenderer[] allRenderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                MeshRenderer mr = allRenderers[i];
                if (mr == null || !mr.enabled)
                {
                    continue;
                }

                // Leave glass windows, transient arc-flash spheres, and the Guide Drone untouched
                if (mr.gameObject.name.IndexOf("ArcFlash", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                if (mr.GetComponentInParent<GuideDroneController>() != null)
                {
                    continue;
                }

                Material firstMat = mr.sharedMaterial;
                if (firstMat != null && firstMat.name.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                TrackedRenderer tr = new TrackedRenderer
                {
                    Renderer = mr,
                    OriginalMaterials = mr.sharedMaterials,
                    SwitchEq = mr.GetComponentInParent<SwitchEquipment3D>(),
                    BusEq = mr.GetComponentInParent<ConductorBus3D>(),
                    TransformerEq = mr.GetComponentInParent<Transformer3D>()
                };
                _tracked.Add(tr);
            }

            ApplyThermalColors();
        }

        private void ApplyThermalColors()
        {
            if (substationController == null || _ironbowBuckets == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;

            for (int i = 0; i < _tracked.Count; i++)
            {
                TrackedRenderer tr = _tracked[i];
                if (tr.Renderer == null)
                {
                    continue;
                }

                Material targetMat = _backgroundColdMaterial;

                if (tr.BusEq != null && engine.TryGetNode(tr.BusEq.NodeId, out BusNode node))
                {
                    targetMat = GetBucketMaterial(node.TemperatureC);
                }
                else if (tr.SwitchEq != null && engine.TryGetSwitch(tr.SwitchEq.DeviceId, out SwitchDevice sw))
                {
                    targetMat = GetBucketMaterial(sw.TemperatureC);
                }
                else if (tr.TransformerEq != null && engine.TryGetTransformer(tr.TransformerEq.TransformerId, out TransformerDevice xfmr))
                {
                    targetMat = GetBucketMaterial(xfmr.HotSpotTemperatureC);
                }

                int count = tr.OriginalMaterials != null ? tr.OriginalMaterials.Length : 1;
                if (count <= 1)
                {
                    tr.Renderer.sharedMaterial = targetMat;
                }
                else
                {
                    Material[] mats = new Material[count];
                    for (int m = 0; m < count; m++)
                    {
                        mats[m] = targetMat;
                    }
                    tr.Renderer.sharedMaterials = mats;
                }
            }
        }

        private void RestoreOriginalMaterials()
        {
            if (!_isThermalActive)
            {
                return;
            }

            _isThermalActive = false;

            for (int i = 0; i < _tracked.Count; i++)
            {
                TrackedRenderer tr = _tracked[i];
                if (tr.Renderer != null && tr.OriginalMaterials != null)
                {
                    tr.Renderer.sharedMaterials = tr.OriginalMaterials;
                }
            }

            _tracked.Clear();
        }

        private Material GetBucketMaterial(double tempC)
        {
            float t = Mathf.Clamp01((float)((tempC - MinTempC) / (MaxTempC - MinTempC)));
            int index = Mathf.Clamp(Mathf.RoundToInt(t * (BucketCount - 1)), 0, BucketCount - 1);
            return _ironbowBuckets[index];
        }

        private void BuildIronbowPalette()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _ironbowBuckets = new Material[BucketCount];

            for (int i = 0; i < BucketCount; i++)
            {
                double temp = MinTempC + (((MaxTempC - MinTempC) * i) / (BucketCount - 1));
                Color c = EvaluateIronbow(temp);
                Material mat = new Material(shader);
                mat.SetColor(BaseColorId, c);
                mat.color = c;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, c * 0.55f);
                _ironbowBuckets[i] = mat;
            }

            Color bgColor = new Color(0.04f, 0.06f, 0.16f, 1f);
            _backgroundColdMaterial = new Material(shader);
            _backgroundColdMaterial.SetColor(BaseColorId, bgColor);
            _backgroundColdMaterial.color = bgColor;
            _backgroundColdMaterial.EnableKeyword("_EMISSION");
            _backgroundColdMaterial.SetColor(EmissionColorId, bgColor * 0.25f);
        }
    }
}
