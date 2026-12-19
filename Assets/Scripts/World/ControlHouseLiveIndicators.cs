using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Drives live status LEDs on Control House 19-inch relay racks and the 125 V DC battery charger
    /// using instanced runtime materials so shared .mat assets on disk are never mutated.
    /// </summary>
    public sealed class ControlHouseLiveIndicators : MonoBehaviour
    {
        public enum IndicatorRole
        {
            RelayRack,
            BatteryCharger
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color LedOffBase = new Color(0.10f, 0.11f, 0.12f, 1f);
        private static readonly Color LedOffEmission = Color.black;

        private static readonly Color GreenBase = new Color(0.10f, 0.90f, 0.28f, 1f);
        private static readonly Color GreenEmission = new Color(0.16f, 1.65f, 0.42f, 1f);

        private static readonly Color RedBase = new Color(0.96f, 0.14f, 0.10f, 1f);
        private static readonly Color RedEmission = new Color(1.85f, 0.18f, 0.12f, 1f);

        private static readonly Color AmberBase = new Color(0.98f, 0.66f, 0.10f, 1f);
        private static readonly Color AmberEmission = new Color(1.75f, 1.05f, 0.12f, 1f);

        [SerializeField] private SubstationController substationController;
        [SerializeField] private IndicatorRole role = IndicatorRole.RelayRack;
        [SerializeField] private Renderer primaryLedRenderer;
        [SerializeField] private Renderer alertLedRenderer;
        [SerializeField] private string[] watchedAlarmTileIds;
        [SerializeField] private string[] watchedBreakerIds;

        private Material _primaryMat;
        private Material _alertMat;

        private bool _normLit;
        private bool _tripSteady;
        private bool _tripFlashing;
        private bool _faultLatched;

        private bool _floatLit;
        private bool _chargerAlarmPulsing;

        public void ConfigureRelayRack(
            SubstationController controller,
            Renderer normLed,
            Renderer tripLed,
            string[] alarmTileIds,
            string[] breakerIds)
        {
            substationController = controller;
            role = IndicatorRole.RelayRack;
            primaryLedRenderer = normLed;
            alertLedRenderer = tripLed;
            watchedAlarmTileIds = alarmTileIds;
            watchedBreakerIds = breakerIds;
        }

        public void ConfigureBatteryCharger(
            SubstationController controller,
            Renderer floatLed,
            Renderer alarmLed)
        {
            substationController = controller;
            role = IndicatorRole.BatteryCharger;
            primaryLedRenderer = floatLed;
            alertLedRenderer = alarmLed;
            watchedAlarmTileIds = null;
            watchedBreakerIds = null;
        }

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
                substationController.OnAlarmsUpdated += HandleAlarmsUpdated;
                substationController.OnFaultTriggered += HandleFaultTriggered;
                substationController.OnStationReset += HandleStationReset;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnAlarmsUpdated -= HandleAlarmsUpdated;
                substationController.OnFaultTriggered -= HandleFaultTriggered;
                substationController.OnStationReset -= HandleStationReset;
            }
        }

        private void Start()
        {
            _primaryMat = CreateLedMaterialInstance(primaryLedRenderer);
            _alertMat = CreateLedMaterialInstance(alertLedRenderer);
            RefreshState();
            ApplyVisualsImmediate();
        }

        private void OnDestroy()
        {
            if (_primaryMat != null)
            {
                Destroy(_primaryMat);
                _primaryMat = null;
            }

            if (_alertMat != null)
            {
                Destroy(_alertMat);
                _alertMat = null;
            }
        }

        private void Update()
        {
            if (role == IndicatorRole.RelayRack && _tripFlashing && _alertMat != null)
            {
                bool on = (Mathf.FloorToInt(Time.time * 6f) % 2) == 0;
                SetLedVisual(_alertMat, on ? RedBase : LedOffBase, on ? RedEmission : LedOffEmission);
            }
            else if (role == IndicatorRole.BatteryCharger && _chargerAlarmPulsing && _alertMat != null)
            {
                float pulse = 0.55f + (0.45f * Mathf.Sin(Time.time * 7f));
                SetLedVisual(_alertMat, Color.Lerp(LedOffBase, AmberBase, pulse), AmberEmission * pulse);
            }
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            RefreshState();
            ApplyVisualsImmediate();
        }

        private void HandleAlarmsUpdated(AlarmAnnunciator annunciator)
        {
            RefreshState();
            ApplyVisualsImmediate();
        }

        private void HandleFaultTriggered(FaultEvent fault)
        {
            _faultLatched = true;
            RefreshState();
            ApplyVisualsImmediate();
        }

        private void HandleStationReset(SubstationEngine engine)
        {
            _faultLatched = false;
            RefreshState();
            ApplyVisualsImmediate();
        }

        private void RefreshState()
        {
            if (substationController == null)
            {
                return;
            }

            SubstationEngine engine = substationController.Engine;
            if (engine == null)
            {
                return;
            }

            if (role == IndicatorRole.RelayRack)
            {
                bool dcOk = engine.IsDcControlPowerAvailable;
                if (!dcOk)
                {
                    _normLit = false;
                    _tripSteady = false;
                    _tripFlashing = false;
                    return;
                }

                _normLit = true;
                _tripSteady = false;
                _tripFlashing = _faultLatched;

                AlarmAnnunciator ann = engine.Annunciator;
                if (ann != null)
                {
                    if (watchedAlarmTileIds != null && watchedAlarmTileIds.Length > 0)
                    {
                        for (int i = 0; i < watchedAlarmTileIds.Length; i++)
                        {
                            if (ann.TryGetTile(watchedAlarmTileIds[i], out AlarmTile tile))
                            {
                                if (tile.State == AlarmState.ActiveUnacked)
                                {
                                    _tripFlashing = true;
                                }
                                else if (tile.State == AlarmState.ActiveAcked || tile.State == AlarmState.Cleared)
                                {
                                    _tripSteady = true;
                                }
                            }
                        }
                    }
                    else
                    {
                        for (int i = 0; i < ann.Tiles.Count; i++)
                        {
                            AlarmState st = ann.Tiles[i].State;
                            if (st == AlarmState.ActiveUnacked)
                            {
                                _tripFlashing = true;
                            }
                            else if (st == AlarmState.ActiveAcked || st == AlarmState.Cleared)
                            {
                                _tripSteady = true;
                            }
                        }
                    }
                }

                if (watchedBreakerIds != null && watchedBreakerIds.Length > 0)
                {
                    bool anyAlarmPresent = ann != null && ann.HasAnyActiveOrCleared;
                    for (int i = 0; i < watchedBreakerIds.Length; i++)
                    {
                        if (engine.TryGetSwitch(watchedBreakerIds[i], out SwitchDevice sw))
                        {
                            if (sw.IsLockedOut || (!sw.IsClosed && anyAlarmPresent))
                            {
                                _tripSteady = true;
                            }
                        }
                    }
                }
            }
            else
            {
                bool acOk = engine.TryGetNode("NODE_F4_AUX", out BusNode auxNode)
                    ? auxNode.State == EnergizationState.Energized13kV
                    : engine.IsBatteryChargerEnergized;

                _floatLit = acOk;
                _chargerAlarmPulsing = !acOk;
            }
        }

        private void ApplyVisualsImmediate()
        {
            if (role == IndicatorRole.RelayRack)
            {
                if (_primaryMat != null)
                {
                    SetLedVisual(_primaryMat, _normLit ? GreenBase : LedOffBase, _normLit ? GreenEmission : LedOffEmission);
                }

                if (_alertMat != null && !_tripFlashing)
                {
                    SetLedVisual(_alertMat, _tripSteady ? RedBase : LedOffBase, _tripSteady ? RedEmission : LedOffEmission);
                }
            }
            else
            {
                if (_primaryMat != null)
                {
                    SetLedVisual(_primaryMat, _floatLit ? GreenBase : LedOffBase, _floatLit ? GreenEmission : LedOffEmission);
                }

                if (_alertMat != null && !_chargerAlarmPulsing)
                {
                    SetLedVisual(_alertMat, LedOffBase, LedOffEmission);
                }
            }
        }

        private static Material CreateLedMaterialInstance(Renderer r)
        {
            if (r == null)
            {
                return null;
            }

            Material source = r.sharedMaterial;
            if (source == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                source = new Material(shader);
            }

            Material instance = new Material(source);
            instance.name = $"{r.gameObject.name}_RuntimeInstance";
            instance.EnableKeyword("_EMISSION");
            r.material = instance;
            return instance;
        }

        private static void SetLedVisual(Material mat, Color baseColor, Color emissionColor)
        {
            mat.SetColor(BaseColorId, baseColor);
            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, baseColor);
            }
            mat.SetColor(EmissionColorId, emissionColor);
        }
    }
}
