using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.World
{
    /// <summary>
    /// Control House SCADA/Mimic panel. Enters Focus Mode on interact and exposes live telemetry,
    /// breaker Trip/Close buttons, OLTC Tap +/- controls, and the Interlocks ON/OFF toggle.
    /// </summary>
    public sealed class ControlPanel3D : MonoBehaviour, IInteractable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color HighlightEmission = new Color(0.20f, 0.35f, 0.50f, 1f);
        private static readonly Color ClosedColor = new Color(0.90f, 0.20f, 0.18f, 1f);
        private static readonly Color OpenColor = new Color(0.16f, 0.78f, 0.32f, 1f);
        private static readonly Color InterlockOnColor = new Color(0.16f, 0.55f, 0.28f, 1f);
        private static readonly Color InterlockOffColor = new Color(0.80f, 0.24f, 0.16f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private Transform focusAnchor;
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private Renderer[] highlightRenderers;

        [Header("Telemetry UI")]
        [SerializeField] private Text telemetryText;
        [SerializeField] private Text oltcTapText;

        [Header("Breaker Status UI")]
        [SerializeField] private Image lamp52L1;
        [SerializeField] private Text status52L1;
        [SerializeField] private Image lamp52T1;
        [SerializeField] private Text status52T1;
        [SerializeField] private Image lamp52F1;
        [SerializeField] private Text status52F1;

        [Header("Interactive Buttons")]
        [SerializeField] private Button btn52L1Close;
        [SerializeField] private Button btn52L1Trip;
        [SerializeField] private Button btn52T1Close;
        [SerializeField] private Button btn52T1Trip;
        [SerializeField] private Button btn52F1Close;
        [SerializeField] private Button btn52F1Trip;
        [SerializeField] private Button btnTapUp;
        [SerializeField] private Button btnTapDown;
        [SerializeField] private Button btnInterlocksToggle;
        [SerializeField] private Text interlocksButtonText;
        [SerializeField] private Image interlocksButtonImage;

        private readonly List<Material> _highlightMaterials = new List<Material>();

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (focusCameraController == null)
            {
                focusCameraController = FindFirstObjectByType<FocusCameraController>();
            }
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnInterlocksChanged += HandleInterlocksChanged;
                substationController.OnStationReset += HandleGridUpdated;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnInterlocksChanged -= HandleInterlocksChanged;
                substationController.OnStationReset -= HandleGridUpdated;
            }
        }

        private void Start()
        {
            if (worldCanvas != null && worldCanvas.worldCamera == null)
            {
                worldCanvas.worldCamera = Camera.main;
            }

            PrepareHighlightMaterials();
            WireButtons();
            RefreshDisplay();
        }

        public void Configure(
            SubstationController controller,
            FocusCameraController focusController,
            Transform anchor,
            Canvas canvas,
            Renderer[] highlights,
            Text telemetry,
            Text tapText,
            Image lampL1, Text statL1,
            Image lampT1, Text statT1,
            Image lampF1, Text statF1,
            Button closeL1, Button tripL1,
            Button closeT1, Button tripT1,
            Button closeF1, Button tripF1,
            Button tapUp, Button tapDown,
            Button interlocksBtn, Text interlocksTxt, Image interlocksImg)
        {
            substationController = controller;
            focusCameraController = focusController;
            focusAnchor = anchor;
            worldCanvas = canvas;
            highlightRenderers = highlights;
            telemetryText = telemetry;
            oltcTapText = tapText;
            lamp52L1 = lampL1;
            status52L1 = statL1;
            lamp52T1 = lampT1;
            status52T1 = statT1;
            lamp52F1 = lampF1;
            status52F1 = statF1;
            btn52L1Close = closeL1;
            btn52L1Trip = tripL1;
            btn52T1Close = closeT1;
            btn52T1Trip = tripT1;
            btn52F1Close = closeF1;
            btn52F1Trip = tripF1;
            btnTapUp = tapUp;
            btnTapDown = tapDown;
            btnInterlocksToggle = interlocksBtn;
            interlocksButtonText = interlocksTxt;
            interlocksButtonImage = interlocksImg;
        }

        public string GetInteractionPrompt(ToolType activeTool)
        {
            return "[LMB / E] Operate Control Panel (Focus Mode)";
        }

        public void Interact(ToolType activeTool)
        {
            if (focusCameraController != null && focusAnchor != null)
            {
                focusCameraController.EnterFocus(focusAnchor);
            }
        }

        public EquipmentNameplate GetNameplate()
        {
            return null;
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

        private void WireButtons()
        {
            BindSwitchButton(btn52L1Close, "52-L1", SwitchState.Closed);
            BindSwitchButton(btn52L1Trip, "52-L1", SwitchState.Open);
            BindSwitchButton(btn52T1Close, "52-T1", SwitchState.Closed);
            BindSwitchButton(btn52T1Trip, "52-T1", SwitchState.Open);
            BindSwitchButton(btn52F1Close, "52-F1", SwitchState.Closed);
            BindSwitchButton(btn52F1Trip, "52-F1", SwitchState.Open);

            if (btnTapUp != null)
            {
                btnTapUp.onClick.RemoveAllListeners();
                btnTapUp.onClick.AddListener(() => substationController?.StepTapUp("TR-1"));
            }

            if (btnTapDown != null)
            {
                btnTapDown.onClick.RemoveAllListeners();
                btnTapDown.onClick.AddListener(() => substationController?.StepTapDown("TR-1"));
            }

            if (btnInterlocksToggle != null)
            {
                btnInterlocksToggle.onClick.RemoveAllListeners();
                btnInterlocksToggle.onClick.AddListener(() =>
                {
                    if (substationController != null)
                    {
                        substationController.SetInterlocksEnabled(!substationController.Engine.InterlocksEnabled);
                    }
                });
            }
        }

        private void BindSwitchButton(Button button, string deviceId, SwitchState targetState)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => substationController?.RequestSwitchState(deviceId, targetState));
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            RefreshDisplay();
        }

        private void HandleInterlocksChanged(bool enabled)
        {
            RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            if (substationController == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;
            BusNode busA = engine.GetNode("BUS_A_13KV");
            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            SwitchDevice sw52L1 = engine.GetSwitch("52-L1");
            SwitchDevice sw52T1 = engine.GetSwitch("52-T1");
            SwitchDevice sw52F1 = engine.GetSwitch("52-F1");

            if (telemetryText != null)
            {
                telemetryText.text =
                    $"BUS A (13.8 kV): {busA.VoltageKv:F3} kV  ({busA.VoltagePu:F3} pu)  [{busA.State}]\n" +
                    $"HV LINE (52-L1): {sw52L1.CurrentAmps:F1} A   |   FEEDER F1 (52-F1): {sw52F1.CurrentAmps:F1} A\n" +
                    $"TR-1 LOAD: {tr1.ActivePowerMw:F2} MW  /  {tr1.ReactivePowerMvar:F2} Mvar  ({tr1.LoadingPercent:F1}% of 10 MVA)";
            }

            if (oltcTapText != null)
            {
                double boostPct = (tr1.SecondaryBoostFactor - 1.0) * 100.0;
                oltcTapText.text = $"TAP: {tr1.TapPosition:+0;-0;0} ({boostPct:+0.00;-0.00;0.00}%)";
            }

            UpdateBreakerStatus(sw52L1, lamp52L1, status52L1);
            UpdateBreakerStatus(sw52T1, lamp52T1, status52T1);
            UpdateBreakerStatus(sw52F1, lamp52F1, status52F1);

            if (interlocksButtonText != null)
            {
                interlocksButtonText.text = engine.InterlocksEnabled
                    ? "INTERLOCKS: ON (SAFE)"
                    : "INTERLOCKS: OFF (BYPASSED)";
            }

            if (interlocksButtonImage != null)
            {
                interlocksButtonImage.color = engine.InterlocksEnabled ? InterlockOnColor : InterlockOffColor;
            }
        }

        private static void UpdateBreakerStatus(SwitchDevice sw, Image lamp, Text statusText)
        {
            if (lamp != null)
            {
                lamp.color = sw.IsClosed ? ClosedColor : OpenColor;
            }

            if (statusText != null)
            {
                statusText.text = sw.IsClosed ? "CLOSED" : "OPEN";
            }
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
    }
}
