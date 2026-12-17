using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Spawns a brief intense light & emissive flash sphere at the faulted device on OnFaultTriggered.
    /// </summary>
    public sealed class ArcFlashEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private SubstationController substationController;
        [SerializeField] private float flashDuration = 0.45f;
        [SerializeField] private float peakLightIntensity = 30f;
        [SerializeField] private float maxSphereScale = 3.2f;

        private Light _flashLight;
        private GameObject _flashSphere;
        private Material _flashMaterial;
        private float _remaining;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            CreateFlashVisuals();
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnFaultTriggered += HandleFaultTriggered;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnFaultTriggered -= HandleFaultTriggered;
            }
        }

        private void Update()
        {
            if (_remaining <= 0f)
            {
                return;
            }

            _remaining -= Time.deltaTime;
            float normalized = Mathf.Clamp01(_remaining / Mathf.Max(0.01f, flashDuration));
            float flicker = 0.7f + (0.3f * Mathf.Sin(Time.time * 95f));

            if (_flashLight != null)
            {
                _flashLight.intensity = peakLightIntensity * normalized * flicker;
                if (_remaining <= 0f)
                {
                    _flashLight.enabled = false;
                }
            }

            if (_flashSphere != null)
            {
                float scale = Mathf.Lerp(maxSphereScale, 0.4f, normalized);
                _flashSphere.transform.localScale = Vector3.one * scale;

                if (_flashMaterial != null)
                {
                    Color c = new Color(0.85f, 0.95f, 1.0f, normalized * 0.75f);
                    if (_flashMaterial.HasProperty(BaseColorId))
                    {
                        _flashMaterial.SetColor(BaseColorId, c);
                    }
                    _flashMaterial.color = c;
                    _flashMaterial.SetColor(EmissionColorId, new Color(0.7f, 0.9f, 1f, 1f) * (6f * normalized));
                }

                if (_remaining <= 0f)
                {
                    _flashSphere.SetActive(false);
                }
            }
        }

        public void Configure(SubstationController controller)
        {
            substationController = controller;
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            Vector3 pos = new Vector3(-6f, 2.5f, 2f);

            if (substationController != null && fault != null)
            {
                if (!substationController.TryGetEquipmentPosition(fault.TriggeringDeviceId, out pos))
                {
                    substationController.TryGetEquipmentPosition("TR-1", out pos);
                }
            }

            pos += Vector3.up * 2.2f;
            _remaining = flashDuration;

            if (_flashLight != null)
            {
                _flashLight.transform.position = pos;
                _flashLight.enabled = true;
                _flashLight.intensity = peakLightIntensity;
            }

            if (_flashSphere != null)
            {
                _flashSphere.transform.position = pos;
                _flashSphere.transform.localScale = Vector3.one * 0.5f;
                _flashSphere.SetActive(true);
            }
        }

        private void CreateFlashVisuals()
        {
            GameObject lightGo = new GameObject("ArcFlashLight");
            lightGo.transform.SetParent(transform, false);
            _flashLight = lightGo.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.color = new Color(0.85f, 0.95f, 1.0f, 1f);
            _flashLight.range = 24f;
            _flashLight.enabled = false;

            _flashSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _flashSphere.name = "ArcFlashSphere";
            _flashSphere.transform.SetParent(transform, false);
            Collider col = _flashSphere.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _flashMaterial = new Material(shader);
            _flashMaterial.EnableKeyword("_EMISSION");
            _flashMaterial.SetColor(EmissionColorId, new Color(0.8f, 0.95f, 1f, 1f) * 5f);

            Renderer r = _flashSphere.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = _flashMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            _flashSphere.SetActive(false);
        }
    }
}
