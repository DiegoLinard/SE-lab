using System;
using SELab.Player;
using SELab.Sim;
using SELab.World;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// Clamp Meter &amp; 3-Phase Phasor Probe HUD: draws a live 3-phase 60 Hz waveform plot,
    /// polar phasor diagram (with solid V and dashed I vectors), and digital RMS/PF/angle readouts.
    /// </summary>
    public sealed class PhasorProbeHUD : MonoBehaviour
    {
        private const int WaveWidth = 256;
        private const int WaveHeight = 120;
        private const int PolarSize = 180;
        private const float RaycastRange = 6.0f;

        private static readonly Color32 BgColor = new Color32(14, 19, 27, 255);
        private static readonly Color32 GridColor = new Color32(34, 46, 62, 255);
        private static readonly Color32 AxisColor = new Color32(62, 82, 108, 255);
        private static readonly Color32 PhaseAColor = new Color32(245, 72, 66, 255);
        private static readonly Color32 PhaseBColor = new Color32(248, 208, 52, 255);
        private static readonly Color32 PhaseCColor = new Color32(56, 214, 248, 255);
        private static readonly Color32 CurrentDimA = new Color32(255, 145, 138, 255);
        private static readonly Color32 CurrentDimB = new Color32(255, 232, 132, 255);
        private static readonly Color32 CurrentDimC = new Color32(142, 236, 255, 255);

        private enum ProbeTargetKind
        {
            None = 0,
            BusNode = 1,
            SwitchDevice = 2,
            Transformer = 3
        }

        [SerializeField] private SubstationController substationController;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private Camera targetCamera;

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerText;
        [SerializeField] private RawImage waveformImage;
        [SerializeField] private RawImage phasorImage;
        [SerializeField] private Text readoutText;

        private Texture2D _waveTexture;
        private Texture2D _polarTexture;
        private Color32[] _waveBuffer;
        private Color32[] _polarBuffer;

        private ProbeTargetKind _hoveredKind;
        private string _hoveredId = string.Empty;
        private bool _isPinned;
        private ProbeTargetKind _pinnedKind;
        private string _pinnedId = string.Empty;
        private float _redrawTimer;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (playerInteractor == null) playerInteractor = FindFirstObjectByType<PlayerInteractor>();
            if (targetCamera == null) targetCamera = Camera.main;

            _waveTexture = new Texture2D(WaveWidth, WaveHeight, TextureFormat.RGBA32, false);
            _waveTexture.wrapMode = TextureWrapMode.Clamp;
            _waveBuffer = new Color32[WaveWidth * WaveHeight];

            _polarTexture = new Texture2D(PolarSize, PolarSize, TextureFormat.RGBA32, false);
            _polarTexture.wrapMode = TextureWrapMode.Clamp;
            _polarBuffer = new Color32[PolarSize * PolarSize];
        }

        private void OnEnable()
        {
            if (toolManager != null) toolManager.OnToolChanged += HandleToolChanged;
            if (focusCameraController != null) focusCameraController.OnFocusModeChanged += HandleFocusChanged;
            if (playerInteractor != null) playerInteractor.OnPhasorProbePinToggled += HandlePinToggled;
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnStationReset += HandleGridUpdated;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            if (toolManager != null) toolManager.OnToolChanged -= HandleToolChanged;
            if (focusCameraController != null) focusCameraController.OnFocusModeChanged -= HandleFocusChanged;
            if (playerInteractor != null) playerInteractor.OnPhasorProbePinToggled -= HandlePinToggled;
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnStationReset -= HandleGridUpdated;
            }
        }

        private void Start()
        {
            if (waveformImage != null) waveformImage.texture = _waveTexture;
            if (phasorImage != null) phasorImage.texture = _polarTexture;
            RefreshVisibility();
        }

        private void OnDestroy()
        {
            if (_waveTexture != null) Destroy(_waveTexture);
            if (_polarTexture != null) Destroy(_polarTexture);
        }

        private void Update()
        {
            if (panelRoot == null || !panelRoot.activeSelf || targetCamera == null || substationController == null)
            {
                return;
            }

            UpdateHoveredTarget();

            _redrawTimer += Time.deltaTime;
            if (_redrawTimer >= 0.12f)
            {
                _redrawTimer = 0f;
                RefreshProbeDisplay();
            }
        }

        public void Configure(
            SubstationController controller,
            ToolManager tools,
            FocusCameraController focusController,
            PlayerInteractor interactor,
            Camera cam,
            GameObject root,
            Text header,
            RawImage waveImg,
            RawImage polarImg,
            Text readout)
        {
            substationController = controller;
            toolManager = tools;
            focusCameraController = focusController;
            playerInteractor = interactor;
            targetCamera = cam;
            panelRoot = root;
            headerText = header;
            waveformImage = waveImg;
            phasorImage = polarImg;
            readoutText = readout;
        }

        private void HandleToolChanged(ToolType tool)
        {
            if (tool != ToolType.PhasorProbe)
            {
                _isPinned = false;
            }

            RefreshVisibility();
        }

        private void HandleFocusChanged(bool isFocused)
        {
            RefreshVisibility();
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                RefreshProbeDisplay();
            }
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                RefreshProbeDisplay();
            }
        }

        private void HandlePinToggled()
        {
            if (_isPinned)
            {
                _isPinned = false;
            }
            else if (_hoveredKind != ProbeTargetKind.None)
            {
                _isPinned = true;
                _pinnedKind = _hoveredKind;
                _pinnedId = _hoveredId;
            }

            RefreshProbeDisplay();
        }

        private void RefreshVisibility()
        {
            if (panelRoot == null)
            {
                return;
            }

            bool isProbe = toolManager != null && toolManager.ActiveTool == ToolType.PhasorProbe;
            bool isFocused = focusCameraController != null && focusCameraController.IsFocused;
            panelRoot.SetActive(isProbe && !isFocused);

            if (panelRoot.activeSelf)
            {
                RefreshProbeDisplay();
            }
        }

        private void UpdateHoveredTarget()
        {
            Ray ray = targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            ProbeTargetKind nextKind = ProbeTargetKind.None;
            string nextId = string.Empty;

            if (Physics.Raycast(ray, out RaycastHit hit, RaycastRange, ~0, QueryTriggerInteraction.Ignore))
            {
                ConductorBus3D bus = hit.collider.GetComponentInParent<ConductorBus3D>();
                SwitchEquipment3D sw = hit.collider.GetComponentInParent<SwitchEquipment3D>();
                Transformer3D xfmr = hit.collider.GetComponentInParent<Transformer3D>();

                if (bus != null && !string.IsNullOrEmpty(bus.NodeId))
                {
                    nextKind = ProbeTargetKind.BusNode;
                    nextId = bus.NodeId;
                }
                else if (sw != null && !string.IsNullOrEmpty(sw.DeviceId))
                {
                    nextKind = ProbeTargetKind.SwitchDevice;
                    nextId = sw.DeviceId;
                }
                else if (xfmr != null && !string.IsNullOrEmpty(xfmr.TransformerId))
                {
                    nextKind = ProbeTargetKind.Transformer;
                    nextId = xfmr.TransformerId;
                }
            }

            if (nextKind != _hoveredKind || !string.Equals(nextId, _hoveredId, StringComparison.Ordinal))
            {
                _hoveredKind = nextKind;
                _hoveredId = nextId;
                if (!_isPinned)
                {
                    RefreshProbeDisplay();
                }
            }
        }

        private void RefreshProbeDisplay()
        {
            if (substationController == null)
            {
                return;
            }

            ProbeTargetKind kind = _isPinned ? _pinnedKind : _hoveredKind;
            string targetId = _isPinned ? _pinnedId : _hoveredId;

            if (headerText != null)
            {
                string modeTag = LocalizationManager.Get(_isPinned ? "phasor.pinned" : "phasor.live");
                headerText.text = LocalizationManager.Format("phasor.header", modeTag);
            }

            PhasorReading vPhasor = PhasorReading.Zero();
            PhasorReading iPhasor = PhasorReading.Zero();
            double voltagePu = 0.0;
            double voltageKv = 0.0;
            double currentAmps = 0.0;
            bool isEnergized = false;

            SubstationEngine engine = substationController.Engine;

            if (kind == ProbeTargetKind.BusNode && engine.TryGetNode(targetId, out BusNode node))
            {
                vPhasor = node.VoltagePhasor;
                voltagePu = node.VoltagePu;
                voltageKv = node.VoltageKv;
                currentAmps = node.BusCurrentAmps;
                isEnergized = node.State == EnergizationState.Energized69kV || node.State == EnergizationState.Energized13kV;
                iPhasor = currentAmps > 1e-3
                    ? PhasorReading.FromPhaseA(currentAmps, vPhasor.PhaseAAngleDeg, 1.0, false)
                    : PhasorReading.Zero();
            }
            else if (kind == ProbeTargetKind.SwitchDevice && engine.TryGetSwitch(targetId, out SwitchDevice sw))
            {
                BusNode fromNode = engine.GetNode(sw.FromNodeId);
                BusNode toNode = engine.GetNode(sw.ToNodeId);
                BusNode liveNode = (fromNode.State == EnergizationState.Energized69kV || fromNode.State == EnergizationState.Energized13kV)
                    ? fromNode
                    : toNode;

                vPhasor = liveNode.VoltagePhasor;
                voltagePu = liveNode.VoltagePu;
                voltageKv = liveNode.VoltageKv;
                currentAmps = sw.CurrentAmps;
                iPhasor = sw.CurrentPhasor;
                isEnergized = liveNode.State == EnergizationState.Energized69kV || liveNode.State == EnergizationState.Energized13kV;
            }
            else if (kind == ProbeTargetKind.Transformer && engine.TryGetTransformer(targetId, out TransformerDevice xfmr))
            {
                BusNode secNode = engine.GetNode(xfmr.SecondaryNodeId);
                vPhasor = secNode.VoltagePhasor;
                voltagePu = secNode.VoltagePu;
                voltageKv = secNode.VoltageKv;
                currentAmps = xfmr.SecondaryCurrentAmps;
                isEnergized = xfmr.IsEnergized;

                double s = xfmr.LoadingMva;
                double pf = s > 1e-6 ? Math.Max(0.0, Math.Min(1.0, xfmr.ActivePowerMw / s)) : 1.0;
                bool leading = xfmr.ReactivePowerMvar < 0.0;
                double phiDeg = Math.Acos(pf) * (180.0 / Math.PI);
                double iAngle = leading ? (vPhasor.PhaseAAngleDeg + phiDeg) : (vPhasor.PhaseAAngleDeg - phiDeg);
                iPhasor = currentAmps > 1e-3 ? PhasorReading.FromPhaseA(currentAmps, iAngle, pf, leading) : PhasorReading.Zero();
            }

            if (readoutText != null)
            {
                if (kind == ProbeTargetKind.None)
                {
                    readoutText.text = LocalizationManager.Get("phasor.target_empty");
                }
                else
                {
                    string pfStr = currentAmps > 0.1
                        ? $"{iPhasor.PowerFactor:F2} {LocalizationManager.Get(iPhasor.IsLeading ? "phasor.lead" : "phasor.lag")}"
                        : "--";
                    string iaStr = currentAmps > 0.1 ? $"{iPhasor.PhaseAAngleDeg:F1}°" : "--";
                    string vaStr = isEnergized ? $"{vPhasor.PhaseAAngleDeg:F1}°" : "--";
                    string freqStr = isEnergized ? "60.00 Hz" : "0.00 Hz";

                    readoutText.text = LocalizationManager.Format("phasor.readout",
                        targetId, freqStr, voltageKv.ToString("F3"), voltagePu.ToString("F3"),
                        currentAmps.ToString("F1"), pfStr, vaStr, iaStr);
                }
            }

            DrawWaveformTexture(isEnergized, voltagePu, vPhasor);
            DrawPolarPhasorTexture(isEnergized, voltagePu, vPhasor, iPhasor, currentAmps > 0.1);
        }

        private void DrawWaveformTexture(bool isEnergized, double voltagePu, PhasorReading vPhasor)
        {
            if (_waveTexture == null)
            {
                return;
            }

            Array.Fill(_waveBuffer, BgColor);

            // Gridlines
            for (int x = 0; x < WaveWidth; x += 32)
            {
                DrawLine(_waveBuffer, WaveWidth, WaveHeight, x, 0, x, WaveHeight - 1, GridColor);
            }
            for (int y = 0; y < WaveHeight; y += 24)
            {
                DrawLine(_waveBuffer, WaveWidth, WaveHeight, 0, y, WaveWidth - 1, y, GridColor);
            }
            DrawLine(_waveBuffer, WaveWidth, WaveHeight, 0, WaveHeight / 2, WaveWidth - 1, WaveHeight / 2, AxisColor);

            float amp = isEnergized ? Mathf.Clamp((float)voltagePu * (WaveHeight * 0.36f), 4f, WaveHeight * 0.44f) : 0f;
            float vaRad = (float)(vPhasor.PhaseAAngleDeg * Mathf.Deg2Rad);
            float vbRad = (float)(vPhasor.PhaseBAngleDeg * Mathf.Deg2Rad);
            float vcRad = (float)(vPhasor.PhaseCAngleDeg * Mathf.Deg2Rad);
            float midY = WaveHeight * 0.5f;

            int prevAx = 0, prevAy = Mathf.RoundToInt(midY);
            int prevBx = 0, prevBy = Mathf.RoundToInt(midY);
            int prevCx = 0, prevCy = Mathf.RoundToInt(midY);

            for (int x = 0; x < WaveWidth; x++)
            {
                float theta = (x / (float)(WaveWidth - 1)) * (2f * Mathf.PI * 2f); // 2 cycles of 60 Hz
                int ay = Mathf.RoundToInt(midY + (amp * Mathf.Sin(theta + vaRad)));
                int by = Mathf.RoundToInt(midY + (amp * Mathf.Sin(theta + vbRad)));
                int cy = Mathf.RoundToInt(midY + (amp * Mathf.Sin(theta + vcRad)));

                if (x > 0)
                {
                    DrawLine(_waveBuffer, WaveWidth, WaveHeight, prevAx, prevAy, x, ay, PhaseAColor);
                    DrawLine(_waveBuffer, WaveWidth, WaveHeight, prevBx, prevBy, x, by, PhaseBColor);
                    DrawLine(_waveBuffer, WaveWidth, WaveHeight, prevCx, prevCy, x, cy, PhaseCColor);
                }

                prevAx = prevBx = prevCx = x;
                prevAy = ay;
                prevBy = by;
                prevCy = cy;
            }

            _waveTexture.SetPixels32(_waveBuffer);
            _waveTexture.Apply();
        }

        private void DrawPolarPhasorTexture(
            bool isEnergized,
            double voltagePu,
            PhasorReading vPhasor,
            PhasorReading iPhasor,
            bool hasCurrent)
        {
            if (_polarTexture == null)
            {
                return;
            }

            Array.Fill(_polarBuffer, BgColor);

            int cx = PolarSize / 2;
            int cy = PolarSize / 2;
            int maxR = (PolarSize / 2) - 10;

            DrawLine(_polarBuffer, PolarSize, PolarSize, 6, cy, PolarSize - 7, cy, AxisColor);
            DrawLine(_polarBuffer, PolarSize, PolarSize, cx, 6, cx, PolarSize - 7, AxisColor);
            DrawCircle(_polarBuffer, PolarSize, PolarSize, cx, cy, maxR, GridColor);
            DrawCircle(_polarBuffer, PolarSize, PolarSize, cx, cy, maxR / 2, GridColor);

            if (isEnergized)
            {
                float vR = Mathf.Clamp((float)voltagePu * maxR * 0.85f, 16f, maxR);
                DrawPhasorArrow(cx, cy, vR, (float)vPhasor.PhaseAAngleDeg, PhaseAColor, dashed: false);
                DrawPhasorArrow(cx, cy, vR, (float)vPhasor.PhaseBAngleDeg, PhaseBColor, dashed: false);
                DrawPhasorArrow(cx, cy, vR, (float)vPhasor.PhaseCAngleDeg, PhaseCColor, dashed: false);

                if (hasCurrent)
                {
                    float iR = maxR * 0.62f;
                    DrawPhasorArrow(cx, cy, iR, (float)iPhasor.PhaseAAngleDeg, CurrentDimA, dashed: true);
                    DrawPhasorArrow(cx, cy, iR, (float)iPhasor.PhaseBAngleDeg, CurrentDimB, dashed: true);
                    DrawPhasorArrow(cx, cy, iR, (float)iPhasor.PhaseCAngleDeg, CurrentDimC, dashed: true);
                }
            }

            _polarTexture.SetPixels32(_polarBuffer);
            _polarTexture.Apply();
        }

        private void DrawPhasorArrow(int cx, int cy, float radius, float angleDeg, Color32 color, bool dashed)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            int ex = cx + Mathf.RoundToInt(radius * Mathf.Cos(rad));
            int ey = cy + Mathf.RoundToInt(radius * Mathf.Sin(rad));

            if (dashed)
            {
                DrawDashedLine(_polarBuffer, PolarSize, PolarSize, cx, cy, ex, ey, color);
            }
            else
            {
                DrawLine(_polarBuffer, PolarSize, PolarSize, cx, cy, ex, ey, color);
            }

            // Arrowhead
            float headLen = 7f;
            float leftRad = (angleDeg + 150f) * Mathf.Deg2Rad;
            float rightRad = (angleDeg - 150f) * Mathf.Deg2Rad;
            DrawLine(_polarBuffer, PolarSize, PolarSize, ex, ey,
                ex + Mathf.RoundToInt(headLen * Mathf.Cos(leftRad)),
                ey + Mathf.RoundToInt(headLen * Mathf.Sin(leftRad)), color);
            DrawLine(_polarBuffer, PolarSize, PolarSize, ex, ey,
                ex + Mathf.RoundToInt(headLen * Mathf.Cos(rightRad)),
                ey + Mathf.RoundToInt(headLen * Mathf.Sin(rightRad)), color);
        }

        private static void DrawCircle(Color32[] buf, int w, int h, int cx, int cy, int r, Color32 color)
        {
            int steps = 120;
            for (int i = 0; i < steps; i++)
            {
                float a = (i / (float)steps) * 2f * Mathf.PI;
                int x = cx + Mathf.RoundToInt(r * Mathf.Cos(a));
                int y = cy + Mathf.RoundToInt(r * Mathf.Sin(a));
                SetPixel(buf, w, h, x, y, color);
            }
        }

        private static void DrawLine(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                SetPixel(buf, w, h, x0, y0, color);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private static void DrawDashedLine(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int step = 0;

            while (true)
            {
                if ((step / 4) % 2 == 0)
                {
                    SetPixel(buf, w, h, x0, y0, color);
                }
                step++;
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private static void SetPixel(Color32[] buf, int w, int h, int x, int y, Color32 color)
        {
            if (x >= 0 && x < w && y >= 0 && y < h)
            {
                buf[(y * w) + x] = color;
            }
        }
    }
}
