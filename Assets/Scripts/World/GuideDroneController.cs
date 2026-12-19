using System;
using System.Collections.Generic;
using SELab.Player;
using SELab.Sim;
using SELab.Sim.Labs;
using SELab.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SELab.World
{
    /// <summary>
    /// Interactive flying Guide Drone providing an 11-stop switchyard tour,
    /// reactive Lab Proctor guidance, holographic pointer beam, and procedural audio.
    /// </summary>
    public sealed class GuideDroneController : MonoBehaviour
    {
        private enum VisorMood
        {
            NormalCyan = 0,
            WarningAmber = 1,
            FaultRed = 2
        }

        private sealed class TourStop
        {
            public readonly string DeviceOrNodeId;
            public readonly string KeyPrefix;
            public readonly string Title;
            public readonly Vector3 HoverOffset;
            public readonly string Takeaway;
            public readonly string ClipId;

            public string LocalizedTitle => LocalizationManager.Get($"{KeyPrefix}.title", Title);
            public string LocalizedTakeaway => LocalizationManager.Get($"{KeyPrefix}.desc", Takeaway);

            public TourStop(string id, string keyPrefix, string title, Vector3 hoverOffset, string takeaway, string clipId)
            {
                DeviceOrNodeId = id;
                KeyPrefix = keyPrefix;
                Title = title;
                HoverOffset = hoverOffset;
                Takeaway = takeaway;
                ClipId = clipId;
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color CyanColor = new Color(0.10f, 0.88f, 1.00f, 1f);
        private static readonly Color AmberColor = new Color(1.00f, 0.65f, 0.12f, 1f);
        private static readonly Color RedColor = new Color(1.00f, 0.22f, 0.18f, 1f);
        private static readonly Color GreenColor = new Color(0.22f, 0.92f, 0.45f, 1f);

        private const float FollowDistanceThresholdMeters = 7.0f;
        private const float TelemetryRefreshIntervalSeconds = 0.5f;

        [Header("Core References")]
        [SerializeField] private SubstationController substationController;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private FocusCameraController focusCameraController;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform parkAnchor;

        [Header("Drone Rig")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform beamEmitter;
        [SerializeField] private LineRenderer pointerBeam;
        [SerializeField] private Renderer visorRenderer;
        [SerializeField] private Renderer hoverGlowRenderer;
        [SerializeField] private Light statusLight;
        [SerializeField] private AudioSource hoverAudioSource;
        [SerializeField] private AudioSource chirpAudioSource;
        [SerializeField] private GuideDroneVoicePlayer voicePlayer;

        [Header("Waypoint Registry")]
        [SerializeField] private string[] waypointIds;
        [SerializeField] private Transform[] waypointTransforms;

        private readonly Dictionary<string, Transform> _waypoints = new Dictionary<string, Transform>(StringComparer.Ordinal);
        private readonly HashSet<string> _knownUnackedTileIds = new HashSet<string>(StringComparer.Ordinal);

        private readonly TourStop[] _tourStops =
        {
            new TourStop("SRC_69KV_1", "drone.tour.stop_01", "1/17: 69 kV Grid Incomer 1 (SRC_69KV_1)", new Vector3(2.4f, 0.4f, -2.5f),
                "Utility transmission feed at 69 kV L-L. Reference 0 deg phase angle before the Dyn1 step-down.", "tour_01_src69kv"),
            new TourStop("89-L1", "drone.tour.stop_02", "2/17: 69 kV Line Disconnector (89-L1)", new Vector3(2.3f, 0.5f, -1.8f),
                "Motorized air-break switch (ANSI 89): visible air gap for isolation only—NEVER open under load!", "tour_02_89l1"),
            new TourStop("89-S", "drone.tour.stop_03", "3/17: 69 kV Bus Sectionalizer (89-S)", new Vector3(0.0f, 0.6f, -2.4f),
                "Links the 69 kV HV Bay 1 and Bay 2 feeds for transfer flexibility. Normally Open; operate only with zero transfer current.", "explain_ds_89s"),
            new TourStop("52-L1", "drone.tour.stop_04", "4/17: 69 kV SF6 Circuit Breaker (52-L1)", new Vector3(2.3f, 0.5f, -1.8f),
                "High-voltage SF6 breaker (ANSI 52) rated to interrupt 31.5 kA fault currents via 125 V DC trip/close coils.", "tour_03_52l1"),
            new TourStop("89G-HV1", "drone.tour.stop_05", "5/17: 69 kV Earthing Switches (89G-HV1 / HV2)", new Vector3(2.2f, 0.5f, -1.6f),
                "Safety ground switch (ANSI 89G): close ONLY after 52-L1/89-L1 are open and Hot Stick [2] confirms 0 V.", "tour_04_89ghv1"),
            new TourStop("TR-1", "drone.tour.stop_06", "6/17: 10 MVA Power Transformer (TR-1)", new Vector3(2.8f, 0.8f, -2.6f),
                "69/13.8 kV Dyn1 (-30 deg phase shift), Z=7.5%, OLTC +/-8 taps (1.25%/step) to regulate Bus A voltage.", "tour_05_tr1"),
            new TourStop("52-T1", "drone.tour.stop_07", "7/17: 13.8 kV Secondary Breaker (52-T1)", new Vector3(2.2f, 0.4f, -1.8f),
                "Isolates TR-1 from 13.8 kV Main Bus A. Open both 52-T1 and 52-L1 before opening 89-L1.", "tour_06_52t1"),
            new TourStop("BUS_A_13KV", "drone.tour.stop_08", "8/17: 13.8 kV Main Bus A (BUS_A_13KV)", new Vector3(2.4f, 0.6f, -2.0f),
                "Collects TR-1 power and distributes to Urban Feeder 52-F1 (4.5 MW) and Station Aux 52-F4.", "tour_07_busa"),
            new TourStop("AuxTx_13kV", "drone.tour.stop_09", "9/17: Station Auxiliary Transformer (NODE_F4_AUX)", new Vector3(2.4f, 0.4f, 1.4f),
                "Steps 13.8 kV down to station AC service feeding the Control House lighting, HVAC, and 125 V DC battery charger.", "explain_aux_tx"),
            new TourStop("52-T", "drone.tour.stop_10", "10/17: 13.8 kV Bus-Tie Breaker (52-T)", new Vector3(0.0f, 0.6f, -2.4f),
                "Links Bus A and Bus B for N-1 transfer or parallel operation. Protected by ANSI 25 Synchrocheck.", "tour_08_52t"),
            new TourStop("BUS_B_13KV", "drone.tour.stop_11", "11/17: 13.8 kV Main Bus B (BUS_B_13KV)", new Vector3(-2.4f, 0.6f, -2.0f),
                "Collects TR-2 power and distributes to Industrial Feeder 52-F2 (5.5 MW) and Capacitor Bank 52-F3.", "explain_bus_13kv"),
            new TourStop("52-F3", "drone.tour.stop_12", "12/17: Capacitor Bank Breaker (52-F3)", new Vector3(-2.6f, 0.5f, -1.8f),
                "Switched shunt capacitor bank (-2.4 Mvar): cancels inductive lag, raises PF, and boosts Bus B voltage.", "tour_09_52f3"),
            new TourStop("CapBank_13kV", "drone.tour.stop_13", "13/17: 2.4 Mvar Shunt Capacitor Bank (NODE_F3_CAP)", new Vector3(-2.4f, 0.5f, -1.6f),
                "Supplies leading reactive power locally on Bus B, reducing TR-2 current, I2R losses, and industrial voltage sag.", "explain_capbank_13kv"),
            new TourStop("TR-2", "drone.tour.stop_14", "14/17: Bay 2 Industrial Feed (TR-2 & 89-L2)", new Vector3(-2.8f, 0.8f, -2.4f),
                "TR-2 supplies 5.5 MW Industrial Feeder 52-F2. Check 89-L2 with Thermal IR [4] to spot its loose-clamp hotspot!", "tour_10_tr2_89l2"),
            new TourStop("ControlPanel_4_Protection", "drone.tour.stop_15", "15/17: Control House Panels 1-4 & ANSI Protection", new Vector3(-1.6f, 0.7f, -1.8f),
                "Panels 1-4 monitor bays, 52-T/DC-MAIN, and ANSI 50/51, 87T, 27/59, 25, 63 relays powered by the East-wall 125 V DC rack.", "tour_11_panel4"),
            new TourStop("RelayRacks_West", "drone.tour.stop_16", "16/17: 19-inch Protection Relay & RTU Racks", new Vector3(0.0f, 0.0f, 0.0f),
                "Houses numerical IED relays (87T, 50/51, 27/59, 25) and SCADA RTU. LEDs show live DC health and trip/alarm targets.", "explain_relay_rack"),
            new TourStop("BatteryCharger_125V", "drone.tour.stop_17", "17/17: 125 V DC Battery Charger & Station Battery", new Vector3(0.0f, 0.0f, 0.0f),
                "Keeps the 125 V DC station battery on float charge from Aux AC (52-F4) so breakers can trip even during a blackout.", "explain_battery_charger")
        };

        private InputAction _toggleDroneAction;
        private InputAction _toggleTourAction;
        private InputAction _nextStopAction;
        private InputAction _repeatHintAction;
        private InputAction _askDroneAction;

        private Material _visorMatInstance;
        private Material _glowMatInstance;
        private Material _beamMatInstance;

        private AudioClip _hoverHumClip;
        private AudioClip _chirpNextClip;
        private AudioClip _chirpCompleteClip;
        private AudioClip _chirpAlertClip;

        private Vector3 _velocity;
        private float _refreshTimer;
        private float _alertTimer;
        private string _alertBadge;
        private string _alertTitle;
        private string _alertBody;
        private Func<(string badge, string title, string body)> _alertBuilder;
        private Color _alertAccent = AmberColor;

        private LabScenarioId _lastScenario = LabScenarioId.Sandbox;
        private int _lastCompletedSteps;
        private int _lastSpokenTourStop = -1;
        private int _spokeFollowCueForStop = -1;
        private string _lastSpokenLabKey = string.Empty;

        // Safe Control House doorway transit state
        private bool _isTransitingDoorway;
        private bool _transitGoingIn;
        private int _transitStage;

        // On-demand Ask Drone ([Q]) explain override
        private bool _isExplaining;
        private bool _explainHasTarget;
        private float _explainTimer;
        private Vector3 _explainTargetWorldPos;
        private Vector3 _explainHoverPos;
        private DroneExplainableEquipment _explainEquipment;
        private string _explainBadge = string.Empty;
        private string _explainTitle = string.Empty;
        private string _explainBody = string.Empty;
        private string _explainVoiceClipId = string.Empty;
        private string _explainLinkedId = string.Empty;

        public GuideDroneState State { get; private set; } = GuideDroneState.Dismissed;
        public int CurrentTourIndex { get; private set; }
        public int TourStopCount => _tourStops.Length;

        public event Action<string, string, string, Color, bool> OnDialogueUpdated;

        public void Configure(
            SubstationController controller,
            ToolManager tools,
            FocusCameraController focusCam,
            Transform player,
            Transform cam,
            Transform park,
            Transform visRoot,
            Transform emitter,
            LineRenderer beam,
            Renderer visor,
            Renderer hoverGlow,
            Light light,
            AudioSource hoverSrc,
            AudioSource chirpSrc,
            string[] wpIds,
            Transform[] wpTransforms,
            GuideDroneVoicePlayer voice = null)
        {
            substationController = controller;
            toolManager = tools;
            focusCameraController = focusCam;
            playerTransform = player;
            cameraTransform = cam;
            parkAnchor = park;
            visualRoot = visRoot;
            beamEmitter = emitter;
            pointerBeam = beam;
            visorRenderer = visor;
            hoverGlowRenderer = hoverGlow;
            statusLight = light;
            hoverAudioSource = hoverSrc;
            chirpAudioSource = chirpSrc;
            waypointIds = wpIds;
            waypointTransforms = wpTransforms;
            voicePlayer = voice;
        }

        private void Awake()
        {
            if (substationController == null) substationController = FindFirstObjectByType<SubstationController>();
            if (toolManager == null) toolManager = FindFirstObjectByType<ToolManager>();
            if (focusCameraController == null) focusCameraController = FindFirstObjectByType<FocusCameraController>();
            if (voicePlayer == null) voicePlayer = GetComponent<GuideDroneVoicePlayer>();
            if (playerTransform == null)
            {
                FirstPersonController fps = FindFirstObjectByType<FirstPersonController>();
                if (fps != null) playerTransform = fps.transform;
            }
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            RebuildWaypointMap();
            CloneMaterials();
            BuildAudioClips();
            CreateInputActions();
            ApplyMoodVisuals(VisorMood.NormalCyan);
        }

        private void OnEnable()
        {
            _toggleDroneAction?.Enable();
            _toggleTourAction?.Enable();
            _nextStopAction?.Enable();
            _repeatHintAction?.Enable();
            _askDroneAction?.Enable();

            if (substationController != null)
            {
                substationController.OnLabStateUpdated += HandleLabStateUpdated;
                substationController.OnOperationBlocked += HandleOperationBlocked;
                substationController.OnFaultTriggered += HandleFaultTriggered;
                substationController.OnAlarmsUpdated += HandleAlarmsUpdated;
                substationController.OnStationReset += HandleStationReset;
            }

            LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
            _toggleDroneAction?.Disable();
            _toggleTourAction?.Disable();
            _nextStopAction?.Disable();
            _repeatHintAction?.Disable();
            _askDroneAction?.Disable();

            if (substationController != null)
            {
                substationController.OnLabStateUpdated -= HandleLabStateUpdated;
                substationController.OnOperationBlocked -= HandleOperationBlocked;
                substationController.OnFaultTriggered -= HandleFaultTriggered;
                substationController.OnAlarmsUpdated -= HandleAlarmsUpdated;
                substationController.OnStationReset -= HandleStationReset;
            }

            if (pointerBeam != null)
            {
                pointerBeam.enabled = false;
            }

            voicePlayer?.StopVoice();
        }

        private void OnDestroy()
        {
            DisposeInputAction(_toggleDroneAction, OnToggleDronePerformed);
            DisposeInputAction(_toggleTourAction, OnToggleTourPerformed);
            DisposeInputAction(_nextStopAction, OnNextStopPerformed);
            DisposeInputAction(_repeatHintAction, OnRepeatHintPerformed);
            DisposeInputAction(_askDroneAction, OnAskDronePerformed);
        }

        private void Start()
        {
            if (hoverAudioSource != null && _hoverHumClip != null)
            {
                hoverAudioSource.clip = _hoverHumClip;
                hoverAudioSource.loop = true;
                hoverAudioSource.volume = 0f;
                hoverAudioSource.Play();
            }

            if (pointerBeam != null)
            {
                pointerBeam.enabled = false;
            }

            if (State == GuideDroneState.Dismissed && parkAnchor != null)
            {
                transform.position = parkAnchor.position;
            }

            EmitDialogue();
        }

        public void StartGuidedTour()
        {
            ClearExplainOverride();
            State = GuideDroneState.GuidedTour;
            CurrentTourIndex = 0;
            _lastSpokenTourStop = -1;
            _spokeFollowCueForStop = -1;
            _alertTimer = 0f;
            ApplyMoodVisuals(VisorMood.NormalCyan);
            PlayChirp(_chirpNextClip);
            EmitDialogue();
        }

        private void Update()
        {
            UpdateHoverBobAndAudio();
            UpdatePositionAndFacing();
            UpdatePointerBeam();

            if (_isExplaining)
            {
                bool focused = focusCameraController != null && focusCameraController.IsFocused;
                bool tooFar = _explainHasTarget && playerTransform != null &&
                              Vector3.Distance(playerTransform.position, _explainTargetWorldPos) > 14f;
                _explainTimer -= Time.deltaTime;
                if (focused || tooFar || _explainTimer <= 0f)
                {
                    ClearExplainOverride(stopVoice: focused);
                    EmitDialogue();
                }
            }

            if (_alertTimer > 0f)
            {
                _alertTimer -= Time.deltaTime;
                if (_alertTimer <= 0f)
                {
                    _alertTimer = 0f;
                    _alertBuilder = null;
                    ApplyMoodVisuals(VisorMood.NormalCyan);
                    EmitDialogue();
                }
            }

            if (State != GuideDroneState.Dismissed && _alertTimer <= 0f)
            {
                _refreshTimer += Time.deltaTime;
                if (_refreshTimer >= TelemetryRefreshIntervalSeconds)
                {
                    _refreshTimer = 0f;
                    EmitDialogue();
                }
            }
        }

        private void OnToggleDronePerformed(InputAction.CallbackContext ctx)
        {
            if (IsModalBlockingInput()) return;

            ClearExplainOverride();

            if (State == GuideDroneState.Dismissed)
            {
                State = GuideDroneState.ProctorFollow;
                _lastSpokenLabKey = string.Empty;
                _alertTimer = 0f;
                ApplyMoodVisuals(VisorMood.NormalCyan);
                PlayChirp(_chirpNextClip);
            }
            else
            {
                State = GuideDroneState.Dismissed;
                _alertTimer = 0f;
                ApplyMoodVisuals(VisorMood.NormalCyan);
                if (pointerBeam != null) pointerBeam.enabled = false;
                voicePlayer?.StopVoice();
            }

            EmitDialogue();
        }

        private void OnToggleTourPerformed(InputAction.CallbackContext ctx)
        {
            if (IsModalBlockingInput()) return;

            ClearExplainOverride();
            _alertTimer = 0f;
            ApplyMoodVisuals(VisorMood.NormalCyan);

            if (State == GuideDroneState.GuidedTour)
            {
                State = GuideDroneState.ProctorFollow;
                _lastSpokenLabKey = string.Empty;
            }
            else
            {
                State = GuideDroneState.GuidedTour;
                _lastSpokenTourStop = -1;
                _spokeFollowCueForStop = -1;
            }

            PlayChirp(_chirpNextClip);
            EmitDialogue();
        }

        private void OnNextStopPerformed(InputAction.CallbackContext ctx)
        {
            if (IsModalBlockingInput() || State == GuideDroneState.Dismissed) return;

            ClearExplainOverride();

            if (State == GuideDroneState.GuidedTour)
            {
                CurrentTourIndex = (CurrentTourIndex + 1) % _tourStops.Length;
                _lastSpokenTourStop = -1;
                _spokeFollowCueForStop = -1;
                _alertTimer = 0f;
                ApplyMoodVisuals(VisorMood.NormalCyan);
                PlayChirp(_chirpNextClip);
                EmitDialogue();
            }
            else if (_alertTimer > 0f)
            {
                _alertTimer = 0f;
                ApplyMoodVisuals(VisorMood.NormalCyan);
                PlayChirp(_chirpNextClip);
                EmitDialogue();
            }
        }

        private void OnRepeatHintPerformed(InputAction.CallbackContext ctx)
        {
            if (IsModalBlockingInput() || State == GuideDroneState.Dismissed) return;

            if (_isExplaining && _explainHasTarget)
            {
                string statusClip = ResolveStatusVoiceClipId(_explainLinkedId);
                float seqDur = voicePlayer != null
                    ? voicePlayer.PlayClipSequence(_explainVoiceClipId, statusClip)
                    : 0f;
                if (seqDur <= 0f)
                {
                    PlayChirp(_chirpNextClip);
                }
                _explainTimer = Mathf.Max(8.0f, seqDur + 2.5f);
                EmitDialogue();
                return;
            }

            _alertTimer = 0f;
            _lastSpokenTourStop = -1;
            _spokeFollowCueForStop = -1;
            _lastSpokenLabKey = string.Empty;
            ApplyMoodVisuals(VisorMood.NormalCyan);
            PlayChirp(_chirpNextClip);
            EmitDialogue();
        }

        private void OnAskDronePerformed(InputAction.CallbackContext ctx)
        {
            if (IsModalBlockingInput()) return;
            if (focusCameraController != null && focusCameraController.IsFocused) return;

            Camera cam = Camera.main;
            Transform rayOriginTx = cam != null ? cam.transform : cameraTransform;
            if (rayOriginTx == null) return;

            Ray ray = new Ray(rayOriginTx.position, rayOriginTx.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, 22f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            DroneExplainableEquipment foundExplainable = null;
            string fallbackLinkedId = null;
            string fallbackTitle = null;
            Vector3 hitTargetPos = Vector3.zero;
            bool hitSomethingExplainable = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht == null) continue;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (playerTransform != null && (ht == playerTransform || ht.IsChildOf(playerTransform))) continue;

                DroneExplainableEquipment eq = ht.GetComponentInParent<DroneExplainableEquipment>();
                if (eq != null)
                {
                    foundExplainable = eq;
                    hitTargetPos = eq.GetBeamTargetWorldPosition();
                    hitSomethingExplainable = true;
                    break;
                }

                SwitchEquipment3D sw = ht.GetComponentInParent<SwitchEquipment3D>();
                if (sw != null && !string.IsNullOrEmpty(sw.DeviceId))
                {
                    fallbackLinkedId = sw.DeviceId;
                    fallbackTitle = sw.DeviceId;
                    hitTargetPos = hits[i].point;
                    hitSomethingExplainable = true;
                    break;
                }

                Transformer3D xfmr = ht.GetComponentInParent<Transformer3D>();
                if (xfmr != null && !string.IsNullOrEmpty(xfmr.TransformerId))
                {
                    fallbackLinkedId = xfmr.TransformerId;
                    fallbackTitle = xfmr.TransformerId;
                    hitTargetPos = hits[i].point;
                    hitSomethingExplainable = true;
                    break;
                }

                ConductorBus3D bus = ht.GetComponentInParent<ConductorBus3D>();
                if (bus != null && !string.IsNullOrEmpty(bus.NodeId))
                {
                    fallbackLinkedId = bus.NodeId;
                    fallbackTitle = bus.NodeId;
                    hitTargetPos = hits[i].point;
                    hitSomethingExplainable = true;
                    break;
                }

                ControlPanel3D panel = ht.GetComponentInParent<ControlPanel3D>();
                if (panel != null)
                {
                    fallbackLinkedId = panel.gameObject.name;
                    fallbackTitle = panel.gameObject.name;
                    hitTargetPos = hits[i].point;
                    hitSomethingExplainable = true;
                    break;
                }
            }

            if (State == GuideDroneState.Dismissed)
            {
                State = GuideDroneState.ProctorFollow;
                _lastSpokenLabKey = string.Empty;
            }

            _alertTimer = 0f;
            ApplyMoodVisuals(VisorMood.NormalCyan);

            if (!hitSomethingExplainable)
            {
                _isExplaining = true;
                _explainHasTarget = false;
                _explainEquipment = null;
                _explainTimer = 3.0f;
                _explainBadge = LocalizationManager.Get("drone.badge.ask");
                _explainTitle = LocalizationManager.Get("drone.ask.no_target_title");
                _explainBody = LocalizationManager.Get("drone.ask.no_target_body");
                PlayChirp(_chirpNextClip);
                EmitDialogue();
                return;
            }

            _isExplaining = true;
            _explainHasTarget = true;
            _explainTimer = 10.0f;
            _explainEquipment = foundExplainable;
            _explainTargetWorldPos = hitTargetPos;

            Vector3 toPlayer = playerTransform != null ? (playerTransform.position - hitTargetPos) : -rayOriginTx.forward;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector3.back;
            toPlayer.Normalize();

            Vector3 hover = hitTargetPos + (toPlayer * 2.2f);
            hover.y = hitTargetPos.y + 0.55f;
            if (IsInsideControlHouse(hover))
            {
                hover = ClampInsideControlHouseIfNeeded(hover);
            }
            else
            {
                hover.y = Mathf.Max(2.0f, hover.y);
            }
            _explainHoverPos = hover;

            if (foundExplainable != null)
            {
                _explainBadge = LocalizationManager.Format("drone.badge.category", foundExplainable.LocalizedCategory.ToUpperInvariant());
                _explainTitle = foundExplainable.LocalizedDisplayName;
                _explainLinkedId = foundExplainable.LinkedDeviceOrNodeId;
                _explainVoiceClipId = !string.IsNullOrEmpty(foundExplainable.VoiceClipId)
                    ? foundExplainable.VoiceClipId
                    : ResolveFallbackExplainClipId(_explainLinkedId);
                _explainBody = BuildExplainBody(foundExplainable.LocalizedDescription, foundExplainable.LocalizedSpecsLine, _explainLinkedId);
            }
            else
            {
                _explainBadge = LocalizationManager.Get("drone.badge.equipment_info");
                _explainTitle = fallbackTitle;
                _explainLinkedId = fallbackLinkedId;
                _explainVoiceClipId = ResolveFallbackExplainClipId(fallbackLinkedId);
                _explainBody = BuildExplainBody(LocalizationManager.Get("drone.ask.generic_desc"), string.Empty, _explainLinkedId);
            }

            string statusClipId = ResolveStatusVoiceClipId(_explainLinkedId);
            float explainSeqDuration = voicePlayer != null
                ? voicePlayer.PlayClipSequence(_explainVoiceClipId, statusClipId)
                : 0f;
            if (explainSeqDuration <= 0f)
            {
                PlayChirp(_chirpNextClip);
            }
            _explainTimer = Mathf.Max(8.0f, explainSeqDuration + 2.5f);

            EmitDialogue();
        }

        private void ClearExplainOverride(bool stopVoice = false)
        {
            _isExplaining = false;
            _explainHasTarget = false;
            _explainTimer = 0f;
            _explainEquipment = null;
            _explainVoiceClipId = string.Empty;
            _explainLinkedId = string.Empty;
            if (stopVoice)
            {
                voicePlayer?.StopVoice();
            }
        }

        private string ResolveStatusVoiceClipId(string linkedId)
        {
            if (substationController == null || string.IsNullOrEmpty(linkedId))
            {
                return null;
            }

            SubstationEngine engine = substationController.Engine;
            if (string.Equals(linkedId, "CHARGER_125V", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(linkedId, "BatteryCharger_125V", StringComparison.OrdinalIgnoreCase))
            {
                return engine.IsBatteryChargerEnergized ? "status_charger_float" : "status_charger_battery";
            }

            if (string.Equals(linkedId, "BUS_DC_125V", StringComparison.OrdinalIgnoreCase))
            {
                return engine.IsDcControlPowerAvailable ? "status_energized" : "status_deenergized";
            }

            if (engine.TryGetSwitch(linkedId, out SwitchDevice sw))
            {
                if (sw.IsLockedOut)
                {
                    return "status_loto_locked";
                }
                return sw.IsClosed ? "status_breaker_closed" : "status_breaker_open";
            }

            if (engine.TryGetTransformer(linkedId, out TransformerDevice xfmr))
            {
                return xfmr.IsEnergized ? "status_energized" : "status_deenergized";
            }

            if (engine.TryGetNode(linkedId, out BusNode node))
            {
                bool live = node.State == EnergizationState.Energized69kV || node.State == EnergizationState.Energized13kV;
                return live ? "status_energized" : "status_deenergized";
            }

            return null;
        }

        private static string ResolveFallbackExplainClipId(string id)
        {
            if (string.IsNullOrEmpty(id)) return string.Empty;
            if (id.StartsWith("ControlPanel", StringComparison.OrdinalIgnoreCase)) return "explain_control_panel";
            if (id.StartsWith("89G-", StringComparison.OrdinalIgnoreCase)) return "explain_es_69kv";
            if (string.Equals(id, "89-S", StringComparison.OrdinalIgnoreCase)) return "explain_ds_89s";
            if (id.StartsWith("89-", StringComparison.OrdinalIgnoreCase)) return "explain_ds_69kv";
            if (id.StartsWith("52-L", StringComparison.OrdinalIgnoreCase)) return "explain_cb_69kv";
            if (id.StartsWith("52-", StringComparison.OrdinalIgnoreCase)) return "explain_cb_13kv";
            if (id.StartsWith("TR-", StringComparison.OrdinalIgnoreCase)) return "explain_tr_main";
            if (id.StartsWith("BUS_", StringComparison.OrdinalIgnoreCase)) return "explain_bus_13kv";
            if (id.StartsWith("SRC_", StringComparison.OrdinalIgnoreCase)) return "explain_line_portal";
            if (string.Equals(id, "DC-MAIN", StringComparison.OrdinalIgnoreCase)) return "explain_dc_main";
            if (string.Equals(id, "NODE_F3_CAP", StringComparison.OrdinalIgnoreCase)) return "explain_capbank_13kv";
            if (string.Equals(id, "NODE_F4_AUX", StringComparison.OrdinalIgnoreCase)) return "explain_aux_tx";
            return string.Empty;
        }

        private string BuildExplainBody(string description, string specsLine, string linkedId)
        {
            string liveLine = BuildLiveStatusLine(linkedId);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(description))
            {
                sb.Append(description);
            }
            if (!string.IsNullOrEmpty(specsLine))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(LocalizationManager.Format("drone.specs_prefix", specsLine));
            }
            if (!string.IsNullOrEmpty(liveLine))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(liveLine);
            }
            return sb.ToString();
        }

        private string BuildLiveStatusLine(string linkedId)
        {
            if (substationController == null || string.IsNullOrEmpty(linkedId))
            {
                return string.Empty;
            }

            SubstationEngine engine = substationController.Engine;
            if (string.Equals(linkedId, "CHARGER_125V", System.StringComparison.OrdinalIgnoreCase))
            {
                string mode = LocalizationManager.Get(engine.IsBatteryChargerEnergized ? "drone.live_charger_float" : "drone.live_charger_batt");
                string dcStr = LocalizationManager.Get(engine.IsDcControlPowerAvailable ? "panel.dc_ok" : "panel.dc_lost");
                return LocalizationManager.Format("drone.live_charger", mode, dcStr);
            }

            if (string.Equals(linkedId, "BUS_DC_125V", System.StringComparison.OrdinalIgnoreCase))
            {
                return LocalizationManager.Get(engine.IsDcControlPowerAvailable ? "drone.live_dc_ok" : "drone.live_dc_lost");
            }

            if (engine.TryGetTransformer(linkedId, out TransformerDevice xfmr))
            {
                return LocalizationManager.Format("drone.live_xfmr",
                    xfmr.LoadingPercent.ToString("F1"),
                    xfmr.ActivePowerMw.ToString("F2"),
                    xfmr.ReactivePowerMvar.ToString("F2"),
                    xfmr.TapPosition.ToString("+#;-#;0"),
                    xfmr.HotSpotTemperatureC.ToString("F1"));
            }

            if (engine.TryGetSwitch(linkedId, out SwitchDevice sw))
            {
                string mode = sw.SupportsRemoteControl
                    ? $" [{LocalizationManager.Get(sw.ControlMode == ControlMode.Remote ? "state.rem" : "state.loc")}]"
                    : string.Empty;
                string loto = sw.IsLockedOut ? LocalizationManager.Get("drone.live_loto") : string.Empty;
                return $"{LocalizationManager.TranslateSwitchState(sw.State)}{mode}{loto} | {sw.CurrentAmps:F1} A | {sw.TemperatureC:F1} °C";
            }

            if (engine.TryGetNode(linkedId, out BusNode node))
            {
                return LocalizationManager.Format("drone.live_node",
                    FormatDroneEnergizationState(node.State),
                    node.VoltageKv.ToString("F2"),
                    node.VoltagePu.ToString("F3"),
                    node.VoltagePhasor.PhaseAAngleDeg.ToString("F1"));
            }

            return string.Empty;
        }

        private void HandleLanguageChanged(AppLanguage language)
        {
            if (State != GuideDroneState.Dismissed)
            {
                EmitDialogue();
            }
        }

        private bool IsModalBlockingInput()
        {
            return toolManager != null && !toolManager.InputEnabled;
        }

        private void HandleLabStateUpdated(LabScenarioEngine lab)
        {
            if (lab == null) return;

            int completedCount = CountCompletedSteps(lab);

            if (lab.ActiveScenario != _lastScenario)
            {
                _lastScenario = lab.ActiveScenario;
                _lastCompletedSteps = completedCount;
                _alertTimer = 0f;
                ClearExplainOverride();
                ApplyMoodVisuals(VisorMood.NormalCyan);

                if (lab.ActiveScenario != LabScenarioId.Sandbox)
                {
                    State = GuideDroneState.ProctorFollow;
                    _lastSpokenLabKey = string.Empty;
                    PlayChirp(_chirpNextClip);
                }

                EmitDialogue();
                return;
            }

            if (completedCount > _lastCompletedSteps)
            {
                PlayChirp(_chirpCompleteClip);
            }

            _lastCompletedSteps = completedCount;
            if (_alertTimer <= 0f)
            {
                EmitDialogue();
            }
        }

        private void HandleOperationBlocked(InterlockResult result)
        {
            if (State == GuideDroneState.Dismissed || result == null) return;

            string clipId = GetInterlockVoiceClipId(result.Reason);
            ShowTemporaryAlert(
                () => (
                    LocalizationManager.Get("drone.badge.interlock"),
                    LocalizationManager.Format("drone.alert.blocked_title", result.DeviceId),
                    BuildInterlockExplanation(result)),
                AmberColor,
                VisorMood.WarningAmber,
                6.5f,
                clipId);
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            if (State == GuideDroneState.Dismissed || fault == null) return;

            string clipId = GetFaultVoiceClipId(fault.FaultType);
            ShowTemporaryAlert(
                () => (
                    LocalizationManager.Get("drone.badge.fault"),
                    LocalizationManager.Format("drone.alert.fault_title", fault.TriggeringDeviceId),
                    LocalizationManager.Format("drone.alert.fault_body", fault.Summary, fault.FaultCurrentKa.ToString("F2"))),
                RedColor,
                VisorMood.FaultRed,
                7.5f,
                clipId);
        }

        private void HandleAlarmsUpdated(AlarmAnnunciator annunciator)
        {
            if (annunciator == null) return;

            AlarmTile newestUnacked = null;
            IReadOnlyList<AlarmTile> tiles = annunciator.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                AlarmTile t = tiles[i];
                if (t.State == AlarmState.ActiveUnacked)
                {
                    if (_knownUnackedTileIds.Add(t.TileId))
                    {
                        newestUnacked = t;
                    }
                }
                else
                {
                    _knownUnackedTileIds.Remove(t.TileId);
                }
            }

            if (newestUnacked != null && State != GuideDroneState.Dismissed)
            {
                VisorMood mood = newestUnacked.IsTripCritical ? VisorMood.FaultRed : VisorMood.WarningAmber;
                Color accent = newestUnacked.IsTripCritical ? RedColor : AmberColor;
                AlarmTile capturedTile = newestUnacked;
                ShowTemporaryAlert(
                    () => (
                        LocalizationManager.Get("drone.badge.alarm"),
                        LocalizationManager.Format("drone.alert.alarm_title", capturedTile.AnsiCode, LocalizationManager.TranslateAlarmLabel(capturedTile.TileId, capturedTile.Label)),
                        BuildAlarmExplanation(capturedTile)),
                    accent,
                    mood,
                    7.0f,
                    GetAlarmVoiceClipId(capturedTile.AnsiCode));
            }
        }

        private void HandleStationReset(SubstationEngine engine)
        {
            _knownUnackedTileIds.Clear();
            _alertTimer = 0f;
            _alertBuilder = null;
            _lastSpokenLabKey = string.Empty;
            ApplyMoodVisuals(VisorMood.NormalCyan);
            EmitDialogue();
        }

        private void ShowTemporaryAlert(
            Func<(string badge, string title, string body)> alertBuilder,
            Color accent,
            VisorMood mood,
            float duration,
            string voiceClipId = null)
        {
            _alertBuilder = alertBuilder;
            (string badge, string title, string body) content = alertBuilder();
            _alertBadge = content.badge;
            _alertTitle = content.title;
            _alertBody = content.body;
            _alertAccent = accent;
            _alertTimer = duration;
            ApplyMoodVisuals(mood);
            PlayChirp(_chirpAlertClip);
            if (!string.IsNullOrEmpty(voiceClipId))
            {
                voicePlayer?.PlayClip(voiceClipId);
            }
            EmitDialogue();
        }

        private void EmitDialogue()
        {
            if (State == GuideDroneState.Dismissed)
            {
                OnDialogueUpdated?.Invoke(string.Empty, string.Empty, string.Empty, CyanColor, false);
                return;
            }

            if (_alertTimer > 0f)
            {
                if (_alertBuilder != null)
                {
                    (string badge, string title, string body) content = _alertBuilder();
                    _alertBadge = content.badge;
                    _alertTitle = content.title;
                    _alertBody = content.body;
                }
                OnDialogueUpdated?.Invoke(_alertBadge, _alertTitle, _alertBody, _alertAccent, true);
                return;
            }

            if (_isExplaining)
            {
                if (_explainHasTarget)
                {
                    string badge = _explainEquipment != null
                        ? LocalizationManager.Format("drone.badge.category", _explainEquipment.LocalizedCategory.ToUpperInvariant())
                        : LocalizationManager.Get("drone.badge.equipment_info");
                    string title = _explainEquipment != null ? _explainEquipment.LocalizedDisplayName : _explainTitle;
                    string body = _explainEquipment != null
                        ? BuildExplainBody(_explainEquipment.LocalizedDescription, _explainEquipment.LocalizedSpecsLine, _explainEquipment.LinkedDeviceOrNodeId)
                        : BuildExplainBody(LocalizationManager.Get("drone.ask.generic_desc"), string.Empty, _explainLinkedId);
                    OnDialogueUpdated?.Invoke(badge, title, body, CyanColor, true);
                }
                else
                {
                    OnDialogueUpdated?.Invoke(
                        LocalizationManager.Get("drone.badge.ask"),
                        LocalizationManager.Get("drone.ask.no_target_title"),
                        LocalizationManager.Get("drone.ask.no_target_body"),
                        CyanColor, true);
                }
                return;
            }

            if (State == GuideDroneState.GuidedTour)
            {
                EmitGuidedTourDialogue();
            }
            else
            {
                EmitProctorDialogue();
            }
        }

        private void EmitGuidedTourDialogue()
        {
            TourStop stop = _tourStops[CurrentTourIndex];
            string badge = LocalizationManager.Format("drone.badge.tour", CurrentTourIndex + 1, _tourStops.Length);
            string localizedTitle = stop.LocalizedTitle;

            if (playerTransform != null && TryGetTargetPosition(stop.DeviceOrNodeId, out Vector3 stopPos))
            {
                Vector3 a = new Vector3(playerTransform.position.x, 0f, playerTransform.position.z);
                Vector3 b = new Vector3(stopPos.x, 0f, stopPos.z);
                float dist = Vector3.Distance(a, b);
                if (dist > FollowDistanceThresholdMeters)
                {
                    if (_spokeFollowCueForStop != CurrentTourIndex)
                    {
                        _spokeFollowCueForStop = CurrentTourIndex;
                        voicePlayer?.PlayClip("drone_follow_me");
                    }

                    OnDialogueUpdated?.Invoke(
                        badge,
                        LocalizationManager.Format("drone.follow_title", stop.DeviceOrNodeId),
                        LocalizationManager.Format("drone.follow_body", localizedTitle, dist.ToString("F0")),
                        CyanColor,
                        true);
                    return;
                }
            }

            if (_lastSpokenTourStop != CurrentTourIndex)
            {
                _lastSpokenTourStop = CurrentTourIndex;
                if (!string.IsNullOrEmpty(stop.ClipId))
                {
                    voicePlayer?.PlayClip(stop.ClipId);
                }
                else
                {
                    PlayChirp(_chirpNextClip);
                }
            }

            string body = BuildTourStopBody(stop);
            OnDialogueUpdated?.Invoke(badge, localizedTitle, body, CyanColor, true);
        }

        private void EmitProctorDialogue()
        {
            if (substationController == null)
            {
                OnDialogueUpdated?.Invoke(
                    LocalizationManager.Get("drone.badge.proctor"),
                    LocalizationManager.Get("drone.proctor.ready_title"),
                    LocalizationManager.Get("drone.proctor.ready_body"),
                    CyanColor, true);
                return;
            }

            LabScenarioEngine lab = substationController.LabEngine;
            if (lab.ActiveScenario == LabScenarioId.Sandbox)
            {
                SubstationEngine engine = substationController.Engine;
                BusNode busA = engine.GetNode("BUS_A_13KV");
                BusNode busB = engine.GetNode("BUS_B_13KV");
                string body = LocalizationManager.Format("drone.sandbox.body",
                    busA.VoltageKv.ToString("F2"), busA.VoltagePu.ToString("F3"),
                    busB.VoltageKv.ToString("F2"), busB.VoltagePu.ToString("F3"),
                    engine.CirculatingCurrentAmps.ToString("F1"));
                OnDialogueUpdated?.Invoke(
                    LocalizationManager.Get("drone.badge.proctor"),
                    LocalizationManager.Get("drone.sandbox.title"),
                    body, CyanColor, true);
                return;
            }

            string labBadge = LocalizationManager.Format("drone.badge.lab",
                LocalizationManager.GetLabTitle(lab.ActiveScenario, lab.ActiveLabTitle).ToUpperInvariant());
            if (lab.IsLabComplete)
            {
                const string completeKey = "lab_complete";
                if (!string.Equals(_lastSpokenLabKey, completeKey, StringComparison.Ordinal))
                {
                    _lastSpokenLabKey = completeKey;
                    voicePlayer?.PlayClip(completeKey);
                }

                string doneBody = LocalizationManager.Format("drone.lab_complete_body", lab.SafetyViolations);
                OnDialogueUpdated?.Invoke(labBadge, LocalizationManager.Get("drone.lab_complete_title"), doneBody, GreenColor, true);
                return;
            }

            LabStep step = lab.CurrentStep;
            if (step == null)
            {
                return;
            }

            string labClipId = GetLabStepVoiceClipId(lab.ActiveScenario, lab.CurrentStepIndex);
            if (!string.IsNullOrEmpty(labClipId) && !string.Equals(_lastSpokenLabKey, labClipId, StringComparison.Ordinal))
            {
                _lastSpokenLabKey = labClipId;
                voicePlayer?.PlayClip(labClipId);
            }

            string stepTitle = $"{lab.CurrentStepIndex + 1}/{lab.Steps.Count}: {LocalizationManager.GetLabStepTitle(step.StepId, step.Title)}";
            string hintBody = $"{LocalizationManager.GetLabStepHint(step.StepId, step.Hint)}\n→ {step.FocusDeviceId}";
            OnDialogueUpdated?.Invoke(labBadge, stepTitle, hintBody, CyanColor, true);
        }

        private string BuildTourStopBody(TourStop stop)
        {
            string takeaway = stop.LocalizedTakeaway;
            if (substationController == null)
            {
                return takeaway;
            }

            SubstationEngine engine = substationController.Engine;
            string id = stop.DeviceOrNodeId;

            if (string.Equals(id, "ControlPanel_4_Protection", StringComparison.Ordinal))
            {
                string dcStr = LocalizationManager.Get(engine.IsDcControlPowerAvailable ? "drone.tour.dc_ok" : "drone.tour.dc_lost");
                string chgStr = LocalizationManager.Get(engine.IsBatteryChargerEnergized ? "drone.tour.chg_on" : "drone.tour.chg_off");
                int unacked = CountUnackedAlarms(engine.Annunciator);
                return $"{LocalizationManager.Format("drone.tour.live.panel4", dcStr, chgStr, unacked)}\n{takeaway}";
            }

            if (string.Equals(id, "RelayRacks_West", StringComparison.Ordinal))
            {
                string dcStr = LocalizationManager.Get(engine.IsDcControlPowerAvailable ? "drone.tour.racks_dc_ok" : "drone.tour.racks_dc_lost");
                int unacked = CountUnackedAlarms(engine.Annunciator);
                return $"{LocalizationManager.Format("drone.tour.live.racks", dcStr, unacked)}\n{takeaway}";
            }

            if (string.Equals(id, "BatteryCharger_125V", StringComparison.Ordinal))
            {
                string mode = LocalizationManager.Get(engine.IsBatteryChargerEnergized ? "drone.tour.charger_float" : "drone.tour.charger_batt");
                string dcStr = engine.TryGetSwitch("DC-MAIN", out SwitchDevice dcSw)
                    ? LocalizationManager.TranslateSwitchState(dcSw.State)
                    : LocalizationManager.Get("state.closed");
                return $"{LocalizationManager.Format("drone.tour.live.charger", mode, dcStr)}\n{takeaway}";
            }

            if (string.Equals(id, "AuxTx_13kV", StringComparison.Ordinal))
            {
                if (engine.TryGetNode("NODE_F4_AUX", out BusNode auxNode))
                {
                    string chgStr = LocalizationManager.Get(engine.IsBatteryChargerEnergized ? "drone.tour.chg_on" : "drone.tour.chg_off");
                    return $"{LocalizationManager.Format("drone.tour.live.aux", FormatDroneEnergizationState(auxNode.State), auxNode.VoltageKv.ToString("F2"), chgStr)}\n{takeaway}";
                }
            }

            if (string.Equals(id, "CapBank_13kV", StringComparison.Ordinal))
            {
                if (engine.TryGetSwitch("52-F3", out SwitchDevice f3Sw) && engine.TryGetNode("BUS_B_13KV", out BusNode busB))
                {
                    return $"{LocalizationManager.Format("drone.tour.live.capbank", LocalizationManager.TranslateSwitchState(f3Sw.State), busB.VoltageKv.ToString("F2"), busB.VoltagePu.ToString("F3"))}\n{takeaway}";
                }
            }

            if (engine.TryGetTransformer(id, out TransformerDevice xfmr))
            {
                string extra = string.Equals(id, "TR-2", StringComparison.Ordinal) && engine.TryGetSwitch("89-L2", out SwitchDevice swL2)
                    ? LocalizationManager.Format("drone.tour.live.tr2_extra", swL2.TemperatureC.ToString("F1"))
                    : string.Empty;
                string line = LocalizationManager.Format("drone.tour.live.xfmr",
                    xfmr.RatedPowerMva.ToString("0.#"),
                    xfmr.ImpedancePercent.ToString("0.#"),
                    xfmr.LoadingPercent.ToString("F1"),
                    xfmr.ActivePowerMw.ToString("F2"),
                    xfmr.ReactivePowerMvar.ToString("F2"),
                    xfmr.TapPosition.ToString("+#;-#;0"),
                    xfmr.HotSpotTemperatureC.ToString("F1"),
                    extra);
                return $"{line}\n{takeaway}";
            }

            if (engine.TryGetSwitch(id, out SwitchDevice sw))
            {
                string nominalKv = engine.TryGetNode(sw.FromNodeId, out BusNode fromNode)
                    ? fromNode.NominalVoltageKv.ToString("0.#")
                    : "0";
                string loto = sw.IsLockedOut ? LocalizationManager.Get("drone.live_loto") : string.Empty;
                string mode = sw.SupportsRemoteControl
                    ? $" [{LocalizationManager.Get(sw.ControlMode == ControlMode.Remote ? "drone.mode.remote" : "drone.mode.local")}]"
                    : string.Empty;
                string line = LocalizationManager.Format("drone.tour.live.switch",
                    nominalKv,
                    sw.RatedCurrentAmps.ToString("0"),
                    LocalizationManager.TranslateSwitchState(sw.State),
                    mode,
                    loto,
                    sw.CurrentAmps.ToString("F1"),
                    sw.TemperatureC.ToString("F1"));
                return $"{line}\n{takeaway}";
            }

            if (engine.TryGetNode(id, out BusNode node))
            {
                string line = LocalizationManager.Format("drone.tour.live.node",
                    node.NominalVoltageKv.ToString("F1"),
                    FormatDroneEnergizationState(node.State),
                    node.VoltageKv.ToString("F2"),
                    node.VoltagePu.ToString("F3"),
                    node.VoltagePhasor.PhaseAAngleDeg.ToString("F1"));
                return $"{line}\n{takeaway}";
            }

            return takeaway;
        }

        private static string FormatDroneEnergizationState(EnergizationState state)
        {
            switch (state)
            {
                case EnergizationState.Energized69kV:
                    return LocalizationManager.Get("drone.state.energized_69kv");
                case EnergizationState.Energized13kV:
                    return LocalizationManager.Get("drone.state.energized_13kv");
                case EnergizationState.Grounded:
                    return LocalizationManager.Get("drone.state.grounded");
                case EnergizationState.DeEnergized:
                default:
                    return LocalizationManager.Get("drone.state.deenergized");
            }
        }

        private void UpdateHoverBobAndAudio()
        {
            if (visualRoot != null)
            {
                float bob = Mathf.Sin(Time.time * 2.6f) * 0.09f;
                visualRoot.localPosition = new Vector3(0f, bob, 0f);
            }

            if (hoverAudioSource != null)
            {
                float targetVol = 0f;
                if (State != GuideDroneState.Dismissed)
                {
                    bool speaking = voicePlayer != null && voicePlayer.IsSpeaking;
                    targetVol = speaking ? (0.18f * 0.35f) : 0.18f;
                }
                hoverAudioSource.volume = Mathf.MoveTowards(hoverAudioSource.volume, targetVol, Time.deltaTime * 0.8f);
            }
        }

        private void UpdatePositionAndFacing()
        {
            Vector3 desiredPos = ApplyDoorwayTransitAndClamp(ComputeDesiredPosition());
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, 0.42f, 10.5f);

            Vector3 lookTargetPos = playerTransform != null
                ? playerTransform.position + Vector3.up * 0.55f
                : transform.position + Vector3.forward;

            if (State == GuideDroneState.Dismissed && parkAnchor != null)
            {
                lookTargetPos = transform.position + parkAnchor.forward;
            }

            Vector3 flatDir = lookTargetPos - transform.position;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6.0f);
            }
        }

        private Vector3 ComputeDesiredPosition()
        {
            if (State == GuideDroneState.Dismissed)
            {
                return parkAnchor != null ? parkAnchor.position : new Vector3(-4.8f, 2.25f, -10.4f);
            }

            bool isFocused = focusCameraController != null && focusCameraController.IsFocused;
            if (isFocused && playerTransform != null)
            {
                return playerTransform.position - (playerTransform.forward * 2.2f) + (Vector3.up * 2.05f);
            }

            if (_isExplaining && _explainHasTarget)
            {
                return _explainHoverPos;
            }

            if (State == GuideDroneState.GuidedTour)
            {
                TourStop stop = _tourStops[CurrentTourIndex];
                if (TryGetTargetPosition(stop.DeviceOrNodeId, out Vector3 stopPos))
                {
                    Vector3 tourHover = stopPos + stop.HoverOffset;
                    tourHover.y = Mathf.Max(2.15f, tourHover.y);
                    return tourHover;
                }
            }

            // ProctorFollow: comfortable offset to the player's right-front, never blocking center crosshair
            if (playerTransform != null)
            {
                Vector3 right = playerTransform.right;
                Vector3 forward = playerTransform.forward;
                return playerTransform.position + (right * 1.45f) + (forward * 1.75f) + (Vector3.up * 1.15f);
            }

            return parkAnchor != null ? parkAnchor.position : transform.position;
        }

        private Vector3 ApplyDoorwayTransitAndClamp(Vector3 rawDesiredPos)
        {
            bool droneInside = IsInsideControlHouse(transform.position);
            bool targetInside = IsInsideControlHouse(rawDesiredPos);

            if (droneInside != targetInside)
            {
                if (!_isTransitingDoorway || _transitGoingIn != targetInside)
                {
                    _isTransitingDoorway = true;
                    _transitGoingIn = targetInside;
                    _transitStage = 0;
                }
            }
            else if (_isTransitingDoorway && _transitGoingIn != targetInside)
            {
                _isTransitingDoorway = false;
            }

            if (_isTransitingDoorway)
            {
                Vector3 doorOut = TryGetTargetPosition("Door_Outside", out Vector3 dOut)
                    ? dOut
                    : new Vector3(-7.25f, 2.00f, -10.20f);
                Vector3 doorIn = TryGetTargetPosition("Door_Inside", out Vector3 dIn)
                    ? dIn
                    : new Vector3(-7.25f, 1.90f, -13.10f);

                Vector3 gate1 = _transitGoingIn ? doorOut : doorIn;
                Vector3 gate2 = _transitGoingIn ? doorIn : doorOut;

                if (_transitStage == 0)
                {
                    if (Vector3.Distance(transform.position, gate1) < 0.85f)
                    {
                        _transitStage = 1;
                    }
                    else
                    {
                        return gate1;
                    }
                }

                if (_transitStage == 1)
                {
                    if (Vector3.Distance(transform.position, gate2) < 0.85f)
                    {
                        _isTransitingDoorway = false;
                    }
                    else
                    {
                        return gate2;
                    }
                }
            }

            return ClampInsideControlHouseIfNeeded(rawDesiredPos);
        }

        private static bool IsInsideControlHouse(Vector3 pos)
        {
            return pos.z < -11.5f && pos.z > -18.7f && pos.x > -8.6f && pos.x < 8.6f;
        }

        private static Vector3 ClampInsideControlHouseIfNeeded(Vector3 pos)
        {
            // Keep clear of overhead cable trays (Y = 2.85m), West relay racks, and East DC gear
            if (IsInsideControlHouse(pos))
            {
                pos.x = Mathf.Clamp(pos.x, -6.8f, 6.6f);
                pos.z = Mathf.Clamp(pos.z, -17.3f, -13.8f);
                pos.y = Mathf.Clamp(pos.y, 1.65f, 2.35f);
            }

            return pos;
        }

        private void UpdatePointerBeam()
        {
            if (pointerBeam == null) return;

            bool isFocused = focusCameraController != null && focusCameraController.IsFocused;
            if (State == GuideDroneState.Dismissed || isFocused)
            {
                pointerBeam.enabled = false;
                return;
            }

            if (_isExplaining && _explainHasTarget)
            {
                Vector3 explainStart = beamEmitter != null ? beamEmitter.position : transform.position;
                pointerBeam.enabled = true;
                pointerBeam.SetPosition(0, explainStart);
                pointerBeam.SetPosition(1, _explainTargetWorldPos);
                return;
            }

            string targetId = null;
            if (State == GuideDroneState.GuidedTour)
            {
                targetId = _tourStops[CurrentTourIndex].DeviceOrNodeId;
            }
            else if (substationController != null)
            {
                LabScenarioEngine lab = substationController.LabEngine;
                if (lab.ActiveScenario != LabScenarioId.Sandbox && !lab.IsLabComplete && lab.CurrentStep != null)
                {
                    targetId = lab.CurrentStep.FocusDeviceId;
                }
            }

            if (string.IsNullOrEmpty(targetId) || !TryGetTargetPosition(targetId, out Vector3 targetPos))
            {
                pointerBeam.enabled = false;
                return;
            }

            Vector3 startPos = beamEmitter != null ? beamEmitter.position : transform.position;
            pointerBeam.enabled = true;
            pointerBeam.SetPosition(0, startPos);
            pointerBeam.SetPosition(1, targetPos);
        }

        private bool TryGetTargetPosition(string id, out Vector3 pos)
        {
            if (!string.IsNullOrEmpty(id) && _waypoints.TryGetValue(id, out Transform wp) && wp != null)
            {
                pos = wp.position;
                return true;
            }

            if (substationController != null && substationController.TryGetEquipmentPosition(id, out pos))
            {
                return true;
            }

            pos = Vector3.zero;
            return false;
        }

        private void RebuildWaypointMap()
        {
            _waypoints.Clear();
            if (waypointIds == null || waypointTransforms == null) return;

            int len = Mathf.Min(waypointIds.Length, waypointTransforms.Length);
            for (int i = 0; i < len; i++)
            {
                if (!string.IsNullOrEmpty(waypointIds[i]) && waypointTransforms[i] != null)
                {
                    _waypoints[waypointIds[i]] = waypointTransforms[i];
                }
            }
        }

        private void CloneMaterials()
        {
            if (visorRenderer != null && visorRenderer.sharedMaterial != null)
            {
                _visorMatInstance = new Material(visorRenderer.sharedMaterial);
                visorRenderer.sharedMaterial = _visorMatInstance;
            }

            if (hoverGlowRenderer != null && hoverGlowRenderer.sharedMaterial != null)
            {
                _glowMatInstance = new Material(hoverGlowRenderer.sharedMaterial);
                hoverGlowRenderer.sharedMaterial = _glowMatInstance;
            }

            if (pointerBeam != null && pointerBeam.sharedMaterial != null)
            {
                _beamMatInstance = new Material(pointerBeam.sharedMaterial);
                pointerBeam.sharedMaterial = _beamMatInstance;
            }
        }

        private void ApplyMoodVisuals(VisorMood mood)
        {
            Color c = CyanColor;
            if (mood == VisorMood.WarningAmber) c = AmberColor;
            else if (mood == VisorMood.FaultRed) c = RedColor;

            SetMatColor(_visorMatInstance, c, 1.5f);
            SetMatColor(_glowMatInstance, c, 1.2f);
            SetMatColor(_beamMatInstance, c, 1.6f);

            if (statusLight != null)
            {
                statusLight.color = c;
            }

            if (pointerBeam != null)
            {
                pointerBeam.startColor = c;
                pointerBeam.endColor = new Color(c.r, c.g, c.b, 0.35f);
            }
        }

        private static void SetMatColor(Material mat, Color color, float emissionScale)
        {
            if (mat == null) return;
            mat.SetColor(BaseColorId, color);
            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(EmissionColorId, color * emissionScale);
        }

        private void CreateInputActions()
        {
            _toggleDroneAction = new InputAction("GuideDroneToggle", InputActionType.Button);
            _toggleDroneAction.AddBinding("<Keyboard>/t");
            _toggleDroneAction.performed += OnToggleDronePerformed;

            _toggleTourAction = new InputAction("GuideDroneTour", InputActionType.Button);
            _toggleTourAction.AddBinding("<Keyboard>/g");
            _toggleTourAction.performed += OnToggleTourPerformed;

            _nextStopAction = new InputAction("GuideDroneNext", InputActionType.Button);
            _nextStopAction.AddBinding("<Keyboard>/n");
            _nextStopAction.performed += OnNextStopPerformed;

            _repeatHintAction = new InputAction("GuideDroneRepeat", InputActionType.Button);
            _repeatHintAction.AddBinding("<Keyboard>/r");
            _repeatHintAction.performed += OnRepeatHintPerformed;

            _askDroneAction = new InputAction("GuideDroneAsk", InputActionType.Button);
            _askDroneAction.AddBinding("<Keyboard>/q");
            _askDroneAction.performed += OnAskDronePerformed;
        }

        private static void DisposeInputAction(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action == null) return;
            action.performed -= handler;
            action.Dispose();
        }

        private void BuildAudioClips()
        {
            const int sampleRate = 22050;

            // 1.0 s seamless looping ducted-rotor hover hum
            int humSamples = sampleRate;
            float[] humData = new float[humSamples];
            for (int i = 0; i < humSamples; i++)
            {
                float t = (float)i / sampleRate;
                float lfo = 0.85f + (0.15f * Mathf.Sin(2f * Mathf.PI * 6f * t));
                float carrier = Mathf.Sin(2f * Mathf.PI * 132f * t) * 0.55f +
                                Mathf.Sin(2f * Mathf.PI * 264f * t) * 0.22f;
                humData[i] = carrier * lfo * 0.14f;
            }
            _hoverHumClip = AudioClip.Create("DroneHoverHum", humSamples, 1, sampleRate, false);
            _hoverHumClip.SetData(humData, 0);

            _chirpNextClip = BuildChirpClip("DroneChirpNext", sampleRate, new[] { 660f, 990f }, 0.09f);
            _chirpCompleteClip = BuildChirpClip("DroneChirpComplete", sampleRate, new[] { 587f, 880f, 1174f }, 0.10f);
            _chirpAlertClip = BuildChirpClip("DroneChirpAlert", sampleRate, new[] { 520f, 360f }, 0.13f);
        }

        private static AudioClip BuildChirpClip(string clipName, int sampleRate, float[] freqs, float noteSeconds)
        {
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteSeconds));
            int totalSamples = noteSamples * freqs.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float u = (float)i / noteSamples;
                    float env = Mathf.Sin(Mathf.PI * u);
                    float t = (float)i / sampleRate;
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.22f;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void PlayChirp(AudioClip clip)
        {
            if (chirpAudioSource != null && clip != null)
            {
                chirpAudioSource.PlayOneShot(clip, 0.75f);
            }
        }

        private static int CountCompletedSteps(LabScenarioEngine lab)
        {
            int count = 0;
            for (int i = 0; i < lab.Steps.Count; i++)
            {
                if (lab.Steps[i].IsCompleted) count++;
            }
            return count;
        }

        private static int CountUnackedAlarms(AlarmAnnunciator annunciator)
        {
            int count = 0;
            for (int i = 0; i < annunciator.Tiles.Count; i++)
            {
                if (annunciator.Tiles[i].State == AlarmState.ActiveUnacked) count++;
            }
            return count;
        }

        private static string GetLabStepVoiceClipId(LabScenarioId scenario, int stepIndex)
        {
            switch (scenario)
            {
                case LabScenarioId.Lab1SafeIsolationN1:
                    return $"lab1_step{stepIndex}";
                case LabScenarioId.Lab2VoltageAndPowerFactor:
                    return $"lab2_step{stepIndex}";
                case LabScenarioId.Lab3ThermalAndProtection:
                    return $"lab3_step{stepIndex}";
                case LabScenarioId.Lab4ParallelSynchrocheck:
                    return $"lab4_step{stepIndex}";
                default:
                    return null;
            }
        }

        private static string GetInterlockVoiceClipId(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "alert_interlock";
            if (reason.IndexOf("ANSI 25", StringComparison.OrdinalIgnoreCase) >= 0) return "alert_25_sync";
            if (reason.IndexOf("125 V DC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                reason.IndexOf("DC-MAIN", StringComparison.OrdinalIgnoreCase) >= 0) return "alert_72_dc";
            return "alert_interlock";
        }

        private static string GetFaultVoiceClipId(FaultType faultType)
        {
            switch (faultType)
            {
                case FaultType.TransformerDifferential87T: return "alert_87t";
                case FaultType.BuchholzTrip63: return "alert_63_buchholz";
                case FaultType.UndervoltageTrip27: return "alert_27_59";
                default: return "alert_5051";
            }
        }

        private static string GetAlarmVoiceClipId(string ansiCode)
        {
            switch (ansiCode)
            {
                case "87T": return "alert_87t";
                case "50/51": return "alert_5051";
                case "25": return "alert_25_sync";
                case "63": return "alert_63_buchholz";
                case "27":
                case "59": return "alert_27_59";
                case "72": return "alert_72_dc";
                case "49": return "alert_thermal";
                default: return "alert_interlock";
            }
        }

        private static string BuildInterlockExplanation(InterlockResult result)
        {
            string r = result.Reason ?? string.Empty;
            if (r.IndexOf("ANSI 25", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LocalizationManager.Get("drone.interlock.ansi25");
            }
            if (r.IndexOf("LOTO", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LocalizationManager.Format("drone.interlock.loto", result.DeviceId);
            }
            if (r.IndexOf("Local", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("Remote", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LocalizationManager.Format("drone.interlock.mode", result.DeviceId);
            }
            if (r.IndexOf("125 V DC", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("DC-MAIN", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LocalizationManager.Get("drone.interlock.dc_lost");
            }
            if (r.IndexOf("load", StringComparison.OrdinalIgnoreCase) >= 0 || r.IndexOf("breaker", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LocalizationManager.Format("drone.interlock.load_break", result.DeviceId);
            }

            return string.IsNullOrEmpty(r)
                ? LocalizationManager.Format("drone.interlock.generic", result.DeviceId)
                : r;
        }

        private static string BuildAlarmExplanation(AlarmTile tile)
        {
            switch (tile.AnsiCode)
            {
                case "50/51":
                    return LocalizationManager.Get("drone.alarm.5051");
                case "87T":
                    return LocalizationManager.Get("drone.alarm.87t");
                case "63":
                    return LocalizationManager.Get("drone.alarm.63");
                case "25":
                    return LocalizationManager.Get("drone.alarm.25");
                case "27":
                    return LocalizationManager.Get("drone.alarm.27");
                case "59":
                    return LocalizationManager.Get("drone.alarm.59");
                case "72":
                    return LocalizationManager.Get("drone.alarm.72");
                default:
                    return string.IsNullOrEmpty(tile.DetailMessage)
                        ? LocalizationManager.Get("drone.alarm.generic")
                        : tile.DetailMessage;
            }
        }
    }
}
