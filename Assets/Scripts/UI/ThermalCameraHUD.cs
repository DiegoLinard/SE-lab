using System;
using SELab.Player;
using SELab.Sim;
using SELab.World;
using UnityEngine;
using UnityEngine.UI;

namespace SELab.UI
{
    /// <summary>
    /// FLIR-style Thermal IR viewfinder HUD with center spot-temperature readout,
    /// Ironbow scale legend, and pulsing HOTSPOT DETECTED alert (>= 70 C).
    /// </summary>
    public sealed class ThermalCameraHUD : MonoBehaviour
    {
        private const float RaycastRange = 30f;
        private const double HotspotThresholdC = 70.0;

        [SerializeField] private SubstationController substationController;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private Camera targetCamera;

        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Text spotReadoutText;
        [SerializeField] private GameObject hotspotAlertContainer;
        [SerializeField] private Image hotspotAlertBackground;
        [SerializeField] private Text hotspotAlertText;
        [SerializeField] private RawImage ironbowScaleImage;

        private Texture2D _scaleTexture;
        private string _lastScannedId = string.Empty;
        private float _scanNotifyTimer;

        public event Action<string, double> OnThermalTargetScanned;

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (toolManager != null) toolManager.OnToolChanged += HandleToolChanged;
            if (focusCameraController != null) focusCameraController.OnFocusModeChanged += HandleFocusChanged;
        }

        private void OnDisable()
        {
            if (toolManager != null) toolManager.OnToolChanged -= HandleToolChanged;
            if (focusCameraController != null) focusCameraController.OnFocusModeChanged -= HandleFocusChanged;
        }

        private void Start()
        {
            BuildIronbowScaleTexture();
            RefreshVisibility();
        }

        private void OnDestroy()
        {
            if (_scaleTexture != null)
            {
                Destroy(_scaleTexture);
            }
        }

        private void Update()
        {
            if (hudRoot == null || !hudRoot.activeSelf || targetCamera == null || substationController == null)
            {
                return;
            }

            Ray ray = targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            string targetLabel = LocalizationManager.Get("thermal.ambient");
            string rawId = string.Empty;
            double spotTempC = ThermalModel.AmbientTemperatureC;

            if (Physics.Raycast(ray, out RaycastHit hit, RaycastRange, ~0, QueryTriggerInteraction.Ignore))
            {
                SubstationEngine engine = substationController.Engine;
                ConductorBus3D bus = hit.collider.GetComponentInParent<ConductorBus3D>();
                SwitchEquipment3D swEq = hit.collider.GetComponentInParent<SwitchEquipment3D>();
                Transformer3D xfmrEq = hit.collider.GetComponentInParent<Transformer3D>();

                if (bus != null && engine.TryGetNode(bus.NodeId, out BusNode node))
                {
                    targetLabel = node.Id;
                    rawId = node.Id;
                    spotTempC = node.TemperatureC;
                }
                else if (swEq != null && engine.TryGetSwitch(swEq.DeviceId, out SwitchDevice sw))
                {
                    targetLabel = sw.Id;
                    rawId = sw.Id;
                    spotTempC = sw.TemperatureC;
                }
                else if (xfmrEq != null && engine.TryGetTransformer(xfmrEq.TransformerId, out TransformerDevice xfmr))
                {
                    targetLabel = LocalizationManager.Format("thermal.xfmr_hotspot", xfmr.Id);
                    rawId = xfmr.Id;
                    spotTempC = xfmr.HotSpotTemperatureC;
                }
            }

            if (!string.IsNullOrEmpty(rawId))
            {
                _scanNotifyTimer += Time.deltaTime;
                if (!string.Equals(rawId, _lastScannedId, StringComparison.Ordinal) || _scanNotifyTimer >= 0.5f)
                {
                    _lastScannedId = rawId;
                    _scanNotifyTimer = 0f;
                    OnThermalTargetScanned?.Invoke(rawId, spotTempC);
                }
            }
            else
            {
                _lastScannedId = string.Empty;
            }

            if (spotReadoutText != null)
            {
                spotReadoutText.text = LocalizationManager.Format("thermal.spot", targetLabel, spotTempC.ToString("F1"));
            }

            bool isHotspot = spotTempC >= HotspotThresholdC;
            if (hotspotAlertContainer != null)
            {
                hotspotAlertContainer.SetActive(isHotspot);
                if (isHotspot)
                {
                    float pulse = 0.55f + (0.45f * Mathf.Sin(Time.time * 9f));
                    if (hotspotAlertBackground != null)
                    {
                        hotspotAlertBackground.color = new Color(0.88f, 0.22f, 0.06f, pulse);
                    }
                    if (hotspotAlertText != null)
                    {
                        hotspotAlertText.text = LocalizationManager.Format("thermal.hotspot", targetLabel, spotTempC.ToString("F1"));
                    }
                }
            }
        }

        public void Configure(
            SubstationController controller,
            ToolManager tools,
            FocusCameraController focusController,
            Camera cam,
            GameObject root,
            Text spotText,
            GameObject alertBox,
            Image alertBg,
            Text alertText,
            RawImage scaleImg)
        {
            substationController = controller;
            toolManager = tools;
            focusCameraController = focusController;
            targetCamera = cam;
            hudRoot = root;
            spotReadoutText = spotText;
            hotspotAlertContainer = alertBox;
            hotspotAlertBackground = alertBg;
            hotspotAlertText = alertText;
            ironbowScaleImage = scaleImg;
        }

        private void HandleToolChanged(ToolType tool)
        {
            RefreshVisibility();
        }

        private void HandleFocusChanged(bool isFocused)
        {
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            if (hudRoot == null)
            {
                return;
            }

            bool isThermal = toolManager != null && toolManager.ActiveTool == ToolType.ThermalCamera;
            bool isFocused = focusCameraController != null && focusCameraController.IsFocused;
            hudRoot.SetActive(isThermal && !isFocused);
        }

        private void BuildIronbowScaleTexture()
        {
            if (ironbowScaleImage == null)
            {
                return;
            }

            const int width = 16;
            const int height = 128;
            _scaleTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _scaleTexture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                double temp = 25.0 + ((110.0 - 25.0) * y / (height - 1));
                Color32 c = ThermalVisionController.EvaluateIronbow(temp);
                for (int x = 0; x < width; x++)
                {
                    pixels[(y * width) + x] = c;
                }
            }

            _scaleTexture.SetPixels32(pixels);
            _scaleTexture.Apply();
            ironbowScaleImage.texture = _scaleTexture;
        }
    }
}
