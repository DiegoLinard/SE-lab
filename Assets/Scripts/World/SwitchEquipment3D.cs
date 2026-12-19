using System.Collections.Generic;
using SELab.Sim;
using SELab.UI;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// 3D interactive switching device (89-L1, 52-L1, 89G-HV, 52-T1, 52-F1).
    /// Animates blades/indicators, renders status light & hover highlight, and delegates operations to SubstationController.
    /// </summary>
    public sealed class SwitchEquipment3D : MonoBehaviour, IInteractable, IVoltageTestable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color HighlightEmission = new Color(0.25f, 0.35f, 0.45f, 1f);
        private static readonly Color ClosedLampColor = new Color(0.95f, 0.15f, 0.12f, 1f);
        private static readonly Color OpenLampColor = new Color(0.12f, 0.85f, 0.28f, 1f);
        private static readonly Color RemoteModeColor = new Color(0.15f, 0.78f, 0.95f, 1f);
        private static readonly Color LocalModeColor = new Color(0.98f, 0.68f, 0.12f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private string deviceId;
        [SerializeField] private string voltageTestNodeId;
        [SerializeField] private Transform[] animatedBlades;
        [SerializeField] private Vector3 closedBladeEuler;
        [SerializeField] private Vector3 openBladeEuler = new Vector3(-65f, 0f, 0f);
        [SerializeField] private Transform mechanicalIndicator;
        [SerializeField] private Vector3 closedIndicatorLocalPos;
        [SerializeField] private Vector3 openIndicatorLocalPos;
        [SerializeField] private Renderer statusLightRenderer;
        [SerializeField] private Renderer[] highlightRenderers;
        [SerializeField] private GameObject lotoPadlockVisual;
        [SerializeField] private Renderer controlModeLampRenderer;
        [SerializeField] private float animationSpeed = 6f;

        private readonly List<Material> _highlightMaterials = new List<Material>();
        private Material _statusLightMaterial;
        private Material _controlModeLampMaterial;
        private SwitchState _targetState = SwitchState.Open;

        public string DeviceId => deviceId;
        public string NodeId => voltageTestNodeId;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnStationReset += HandleStationReset;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnStationReset -= HandleStationReset;
            }
        }

        private void Start()
        {
            if (substationController != null && !string.IsNullOrEmpty(deviceId))
            {
                substationController.RegisterEquipmentTransform(deviceId, transform);
            }

            PrepareMaterials();
            RefreshFromEngine(snapAnimations: true);
        }

        private void Update()
        {
            Quaternion targetRot = Quaternion.Euler(_targetState == SwitchState.Closed ? closedBladeEuler : openBladeEuler);

            if (animatedBlades != null)
            {
                for (int i = 0; i < animatedBlades.Length; i++)
                {
                    Transform blade = animatedBlades[i];
                    if (blade != null)
                    {
                        blade.localRotation = Quaternion.Slerp(blade.localRotation, targetRot, Time.deltaTime * animationSpeed);
                    }
                }
            }

            if (mechanicalIndicator != null)
            {
                Vector3 targetPos = _targetState == SwitchState.Closed ? closedIndicatorLocalPos : openIndicatorLocalPos;
                mechanicalIndicator.localPosition = Vector3.Lerp(mechanicalIndicator.localPosition, targetPos, Time.deltaTime * animationSpeed);
            }
        }

        public void Configure(
            SubstationController controller,
            string id,
            string testNodeId,
            Transform[] blades,
            Vector3 closedEuler,
            Vector3 openEuler,
            Transform indicator,
            Vector3 closedIndPos,
            Vector3 openIndPos,
            Renderer statusLamp,
            Renderer[] highlights,
            GameObject lotoPadlock = null,
            Renderer modeLamp = null)
        {
            substationController = controller;
            deviceId = id;
            voltageTestNodeId = testNodeId;
            animatedBlades = blades;
            closedBladeEuler = closedEuler;
            openBladeEuler = openEuler;
            mechanicalIndicator = indicator;
            closedIndicatorLocalPos = closedIndPos;
            openIndicatorLocalPos = openIndPos;
            statusLightRenderer = statusLamp;
            highlightRenderers = highlights;
            lotoPadlockVisual = lotoPadlock;
            controlModeLampRenderer = modeLamp;
        }

        public string GetInteractionPrompt(ToolType activeTool)
        {
            if (substationController == null || string.IsNullOrEmpty(deviceId))
            {
                return string.Empty;
            }

            if (activeTool == ToolType.VoltageDetector)
            {
                return LocalizationManager.Format("prompt.test_voltage", voltageTestNodeId);
            }

            if (activeTool == ToolType.ThermalCamera)
            {
                return LocalizationManager.Format("prompt.ir_scan", deviceId);
            }

            if (activeTool == ToolType.PhasorProbe)
            {
                return LocalizationManager.Format("prompt.phasor_pin", deviceId);
            }

            SwitchDevice sw = substationController.Engine.GetSwitch(deviceId);
            string action = LocalizationManager.Get(sw.IsClosed ? "prompt.switch_open" : "prompt.switch_close");
            string lotoTag = sw.IsLockedOut ? LocalizationManager.Get("prompt.loto_locked_tag", " [LOTO]") : string.Empty;
            string modeTag = sw.SupportsRemoteControl
                ? $" [{LocalizationManager.Get(sw.ControlMode == ControlMode.Remote ? "state.rem" : "state.loc")}]"
                : string.Empty;
            string modeHint = sw.SupportsRemoteControl ? LocalizationManager.Get("prompt.mode_hint") : string.Empty;
            return LocalizationManager.Format("prompt.switch_action",
                action, deviceId, LocalizationManager.TranslateSwitchState(sw.State), lotoTag, modeTag, modeHint);
        }

        public void Interact(ToolType activeTool)
        {
            if (activeTool != ToolType.Hands || substationController == null || string.IsNullOrEmpty(deviceId))
            {
                return;
            }

            substationController.ToggleSwitch(deviceId, OperationOrigin.LocalYard);
        }

        public void ToggleLoto()
        {
            if (substationController != null && !string.IsNullOrEmpty(deviceId))
            {
                substationController.RequestLotoToggle(deviceId);
            }
        }

        public void ToggleControlMode()
        {
            if (substationController != null && !string.IsNullOrEmpty(deviceId))
            {
                substationController.RequestControlModeToggle(deviceId);
            }
        }

        public EquipmentNameplate GetNameplate()
        {
            if (substationController == null || string.IsNullOrEmpty(deviceId))
            {
                return null;
            }

            return substationController.Engine.Nameplates.TryGetValue(deviceId, out EquipmentNameplate np) ? np : null;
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
            RefreshFromEngine(snapAnimations: false);
        }

        private void HandleStationReset(SubstationEngine engine)
        {
            RefreshFromEngine(snapAnimations: true);
        }

        private void RefreshFromEngine(bool snapAnimations)
        {
            if (substationController == null || string.IsNullOrEmpty(deviceId))
            {
                return;
            }

            if (!substationController.Engine.TryGetSwitch(deviceId, out SwitchDevice sw))
            {
                return;
            }

            _targetState = sw.State;

            if (snapAnimations)
            {
                Quaternion targetRot = Quaternion.Euler(_targetState == SwitchState.Closed ? closedBladeEuler : openBladeEuler);
                if (animatedBlades != null)
                {
                    for (int i = 0; i < animatedBlades.Length; i++)
                    {
                        if (animatedBlades[i] != null)
                        {
                            animatedBlades[i].localRotation = targetRot;
                        }
                    }
                }

                if (mechanicalIndicator != null)
                {
                    mechanicalIndicator.localPosition = _targetState == SwitchState.Closed
                        ? closedIndicatorLocalPos
                        : openIndicatorLocalPos;
                }
            }

            if (_statusLightMaterial != null)
            {
                Color lampColor = _targetState == SwitchState.Closed ? ClosedLampColor : OpenLampColor;
                if (_statusLightMaterial.HasProperty(BaseColorId))
                {
                    _statusLightMaterial.SetColor(BaseColorId, lampColor);
                }
                _statusLightMaterial.color = lampColor;
                _statusLightMaterial.SetColor(EmissionColorId, lampColor * 1.6f);
            }

            if (lotoPadlockVisual != null)
            {
                lotoPadlockVisual.SetActive(sw.IsLockedOut);
            }

            if (_controlModeLampMaterial != null && sw.SupportsRemoteControl)
            {
                Color modeColor = sw.ControlMode == ControlMode.Remote ? RemoteModeColor : LocalModeColor;
                if (_controlModeLampMaterial.HasProperty(BaseColorId))
                {
                    _controlModeLampMaterial.SetColor(BaseColorId, modeColor);
                }
                _controlModeLampMaterial.color = modeColor;
                _controlModeLampMaterial.SetColor(EmissionColorId, modeColor * 1.5f);
            }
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

            if (statusLightRenderer != null)
            {
                _statusLightMaterial = statusLightRenderer.material;
                if (_statusLightMaterial != null)
                {
                    _statusLightMaterial.EnableKeyword("_EMISSION");
                }
            }

            if (controlModeLampRenderer != null)
            {
                _controlModeLampMaterial = controlModeLampRenderer.material;
                if (_controlModeLampMaterial != null)
                {
                    _controlModeLampMaterial.EnableKeyword("_EMISSION");
                }
            }
        }
    }
}
