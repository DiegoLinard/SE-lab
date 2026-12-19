using System;
using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using SELab.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Live 2D Field Tablet Single-Line Diagram (SLD) toggled with [Tab] or [3].
    /// Read-only monitoring with clickable devices/buses for live phasor, thermal, and nameplate telemetry.
    /// </summary>
    public sealed class TabletSldUI : MonoBehaviour
    {
        private static readonly Color Color69kV = new Color(0.92f, 0.20f, 0.16f, 1f);
        private static readonly Color Color13kV = new Color(0.96f, 0.65f, 0.12f, 1f);
        private static readonly Color ColorDeEnergized = new Color(0.20f, 0.48f, 0.90f, 1f);
        private static readonly Color ColorGrounded = new Color(0.16f, 0.80f, 0.30f, 1f);
        private static readonly Color ColorDcLive = new Color(0.18f, 0.78f, 0.88f, 1f);
        private static readonly Color SwitchClosedColor = new Color(0.86f, 0.18f, 0.16f, 1f);
        private static readonly Color SwitchOpenColor = new Color(0.16f, 0.68f, 0.30f, 1f);
        private static readonly Color OverloadColor = new Color(0.95f, 0.22f, 0.12f, 1f);
        private static readonly Color NormalXfmrColor = new Color(0.20f, 0.62f, 0.78f, 1f);

        private sealed class BusBinding
        {
            public string NodeId;
            public List<Image> Segments = new List<Image>();
            public Text Label;
        }

        private sealed class SwitchBinding
        {
            public string DeviceId;
            public Image BoxImage;
            public Text StateText;
            public GameObject LotoBadge;
            public Text ModeTag;
        }

        private sealed class TransformerBinding
        {
            public string TransformerId;
            public Image PrimaryRing;
            public Image SecondaryRing;
            public Text Label;
        }

        [SerializeField] private SubstationController substationController;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private ToolManager toolManager;

        [SerializeField] private GameObject tabletRoot;
        [SerializeField] private RectTransform diagramContainer;
        [SerializeField] private Text inspectorTitleText;
        [SerializeField] private Text inspectorBodyText;
        [SerializeField] private Button closeButton;

        private readonly List<BusBinding> _busBindings = new List<BusBinding>();
        private readonly List<SwitchBinding> _switchBindings = new List<SwitchBinding>();
        private readonly List<TransformerBinding> _xfmrBindings = new List<TransformerBinding>();

        private InputAction _toggleAction;
        private InputAction _escapeAction;
        private Font _uiFont;
        private bool _isOpen;
        private int _openedFrame = -1;
        private string _selectedTargetId = "TR-1";
        private bool _diagramBuilt;

        public bool IsOpen => _isOpen;
        public int LastClosedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (firstPersonController == null) firstPersonController = FindFirstObjectByType<FirstPersonController>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                      ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            _toggleAction = new InputAction("ToggleTabletSLD", InputActionType.Button);
            _toggleAction.AddBinding("<Keyboard>/tab");
            _toggleAction.AddBinding("<Keyboard>/3");
            _toggleAction.AddBinding("<Keyboard>/numpad3");
            _toggleAction.performed += OnTogglePerformed;

            _escapeAction = new InputAction("CloseTabletSLD", InputActionType.Button);
            _escapeAction.AddBinding("<Keyboard>/escape");
            _escapeAction.performed += OnEscapePerformed;
        }

        private void OnEnable()
        {
            _toggleAction?.Enable();
            _escapeAction?.Enable();

            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleEngineUpdated;
                substationController.OnThermalUpdated += HandleEngineUpdated;
                substationController.OnStationReset += HandleEngineUpdated;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            _toggleAction?.Disable();
            _escapeAction?.Disable();

            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleEngineUpdated;
                substationController.OnThermalUpdated -= HandleEngineUpdated;
                substationController.OnStationReset -= HandleEngineUpdated;
            }
        }

        private void OnDestroy()
        {
            if (_toggleAction != null)
            {
                _toggleAction.performed -= OnTogglePerformed;
                _toggleAction.Dispose();
            }

            if (_escapeAction != null)
            {
                _escapeAction.performed -= OnEscapePerformed;
                _escapeAction.Dispose();
            }
        }

        private void Start()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            BuildDiagramIfNeeded();
            RefreshAll();

            if (tabletRoot != null)
            {
                tabletRoot.SetActive(false);
            }
        }

        public void Configure(
            SubstationController controller,
            FirstPersonController fpsController,
            FocusCameraController focusController,
            PlayerInteractor interactor,
            ToolManager tools,
            GameObject root,
            RectTransform diagramArea,
            Text inspTitle,
            Text inspBody,
            Button closeBtn)
        {
            substationController = controller;
            firstPersonController = fpsController;
            focusCameraController = focusController;
            playerInteractor = interactor;
            toolManager = tools;
            tabletRoot = root;
            diagramContainer = diagramArea;
            inspectorTitleText = inspTitle;
            inspectorBodyText = inspBody;
            closeButton = closeBtn;
        }

        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            BuildDiagramIfNeeded();
            _isOpen = true;
            _openedFrame = Time.frameCount;

            if (tabletRoot != null)
            {
                tabletRoot.SetActive(true);
            }

            firstPersonController?.SetMovementEnabled(false);
            if (playerInteractor != null) playerInteractor.InteractionEnabled = false;
            if (toolManager != null) toolManager.InputEnabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshAll();
        }

        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            LastClosedFrame = Time.frameCount;
            if (tabletRoot != null)
            {
                tabletRoot.SetActive(false);
            }

            if (playerInteractor != null) playerInteractor.InteractionEnabled = true;
            if (toolManager != null) toolManager.InputEnabled = true;

            bool stayUnlocked = focusCameraController != null && focusCameraController.IsFocused;
            if (!stayUnlocked)
            {
                firstPersonController?.SetMovementEnabled(true);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (_isOpen)
            {
                if (Time.frameCount > _openedFrame)
                {
                    Close();
                }
            }
            else
            {
                if (toolManager != null && !toolManager.InputEnabled)
                {
                    return;
                }

                Open();
            }
        }

        private void OnEscapePerformed(InputAction.CallbackContext context)
        {
            if (_isOpen && Time.frameCount > _openedFrame)
            {
                Close();
            }
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            if (_isOpen)
            {
                RefreshAll();
            }
        }

        private void HandleEngineUpdated(SubstationEngine engine)
        {
            if (_isOpen)
            {
                RefreshAll();
            }
        }

        private void SelectTarget(string id)
        {
            _selectedTargetId = id;
            RefreshInspector();
        }

        private void BuildDiagramIfNeeded()
        {
            if (_diagramBuilt || diagramContainer == null || substationController == null)
            {
                return;
            }

            _diagramBuilt = true;
            SubstationEngine engine = substationController.Engine;
            bool isSlice2 = engine.Nodes.ContainsKey("BUS_B_13KV");

            if (isSlice2)
            {
                BuildSlice2Diagram();
            }
            else
            {
                BuildSlice1Diagram();
            }
        }

        private void BuildSlice2Diagram()
        {
            // Bay 1 (x=0.25) & Bay 2 (x=0.75) HV
            AddBusNode("SRC_69KV_1", "SRC 1\n69 kV", 0.25f, 0.93f, 0.14f, 0.03f);
            AddBusNode("SRC_69KV_2", "SRC 2\n69 kV", 0.75f, 0.93f, 0.14f, 0.03f);

            AddLineSegment("SRC_69KV_1", 0.25f, 0.875f, 0.006f, 0.08f);
            AddLineSegment("SRC_69KV_2", 0.75f, 0.875f, 0.006f, 0.08f);

            AddSwitchSymbol("89-L1", 0.25f, 0.83f);
            AddSwitchSymbol("89-L2", 0.75f, 0.83f);

            AddBusNode("NODE_HV_LINE_1", "HV1", 0.25f, 0.74f, 0.22f, 0.014f);
            AddBusNode("NODE_HV_LINE_2", "HV2", 0.75f, 0.74f, 0.22f, 0.014f);
            AddLineSegment("NODE_HV_LINE_1", 0.37f, 0.74f, 0.20f, 0.006f);
            AddLineSegment("NODE_HV_LINE_2", 0.63f, 0.74f, 0.20f, 0.006f);
            AddSwitchSymbol("89-S", 0.50f, 0.74f);

            AddLineSegment("NODE_HV_LINE_1", 0.25f, 0.695f, 0.006f, 0.08f);
            AddLineSegment("NODE_HV_LINE_2", 0.75f, 0.695f, 0.006f, 0.08f);

            AddSwitchSymbol("52-L1", 0.25f, 0.65f);
            AddSwitchSymbol("52-L2", 0.75f, 0.65f);

            AddBusNode("NODE_TR1_HV", "TR1 HV", 0.25f, 0.57f, 0.14f, 0.014f);
            AddBusNode("NODE_TR2_HV", "TR2 HV", 0.75f, 0.57f, 0.14f, 0.014f);

            // Earthing switches & GND
            AddLineSegment("NODE_TR1_HV", 0.17f, 0.57f, 0.12f, 0.005f);
            AddSwitchSymbol("89G-HV1", 0.11f, 0.57f);
            AddGroundSymbol("GND", 0.05f, 0.57f);

            AddLineSegment("NODE_TR2_HV", 0.83f, 0.57f, 0.12f, 0.005f);
            AddSwitchSymbol("89G-HV2", 0.89f, 0.57f);
            AddGroundSymbol("GND", 0.95f, 0.57f);

            // Transformers
            AddTransformerSymbol("TR-1", 0.25f, 0.47f);
            AddTransformerSymbol("TR-2", 0.75f, 0.47f);

            AddBusNode("NODE_TR1_LV", "TR1 LV", 0.25f, 0.37f, 0.08f, 0.012f);
            AddBusNode("NODE_TR2_LV", "TR2 LV", 0.75f, 0.37f, 0.08f, 0.012f);

            AddSwitchSymbol("52-T1", 0.25f, 0.31f);
            AddSwitchSymbol("52-T2", 0.75f, 0.31f);

            // MV Buses & Tie
            AddBusNode("BUS_A_13KV", "BUS A (13.8 kV)", 0.25f, 0.23f, 0.36f, 0.018f);
            AddBusNode("BUS_B_13KV", "BUS B (13.8 kV)", 0.75f, 0.23f, 0.36f, 0.018f);
            AddLineSegment("BUS_A_13KV", 0.44f, 0.23f, 0.08f, 0.008f);
            AddLineSegment("BUS_B_13KV", 0.56f, 0.23f, 0.08f, 0.008f);
            AddSwitchSymbol("52-T", 0.50f, 0.23f);

            // 4 Feeders
            AddLineSegment("BUS_A_13KV", 0.14f, 0.185f, 0.005f, 0.08f);
            AddSwitchSymbol("52-F1", 0.14f, 0.14f);
            AddBusNode("NODE_F1_LOAD", "F1 Urban\n4.5 MW", 0.14f, 0.06f, 0.14f, 0.045f);

            AddLineSegment("BUS_A_13KV", 0.34f, 0.185f, 0.005f, 0.08f);
            AddSwitchSymbol("52-F4", 0.34f, 0.14f);
            AddBusNode("NODE_F4_AUX", "F4 Aux\n0.15 MW", 0.34f, 0.06f, 0.14f, 0.045f);

            AddLineSegment("BUS_B_13KV", 0.66f, 0.185f, 0.005f, 0.08f);
            AddSwitchSymbol("52-F2", 0.66f, 0.14f);
            AddBusNode("NODE_F2_LOAD", "F2 Ind.\n5.5 MW", 0.66f, 0.06f, 0.14f, 0.045f);

            AddLineSegment("BUS_B_13KV", 0.86f, 0.185f, 0.005f, 0.08f);
            AddSwitchSymbol("52-F3", 0.86f, 0.14f);
            AddBusNode("NODE_F3_CAP", "F3 Cap\n2.4 Mvar", 0.86f, 0.06f, 0.14f, 0.045f);

            // 125V DC Control Bus badge
            AddBusNode("BUS_DC_125V", "125V DC", 0.50f, 0.93f, 0.13f, 0.03f);
            AddSwitchSymbol("DC-MAIN", 0.50f, 0.84f);
        }

        private void BuildSlice1Diagram()
        {
            AddBusNode("SRC_69KV", "SRC 69 kV", 0.50f, 0.90f, 0.24f, 0.03f);
            AddLineSegment("SRC_69KV", 0.50f, 0.84f, 0.006f, 0.09f);
            AddSwitchSymbol("89-L1", 0.50f, 0.79f);
            AddBusNode("NODE_HV_LINE", "HV LINE", 0.50f, 0.70f, 0.22f, 0.014f);
            AddSwitchSymbol("52-L1", 0.50f, 0.61f);
            AddBusNode("NODE_TR1_HV", "TR1 HV", 0.50f, 0.53f, 0.20f, 0.014f);
            AddLineSegment("NODE_TR1_HV", 0.36f, 0.53f, 0.18f, 0.005f);
            AddSwitchSymbol("89G-HV", 0.28f, 0.53f);
            AddGroundSymbol("GND", 0.18f, 0.53f);
            AddTransformerSymbol("TR-1", 0.50f, 0.43f);
            AddBusNode("NODE_TR1_LV", "TR1 LV", 0.50f, 0.33f, 0.14f, 0.012f);
            AddSwitchSymbol("52-T1", 0.50f, 0.26f);
            AddBusNode("BUS_A_13KV", "BUS A (13.8 kV)", 0.50f, 0.19f, 0.40f, 0.018f);
            AddSwitchSymbol("52-F1", 0.50f, 0.12f);
            AddBusNode("NODE_F1_LOAD", "F1 Urban (4.5 MW)", 0.50f, 0.05f, 0.22f, 0.045f);
        }

        private void AddBusNode(string nodeId, string label, float cx, float cy, float w, float h)
        {
            GameObject go = CreateRect($"Bus_{nodeId}", diagramContainer, cx, cy, w, h);
            Image img = go.AddComponent<Image>();
            img.color = ColorDeEnergized;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectTarget(nodeId));

            Text txt = CreateText("Lbl", go.transform, label, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;

            _busBindings.Add(new BusBinding
            {
                NodeId = nodeId,
                Segments = new List<Image> { img },
                Label = txt
            });
        }

        private void AddLineSegment(string nodeId, float cx, float cy, float w, float h)
        {
            GameObject go = CreateRect($"Seg_{nodeId}", diagramContainer, cx, cy, w, h);
            Image img = go.AddComponent<Image>();
            img.color = ColorDeEnergized;
            img.raycastTarget = false;

            BusBinding existing = _busBindings.Find(b => string.Equals(b.NodeId, nodeId, StringComparison.Ordinal));
            if (existing != null)
            {
                existing.Segments.Add(img);
            }
            else
            {
                _busBindings.Add(new BusBinding
                {
                    NodeId = nodeId,
                    Segments = new List<Image> { img }
                });
            }
        }

        private void AddGroundSymbol(string nodeId, float cx, float cy)
        {
            AddBusNode(nodeId, "GND", cx, cy, 0.06f, 0.032f);
        }

        private void AddSwitchSymbol(string deviceId, float cx, float cy)
        {
            GameObject go = CreateRect($"Sw_{deviceId}", diagramContainer, cx, cy, 0.105f, 0.046f);
            Image img = go.AddComponent<Image>();
            img.color = SwitchClosedColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectTarget(deviceId));

            Text stateTxt = CreateText("State", go.transform, deviceId, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            stateTxt.raycastTarget = false;

            // Yellow LOTO badge (top-right corner)
            GameObject lotoGo = CreateRect("LotoBadge", go.transform, 0.88f, 0.88f, 0.34f, 0.40f);
            Image lotoImg = lotoGo.AddComponent<Image>();
            lotoImg.color = new Color(0.96f, 0.82f, 0.10f, 1f);
            lotoImg.raycastTarget = false;
            Text lotoTxt = CreateText("L", lotoGo.transform, "LOTO", 8, FontStyle.Bold, Color.black, TextAnchor.MiddleCenter);
            lotoTxt.raycastTarget = false;
            lotoGo.SetActive(false);

            // LOC/REM tag (bottom-right)
            GameObject modeGo = CreateRect("ModeTag", go.transform, 0.84f, 0.14f, 0.36f, 0.32f);
            Image modeBg = modeGo.AddComponent<Image>();
            modeBg.color = new Color(0.10f, 0.14f, 0.20f, 0.90f);
            modeBg.raycastTarget = false;
            Text modeTxt = CreateText("M", modeGo.transform, string.Empty, 8, FontStyle.Bold, new Color(0.6f, 0.9f, 1f, 1f), TextAnchor.MiddleCenter);
            modeTxt.raycastTarget = false;

            _switchBindings.Add(new SwitchBinding
            {
                DeviceId = deviceId,
                BoxImage = img,
                StateText = stateTxt,
                LotoBadge = lotoGo,
                ModeTag = modeTxt
            });
        }

        private void AddTransformerSymbol(string xfmrId, float cx, float cy)
        {
            GameObject go = CreateRect($"Xfmr_{xfmrId}", diagramContainer, cx, cy, 0.13f, 0.11f);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.14f, 0.20f, 0.90f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => SelectTarget(xfmrId));

            GameObject priGo = CreateRect("PriRing", go.transform, 0.50f, 0.65f, 0.44f, 0.44f);
            Image priImg = priGo.AddComponent<Image>();
            priImg.color = NormalXfmrColor;
            priImg.raycastTarget = false;

            GameObject secGo = CreateRect("SecRing", go.transform, 0.50f, 0.35f, 0.44f, 0.44f);
            Image secImg = secGo.AddComponent<Image>();
            secImg.color = NormalXfmrColor;
            secImg.raycastTarget = false;

            Text lbl = CreateText("Lbl", go.transform, xfmrId, 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            lbl.raycastTarget = false;

            _xfmrBindings.Add(new TransformerBinding
            {
                TransformerId = xfmrId,
                PrimaryRing = priImg,
                SecondaryRing = secImg,
                Label = lbl
            });
        }

        private void RefreshAll()
        {
            if (substationController == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;

            for (int i = 0; i < _busBindings.Count; i++)
            {
                BusBinding b = _busBindings[i];
                if (!engine.TryGetNode(b.NodeId, out BusNode node))
                {
                    continue;
                }

                Color c = ResolveNodeColor(node, engine);
                for (int s = 0; s < b.Segments.Count; s++)
                {
                    if (b.Segments[s] != null)
                    {
                        b.Segments[s].color = c;
                    }
                }
            }

            for (int i = 0; i < _switchBindings.Count; i++)
            {
                SwitchBinding sb = _switchBindings[i];
                if (!engine.TryGetSwitch(sb.DeviceId, out SwitchDevice sw))
                {
                    continue;
                }

                if (sb.BoxImage != null)
                {
                    sb.BoxImage.color = sw.IsClosed ? SwitchClosedColor : SwitchOpenColor;
                }

                if (sb.StateText != null)
                {
                    string st = LocalizationManager.Get(sw.IsClosed ? "state.cls_short" : "state.opn_short");
                    sb.StateText.text = $"{sw.Id}\n{st}";
                }

                if (sb.LotoBadge != null)
                {
                    sb.LotoBadge.SetActive(sw.IsLockedOut);
                }

                if (sb.ModeTag != null)
                {
                    sb.ModeTag.transform.parent.gameObject.SetActive(sw.SupportsRemoteControl);
                    if (sw.SupportsRemoteControl)
                    {
                        sb.ModeTag.text = sw.ControlMode == ControlMode.Remote ? "REM" : "LOC";
                    }
                }
            }

            for (int i = 0; i < _xfmrBindings.Count; i++)
            {
                TransformerBinding tb = _xfmrBindings[i];
                if (!engine.TryGetTransformer(tb.TransformerId, out TransformerDevice xfmr))
                {
                    continue;
                }

                Color ringColor = (xfmr.IsOverloaded || xfmr.IsThermalWarning) ? OverloadColor : NormalXfmrColor;
                if (tb.PrimaryRing != null) tb.PrimaryRing.color = ringColor;
                if (tb.SecondaryRing != null) tb.SecondaryRing.color = ringColor;
                if (tb.Label != null)
                {
                    tb.Label.text = $"{xfmr.Id}\n{xfmr.LoadingPercent:F0}% | T{xfmr.TapPosition:+0;-0;0}";
                }
            }

            RefreshInspector();
        }

        private void RefreshInspector()
        {
            if (substationController == null || inspectorTitleText == null || inspectorBodyText == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;
            if (string.IsNullOrEmpty(_selectedTargetId))
            {
                inspectorTitleText.text = LocalizationManager.Get("sld.inspector.title");
                inspectorBodyText.text = LocalizationManager.Get("sld.inspector.empty");
                return;
            }

            if (engine.TryGetTransformer(_selectedTargetId, out TransformerDevice xfmr))
            {
                string enStr = LocalizationManager.Get(xfmr.IsEnergized ? "state.yes" : "state.no");
                inspectorTitleText.text = LocalizationManager.Format("sld.inspector.xfmr", xfmr.Id);
                inspectorBodyText.text =
                    $"Energized: {enStr}   |   OLTC Tap: {xfmr.TapPosition:+0;-0;0}\n" +
                    $"Power: {xfmr.ActivePowerMw:F2} MW  /  {xfmr.ReactivePowerMvar:F2} Mvar\n" +
                    $"Loading: {xfmr.LoadingMva:F2} MVA ({xfmr.LoadingPercent:F1}%){(xfmr.IsOverloaded ? " [OVERLOAD]" : string.Empty)}\n" +
                    $"HV Current: {xfmr.PrimaryCurrentAmps:F1} A   |   LV Current: {xfmr.SecondaryCurrentAmps:F1} A\n" +
                    $"Circulating Current (I_circ): {xfmr.CirculatingCurrentAmps:F1} A\n" +
                    $"Top-Oil Temp: {xfmr.TopOilTemperatureC:F1} °C   |   Hot-Spot: {xfmr.HotSpotTemperatureC:F1} °C\n\n" +
                    $"Nameplate:\n{xfmr.Nameplate.ToSummaryString()}";
                return;
            }

            if (engine.TryGetSwitch(_selectedTargetId, out SwitchDevice sw))
            {
                PhasorReading p = sw.CurrentPhasor;
                string pfTag = p.IsLeading ? "LEAD" : "LAG";
                string modeStr = sw.SupportsRemoteControl ? sw.ControlMode.ToString() : "Manual Local";

                inspectorTitleText.text = $"SWITCHGEAR — {sw.Id}";
                inspectorBodyText.text =
                    $"State: {sw.State}   |   LOTO: {(sw.IsLockedOut ? "LOCKED OUT" : "Clear")}\n" +
                    $"Control Mode: {modeStr}\n" +
                    $"Current: {sw.CurrentAmps:F1} A   |   PF: {sw.PowerFactor:F2} {pfTag}\n" +
                    $"Temperature: {sw.TemperatureC:F1} °C{(sw.HasLooseClampFault ? " [LOOSE CLAMP FAULT]" : string.Empty)}\n" +
                    $"Current Phasors (A/B/C): {p.PhaseAAngleDeg:F1}° / {p.PhaseBAngleDeg:F1}° / {p.PhaseCAngleDeg:F1}°\n\n" +
                    $"Nameplate:\n{sw.Nameplate.ToSummaryString()}";
                return;
            }

            if (engine.TryGetNode(_selectedTargetId, out BusNode node))
            {
                PhasorReading vp = node.VoltagePhasor;
                inspectorTitleText.text = $"BUS / NODE — {node.Id}";
                inspectorBodyText.text =
                    $"Name: {node.DisplayName}\n" +
                    $"State: {(node.IsDc ? (node.VoltageKv > 0 ? "125 V DC LIVE" : "DC OFF") : node.State.ToString())}\n" +
                    $"Voltage: {node.VoltageKv:F3} kV ({node.VoltagePu:F3} pu)\n" +
                    $"Bus Current: {node.BusCurrentAmps:F1} A   |   Temp: {node.TemperatureC:F1} °C\n" +
                    $"Load: {node.ActivePowerMw:F2} MW  /  {node.ReactivePowerMvar:F2} Mvar\n" +
                    $"Voltage Phasors (Dyn1 A/B/C): {vp.PhaseAAngleDeg:F1}° / {vp.PhaseBAngleDeg:F1}° / {vp.PhaseCAngleDeg:F1}°";
            }
        }

        private static Color ResolveNodeColor(BusNode node, SubstationEngine engine)
        {
            if (node.IsDc)
            {
                return engine.IsDcControlPowerAvailable ? ColorDcLive : ColorDeEnergized;
            }

            switch (node.State)
            {
                case EnergizationState.Energized69kV:
                    return Color69kV;
                case EnergizationState.Energized13kV:
                    return Color13kV;
                case EnergizationState.Grounded:
                    return ColorGrounded;
                case EnergizationState.DeEnergized:
                default:
                    return ColorDeEnergized;
            }
        }

        private static GameObject CreateRect(string name, Transform parent, float cx, float cy, float w, float h)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(cx - (w * 0.5f), cy - (h * 0.5f));
            rt.anchorMax = new Vector2(cx + (w * 0.5f), cy + (h * 0.5f));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private Text CreateText(string name, Transform parent, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.AddComponent<Text>();
            t.font = _uiFont;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
