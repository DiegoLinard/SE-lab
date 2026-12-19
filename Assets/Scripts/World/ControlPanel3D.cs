using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using SELab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.World
{
    /// <summary>
    /// Control House SCADA/Mimic panel. Enters Focus Mode on interact and supports Slice 1
    /// as well as Slice 2's three dedicated panels (Bay 1 &amp; Bus A, Bay 2 &amp; Bus B, Station Tie &amp; 125V DC).
    /// </summary>
    public sealed class ControlPanel3D : MonoBehaviour, IInteractable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color HighlightEmission = new Color(0.20f, 0.35f, 0.50f, 1f);
        private static readonly Color ClosedColor = new Color(0.90f, 0.20f, 0.18f, 1f);
        private static readonly Color OpenColor = new Color(0.16f, 0.78f, 0.32f, 1f);
        private static readonly Color InterlockOnColor = new Color(0.16f, 0.55f, 0.28f, 1f);
        private static readonly Color InterlockOffColor = new Color(0.80f, 0.24f, 0.16f, 1f);
        private static readonly Color BannerOkColor = new Color(0.12f, 0.38f, 0.20f, 1f);
        private static readonly Color BannerWarnColor = new Color(0.72f, 0.40f, 0.08f, 1f);
        private static readonly Color BannerAlarmColor = new Color(0.76f, 0.14f, 0.12f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private Transform focusAnchor;
        [SerializeField] private Canvas worldCanvas;
        [SerializeField] private Renderer[] highlightRenderers;
        [SerializeField] private ControlPanelMode panelMode = ControlPanelMode.Slice1SingleBay;
        [SerializeField] private string panelDisplayName = "Control Panel";

        [Header("Telemetry UI")]
        [SerializeField] private Text telemetryText;
        [SerializeField] private Text oltcTapText;

        [Header("Slice 1 Breaker Status UI")]
        [SerializeField] private Image lamp52L1;
        [SerializeField] private Text status52L1;
        [SerializeField] private Image lamp52T1;
        [SerializeField] private Text status52T1;
        [SerializeField] private Image lamp52F1;
        [SerializeField] private Text status52F1;

        [Header("Slice 1 Interactive Buttons")]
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

        [Header("Slice 2 Panel Configuration")]
        [SerializeField] private string targetBusNodeId;
        [SerializeField] private string targetTransformerId;
        [SerializeField] private string[] rowSwitchIds;
        [SerializeField] private Image[] rowLamps;
        [SerializeField] private Text[] rowStatuses;
        [SerializeField] private Button[] rowCloseButtons;
        [SerializeField] private Button[] rowTripButtons;
        [SerializeField] private Button[] rowModeButtons;
        [SerializeField] private Text[] rowModeButtonTexts;
        [SerializeField] private Image warningBannerImage;
        [SerializeField] private Text warningBannerText;
        [SerializeField] private Button btnResetStation;

        [Header("Slice 2 Panel 4 (Protection & Annunciator)")]
        [SerializeField] private Image[] annunciatorTileImages;
        [SerializeField] private Text[] annunciatorTileTexts;
        [SerializeField] private Text synchrocheckText;
        [SerializeField] private Button btnAckAlarms;
        [SerializeField] private Button btnResetTargets;
        [SerializeField] private Button btnInject50F2;
        [SerializeField] private Button btnInject87Tr1;
        [SerializeField] private Button btnClearFaults;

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
                substationController.OnAlarmsUpdated += HandleAlarmsUpdated;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnInterlocksChanged -= HandleInterlocksChanged;
                substationController.OnStationReset -= HandleGridUpdated;
                substationController.OnAlarmsUpdated -= HandleAlarmsUpdated;
            }
        }

        private void Update()
        {
            if (panelMode != ControlPanelMode.ProtectionAndAnnunciator || substationController == null)
            {
                return;
            }

            UpdateAnnunciatorTiles(substationController.Engine.Annunciator);
        }

        private void Start()
        {
            if (substationController != null)
            {
                substationController.RegisterEquipmentTransform(gameObject.name, transform);
            }

            if (worldCanvas != null && worldCanvas.worldCamera == null)
            {
                worldCanvas.worldCamera = Camera.main;
            }

            PrepareHighlightMaterials();
            WireButtons();
            RefreshDisplay();
        }

        /// <summary>
        /// Slice 1 single-panel configuration (kept intact for GreyboxSubstationBuilder compatibility).
        /// </summary>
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
            panelMode = ControlPanelMode.Slice1SingleBay;
            panelDisplayName = "Control Panel";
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

        public void ConfigureBayPanel(
            SubstationController controller,
            FocusCameraController focusController,
            Transform anchor,
            Canvas canvas,
            Renderer[] highlights,
            ControlPanelMode mode,
            string displayName,
            string busNodeId,
            string xfmrId,
            Text telemetry,
            Text tapText,
            string[] switchIds,
            Image[] lamps,
            Text[] statuses,
            Button[] closeBtns,
            Button[] tripBtns,
            Button tapUp,
            Button tapDown,
            Button[] modeBtns = null,
            Text[] modeBtnTexts = null)
        {
            panelMode = mode;
            panelDisplayName = displayName;
            substationController = controller;
            focusCameraController = focusController;
            focusAnchor = anchor;
            worldCanvas = canvas;
            highlightRenderers = highlights;
            targetBusNodeId = busNodeId;
            targetTransformerId = xfmrId;
            telemetryText = telemetry;
            oltcTapText = tapText;
            rowSwitchIds = switchIds;
            rowLamps = lamps;
            rowStatuses = statuses;
            rowCloseButtons = closeBtns;
            rowTripButtons = tripBtns;
            rowModeButtons = modeBtns;
            rowModeButtonTexts = modeBtnTexts;
            btnTapUp = tapUp;
            btnTapDown = tapDown;
        }

        public void ConfigureStationTiePanel(
            SubstationController controller,
            FocusCameraController focusController,
            Transform anchor,
            Canvas canvas,
            Renderer[] highlights,
            string displayName,
            Text telemetry,
            Image warningImg,
            Text warningTxt,
            string[] switchIds,
            Image[] lamps,
            Text[] statuses,
            Button[] closeBtns,
            Button[] tripBtns,
            Button interlocksBtn,
            Text interlocksTxt,
            Image interlocksImg,
            Button resetBtn,
            Button[] modeBtns = null,
            Text[] modeBtnTexts = null)
        {
            panelMode = ControlPanelMode.StationTieAndDc;
            panelDisplayName = displayName;
            substationController = controller;
            focusCameraController = focusController;
            focusAnchor = anchor;
            worldCanvas = canvas;
            highlightRenderers = highlights;
            telemetryText = telemetry;
            warningBannerImage = warningImg;
            warningBannerText = warningTxt;
            rowSwitchIds = switchIds;
            rowLamps = lamps;
            rowStatuses = statuses;
            rowCloseButtons = closeBtns;
            rowTripButtons = tripBtns;
            rowModeButtons = modeBtns;
            rowModeButtonTexts = modeBtnTexts;
            btnInterlocksToggle = interlocksBtn;
            interlocksButtonText = interlocksTxt;
            interlocksButtonImage = interlocksImg;
            btnResetStation = resetBtn;
        }

        public void ConfigureProtectionPanel(
            SubstationController controller,
            FocusCameraController focusController,
            Transform anchor,
            Canvas canvas,
            Renderer[] highlights,
            string displayName,
            Text syncText,
            Image[] tileImages,
            Text[] tileTexts,
            Button ackBtn,
            Button resetTargetsBtn,
            Button inject50Btn,
            Button inject87Btn,
            Button clearFaultsBtn)
        {
            panelMode = ControlPanelMode.ProtectionAndAnnunciator;
            panelDisplayName = displayName;
            substationController = controller;
            focusCameraController = focusController;
            focusAnchor = anchor;
            worldCanvas = canvas;
            highlightRenderers = highlights;
            synchrocheckText = syncText;
            annunciatorTileImages = tileImages;
            annunciatorTileTexts = tileTexts;
            btnAckAlarms = ackBtn;
            btnResetTargets = resetTargetsBtn;
            btnInject50F2 = inject50Btn;
            btnInject87Tr1 = inject87Btn;
            btnClearFaults = clearFaultsBtn;
        }

        public string GetInteractionPrompt(ToolType activeTool)
        {
            return LocalizationManager.Format("prompt.panel_focus", GetLocalizedPanelDisplayName());
        }

        private string GetLocalizedPanelDisplayName()
        {
            switch (panelMode)
            {
                case ControlPanelMode.Bay1BusA:
                    return LocalizationManager.Get("panel.name.bay1", panelDisplayName);
                case ControlPanelMode.Bay2BusB:
                    return LocalizationManager.Get("panel.name.bay2", panelDisplayName);
                case ControlPanelMode.StationTieAndDc:
                    return LocalizationManager.Get("panel.name.tie_dc", panelDisplayName);
                case ControlPanelMode.ProtectionAndAnnunciator:
                    return LocalizationManager.Get("panel.name.protection", panelDisplayName);
                default:
                    return LocalizationManager.Get("panel.name.default", panelDisplayName);
            }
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
            if (panelMode == ControlPanelMode.Slice1SingleBay)
            {
                BindSwitchButton(btn52L1Close, "52-L1", SwitchState.Closed);
                BindSwitchButton(btn52L1Trip, "52-L1", SwitchState.Open);
                BindSwitchButton(btn52T1Close, "52-T1", SwitchState.Closed);
                BindSwitchButton(btn52T1Trip, "52-T1", SwitchState.Open);
                BindSwitchButton(btn52F1Close, "52-F1", SwitchState.Closed);
                BindSwitchButton(btn52F1Trip, "52-F1", SwitchState.Open);
                BindTapButtons("TR-1");
                BindInterlocksButton();
                return;
            }

            if (rowSwitchIds != null)
            {
                for (int i = 0; i < rowSwitchIds.Length; i++)
                {
                    string swId = rowSwitchIds[i];
                    if (rowCloseButtons != null && i < rowCloseButtons.Length)
                    {
                        BindSwitchButton(rowCloseButtons[i], swId, SwitchState.Closed);
                    }

                    if (rowTripButtons != null && i < rowTripButtons.Length)
                    {
                        BindSwitchButton(rowTripButtons[i], swId, SwitchState.Open);
                    }

                    if (rowModeButtons != null && i < rowModeButtons.Length && rowModeButtons[i] != null)
                    {
                        Button modeBtn = rowModeButtons[i];
                        modeBtn.onClick.RemoveAllListeners();
                        modeBtn.onClick.AddListener(() => substationController?.RequestControlModeToggle(swId));
                    }
                }
            }

            if (panelMode == ControlPanelMode.Bay1BusA || panelMode == ControlPanelMode.Bay2BusB)
            {
                BindTapButtons(targetTransformerId);
            }
            else if (panelMode == ControlPanelMode.StationTieAndDc)
            {
                BindInterlocksButton();

                if (btnResetStation != null)
                {
                    btnResetStation.onClick.RemoveAllListeners();
                    btnResetStation.onClick.AddListener(() => substationController?.ResetStation());
                }
            }
            else if (panelMode == ControlPanelMode.ProtectionAndAnnunciator)
            {
                BindSimpleButton(btnAckAlarms, () => substationController?.AcknowledgeAllAlarms());
                BindSimpleButton(btnResetTargets, () => substationController?.ResetClearedAlarms());
                BindSimpleButton(btnInject50F2, () => substationController?.InjectFeederOvercurrentFault("52-F2"));
                BindSimpleButton(btnInject87Tr1, () => substationController?.InjectTransformerInternalFault("TR-1"));
                BindSimpleButton(btnClearFaults, () => substationController?.ClearInjectedFaults());
            }
        }

        private static void BindSimpleButton(Button button, System.Action action)
        {
            if (button == null || action == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action());
        }

        private void BindTapButtons(string xfmrId)
        {
            if (string.IsNullOrEmpty(xfmrId))
            {
                return;
            }

            if (btnTapUp != null)
            {
                btnTapUp.onClick.RemoveAllListeners();
                btnTapUp.onClick.AddListener(() => substationController?.StepTapUp(xfmrId));
            }

            if (btnTapDown != null)
            {
                btnTapDown.onClick.RemoveAllListeners();
                btnTapDown.onClick.AddListener(() => substationController?.StepTapDown(xfmrId));
            }
        }

        private void BindInterlocksButton()
        {
            if (btnInterlocksToggle == null)
            {
                return;
            }

            btnInterlocksToggle.onClick.RemoveAllListeners();
            btnInterlocksToggle.onClick.AddListener(() =>
            {
                if (substationController != null)
                {
                    substationController.SetInterlocksEnabled(!substationController.Engine.InterlocksEnabled);
                }
            });
        }

        private void BindSwitchButton(Button button, string deviceId, SwitchState targetState)
        {
            if (button == null || string.IsNullOrEmpty(deviceId))
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => substationController?.RequestSwitchState(deviceId, targetState, OperationOrigin.RemotePanel));
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            RefreshDisplay();
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            RefreshDisplay();
        }

        private void HandleInterlocksChanged(bool enabled)
        {
            RefreshDisplay();
        }

        private void HandleAlarmsUpdated(AlarmAnnunciator annunciator)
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

            switch (panelMode)
            {
                case ControlPanelMode.Slice1SingleBay:
                    RefreshSlice1Panel(engine);
                    break;
                case ControlPanelMode.Bay1BusA:
                case ControlPanelMode.Bay2BusB:
                    RefreshBayPanel(engine);
                    break;
                case ControlPanelMode.StationTieAndDc:
                    RefreshStationTiePanel(engine);
                    break;
                case ControlPanelMode.ProtectionAndAnnunciator:
                    RefreshProtectionPanel(engine);
                    break;
            }
        }

        private void RefreshSlice1Panel(SubstationEngine engine)
        {
            BusNode busA = engine.GetNode("BUS_A_13KV");
            TransformerDevice tr1 = engine.GetTransformer("TR-1");
            SwitchDevice sw52L1 = engine.GetSwitch("52-L1");
            SwitchDevice sw52T1 = engine.GetSwitch("52-T1");
            SwitchDevice sw52F1 = engine.GetSwitch("52-F1");

            if (telemetryText != null)
            {
                string st = LocalizationManager.TranslateEnergizationState(busA.State);
                telemetryText.text =
                    $"BUS A (13.8 kV): {busA.VoltageKv:F3} kV  ({busA.VoltagePu:F3} pu)  [{st}]\n" +
                    $"52-L1: {sw52L1.CurrentAmps:F1} A   |   52-F1: {sw52F1.CurrentAmps:F1} A\n" +
                    $"TR-1: {tr1.ActivePowerMw:F2} MW  /  {tr1.ReactivePowerMvar:F2} Mvar  ({tr1.LoadingPercent:F1}% / 10 MVA)";
            }

            UpdateTapDisplay(tr1);
            UpdateBreakerStatus(sw52L1, lamp52L1, status52L1);
            UpdateBreakerStatus(sw52T1, lamp52T1, status52T1);
            UpdateBreakerStatus(sw52F1, lamp52F1, status52F1);
            UpdateInterlocksVisual(engine.InterlocksEnabled);
        }

        private void RefreshBayPanel(SubstationEngine engine)
        {
            if (engine.TryGetNode(targetBusNodeId, out BusNode bus)
                && engine.TryGetTransformer(targetTransformerId, out TransformerDevice xfmr)
                && telemetryText != null)
            {
                string overloadTag = xfmr.IsOverloaded ? LocalizationManager.Get("prompt.overload_tag") : string.Empty;
                string st = LocalizationManager.TranslateEnergizationState(bus.State);
                string feederAId = panelMode == ControlPanelMode.Bay1BusA ? "52-F1" : "52-F2";
                string feederBId = panelMode == ControlPanelMode.Bay1BusA ? "52-F4" : "52-F3";
                string hvId = panelMode == ControlPanelMode.Bay1BusA ? "52-L1" : "52-L2";

                double hvAmps = engine.TryGetSwitch(hvId, out SwitchDevice hvSw) ? hvSw.CurrentAmps : 0.0;
                double fAAmps = engine.TryGetSwitch(feederAId, out SwitchDevice fASw) ? fASw.CurrentAmps : 0.0;
                double fBAmps = engine.TryGetSwitch(feederBId, out SwitchDevice fBSw) ? fBSw.CurrentAmps : 0.0;

                telemetryText.text =
                    $"{bus.Id}: {bus.VoltageKv:F3} kV ({bus.VoltagePu:F3} pu) [{st}]\n" +
                    $"{xfmr.Id}: {xfmr.ActivePowerMw:F2} MW / {xfmr.ReactivePowerMvar:F2} Mvar ({xfmr.LoadingPercent:F1}%){overloadTag}  |  I_circ: {xfmr.CirculatingCurrentAmps:F1} A\n" +
                    $"{hvId}: {hvAmps:F1} A   |   {feederAId}: {fAAmps:F1} A   |   {feederBId}: {fBAmps:F1} A";
            }

            if (engine.TryGetTransformer(targetTransformerId, out TransformerDevice tapXfmr))
            {
                UpdateTapDisplay(tapXfmr);
            }

            RefreshRowSwitches(engine);
        }

        private void RefreshStationTiePanel(SubstationEngine engine)
        {
            bool dcOk = engine.IsDcControlPowerAvailable;
            bool chargerOk = engine.IsBatteryChargerEnergized;
            double tieAmps = engine.TryGetSwitch("52-T", out SwitchDevice tieSw) ? tieSw.CurrentAmps : 0.0;
            string tieState = tieSw != null ? tieSw.State.ToString().ToUpperInvariant() : "OPEN";

            TransformerDevice tr1 = engine.TryGetTransformer("TR-1", out TransformerDevice t1) ? t1 : null;
            TransformerDevice tr2 = engine.TryGetTransformer("TR-2", out TransformerDevice t2) ? t2 : null;

            if (telemetryText != null)
            {
                string dcText = LocalizationManager.Get(dcOk ? "panel.dc_ok" : "panel.dc_lost");
                string chargerText = LocalizationManager.Get(chargerOk ? "panel.chg_on" : "panel.chg_off");
                string tr1Summary = tr1 != null ? $"TR-1: {tr1.LoadingPercent:F1}% (Tap {tr1.TapPosition:+0;-0;0})" : "TR-1: --";
                string tr2Summary = tr2 != null ? $"TR-2: {tr2.LoadingPercent:F1}% (Tap {tr2.TapPosition:+0;-0;0})" : "TR-2: --";

                telemetryText.text =
                    $"DC: {dcText}   |   {chargerText}\n" +
                    $"52-T: {tieState} ({tieAmps:F1} A)   |   I_circ: {engine.CirculatingCurrentAmps:F1} A\n" +
                    $"{tr1Summary}   |   {tr2Summary}";
            }

            if (warningBannerImage != null && warningBannerText != null)
            {
                bool anyOverload = (tr1 != null && tr1.IsOverloaded) || (tr2 != null && tr2.IsOverloaded);
                if (!dcOk)
                {
                    warningBannerImage.color = BannerAlarmColor;
                    warningBannerText.text = LocalizationManager.Get("panel.banner.dc_lost");
                }
                else if (anyOverload)
                {
                    warningBannerImage.color = BannerAlarmColor;
                    warningBannerText.text = LocalizationManager.Get("panel.banner.overload");
                }
                else if (engine.CirculatingCurrentAmps > 5.0)
                {
                    warningBannerImage.color = BannerWarnColor;
                    warningBannerText.text = LocalizationManager.Format("panel.banner.icirc", engine.CirculatingCurrentAmps.ToString("F1"));
                }
                else
                {
                    warningBannerImage.color = BannerOkColor;
                    warningBannerText.text = LocalizationManager.Get("panel.banner.normal");
                }
            }

            RefreshRowSwitches(engine);
            UpdateInterlocksVisual(engine.InterlocksEnabled);
        }

        private void RefreshProtectionPanel(SubstationEngine engine)
        {
            if (synchrocheckText != null)
            {
                bool inSync = engine.ProtectionRelays.EvaluateSynchrocheck(engine, out _, out double deltaPct);
                string syncStatus = LocalizationManager.Get(inSync ? "panel.sync_in" : "panel.sync_out");
                synchrocheckText.text = LocalizationManager.Format("panel.sync_line", deltaPct.ToString("F2"), syncStatus);
                synchrocheckText.color = inSync ? new Color(0.50f, 0.95f, 0.60f, 1f) : new Color(1.0f, 0.45f, 0.35f, 1f);
            }

            UpdateAnnunciatorTiles(engine.Annunciator);
        }

        private void UpdateAnnunciatorTiles(AlarmAnnunciator annunciator)
        {
            if (annunciator == null || annunciatorTileImages == null || annunciatorTileTexts == null)
            {
                return;
            }

            bool flashOn = Mathf.Sin(Time.unscaledTime * 8f) >= 0f;
            IReadOnlyList<AlarmTile> tiles = annunciator.Tiles;
            int count = Mathf.Min(tiles.Count, Mathf.Min(annunciatorTileImages.Length, annunciatorTileTexts.Length));

            for (int i = 0; i < count; i++)
            {
                AlarmTile tile = tiles[i];
                Image img = annunciatorTileImages[i];
                Text txt = annunciatorTileTexts[i];

                if (txt != null)
                {
                    txt.text = $"[{tile.AnsiCode}]\n{LocalizationManager.TranslateAlarmLabel(tile.TileId, tile.Label)}";
                }

                if (img == null)
                {
                    continue;
                }

                Color baseLit = tile.IsTripCritical
                    ? new Color(0.86f, 0.16f, 0.14f, 1f)
                    : new Color(0.92f, 0.58f, 0.10f, 1f);

                switch (tile.State)
                {
                    case AlarmState.ActiveUnacked:
                        img.color = flashOn ? baseLit : new Color(0.24f, 0.10f, 0.10f, 1f);
                        break;
                    case AlarmState.ActiveAcked:
                        img.color = baseLit;
                        break;
                    case AlarmState.Cleared:
                        img.color = new Color(0.16f, 0.38f, 0.44f, 1f);
                        break;
                    case AlarmState.Normal:
                    default:
                        img.color = new Color(0.12f, 0.15f, 0.20f, 1f);
                        break;
                }
            }
        }

        private void RefreshRowSwitches(SubstationEngine engine)
        {
            if (rowSwitchIds == null)
            {
                return;
            }

            for (int i = 0; i < rowSwitchIds.Length; i++)
            {
                if (!engine.TryGetSwitch(rowSwitchIds[i], out SwitchDevice sw))
                {
                    continue;
                }

                Image lamp = rowLamps != null && i < rowLamps.Length ? rowLamps[i] : null;
                Text status = rowStatuses != null && i < rowStatuses.Length ? rowStatuses[i] : null;
                UpdateBreakerStatus(sw, lamp, status);

                if (rowModeButtonTexts != null && i < rowModeButtonTexts.Length && rowModeButtonTexts[i] != null)
                {
                    rowModeButtonTexts[i].text = sw.SupportsRemoteControl
                        ? LocalizationManager.Get(sw.ControlMode == ControlMode.Remote ? "state.rem" : "state.loc")
                        : LocalizationManager.Get("state.man");
                }
            }
        }

        private void UpdateTapDisplay(TransformerDevice xfmr)
        {
            if (oltcTapText == null || xfmr == null)
            {
                return;
            }

            double boostPct = (xfmr.SecondaryBoostFactor - 1.0) * 100.0;
            oltcTapText.text = LocalizationManager.Format("panel.tap", xfmr.TapPosition.ToString("+0;-0;0"), boostPct.ToString("+0.00;-0.00;0.00"));
        }

        private void UpdateInterlocksVisual(bool interlocksEnabled)
        {
            if (interlocksButtonText != null)
            {
                interlocksButtonText.text = LocalizationManager.Get(interlocksEnabled ? "panel.interlocks.on" : "panel.interlocks.off");
            }

            if (interlocksButtonImage != null)
            {
                interlocksButtonImage.color = interlocksEnabled ? InterlockOnColor : InterlockOffColor;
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
                statusText.text = sw.IsLockedOut
                    ? LocalizationManager.Get("state.locked")
                    : LocalizationManager.TranslateSwitchState(sw.State);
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
