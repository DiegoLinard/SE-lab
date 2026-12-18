# SPEC.md — SE-Lab 69/13.8 kV Interactive Substation

## Vision
A 3D first-person virtual electrical substation laboratory built for Electrical Engineering students. The core priority is tactile, authentic **player-to-substation interaction** paired with immediate visual, audio, and electrical feedback.

## Target Substation: SE-Lab 69/13.8 kV (Hypothetical Reference Station)
- **Full Vision:** Dual-transformer (2x 10 MVA, 69/13.8 kV, Dyn1, Z = 7.5%), sectionalized 13.8 kV bus with bus-tie breaker (`52-T`), 4 feeders (urban, industrial, capacitor bank, auxiliary DC/AC), and Control House.
- **Slice 1 (MVP Scope):** Left Half only (`L1` -> `TR-1` -> `Bus A` -> `F1` + Control House) built with greybox primitives to prove the entire interaction and simulation loop before 3D art.

## Folder Structure
Assets/
├── Materials/          # Color-coded greybox & energization shader materials
├── Prefabs/            # Modular yard equipment & control panels
├── Scenes/
│   └── Substation_Slice1.unity
└── Scripts/
    ├── Sim/            # Pure C# (NO UnityEngine): Graph, Interlocks, Power Flow
    ├── World/          # SubstationController, Breaker3D, Disconnector3D, Transformer3D, ControlPanel3D
    ├── Player/         # FirstPersonController, PlayerInteractor, FocusCameraController, ToolManager
    ├── UI/             # InteractionHUD, NameplateModal, TabletSLD, FaultReportModal
    └── Editor/         # GreyboxSubstationBuilder.cs (spawns & wires Slice 1 scene)

## Slice 1 Electrical Topology
### Nodes (`BusNode`)
- `SRC_69KV`: Incoming 69 kV grid source (1.00 pu, 69.0 kV nominal)
- `NODE_HV_LINE`: Between `89-L1` and `52-L1`
- `NODE_TR1_HV`: Transformer primary terminal (between `52-L1` and `TR-1`, connects to `89G-HV`)
- `BUS_A_13KV`: 13.8 kV Bus A (fed by `TR-1` secondary through `52-T1`)
- `NODE_F1_LOAD`: Urban Feeder 1 load terminal (4.5 MW, 0.90 PF lagging)
- `GND`: Earth ground reference

### Switchable & Active Devices
- `89-L1` (Disconnector / Isolator): Connects `SRC_69KV` <-> `NODE_HV_LINE`. No arc-interruption rating.
- `52-L1` (69 kV SF6 Circuit Breaker): Connects `NODE_HV_LINE` <-> `NODE_TR1_HV`. Interrupts load/fault current.
- `89G-HV` (69 kV Earthing Switch): Connects `NODE_TR1_HV` <-> `GND`.
- `TR-1` (10 MVA, 69/13.8 kV, Dyn1, Z=7.5%): Connects `NODE_TR1_HV` <-> `BUS_A_13KV` (via `52-T1`). Includes OLTC (+/-10% in 1.25% steps, taps -8 to +8).
- `52-T1` (13.8 kV Transformer Breaker): Connects `TR-1` secondary <-> `BUS_A_13KV`.
- `52-F1` (13.8 kV Feeder 1 Breaker): Connects `BUS_A_13KV` <-> `NODE_F1_LOAD`.

## Interlock & Fault Rules
Simulation supports a toggleable **`InterlocksEnabled`** mode (default `true`; students can disable it in Sandbox Mode to observe real failure modes):
1. **Disconnector Under Load (`89-L1`):** Blocked if `52-L1` is CLOSED (or current > 0.5 A). If bypassed under load -> triggers `FaultType.ArcFlashDisconnector`, trips `52-L1`, and raises an educational post-mortem event.
2. **Ground Switch on Live Bus (`89G-HV`):** Blocked unless `89-L1`, `52-L1`, and `52-T1` are OPEN. If bypassed while `NODE_TR1_HV` is energized -> triggers `FaultType.BoltedGroundFault`, trips upstream breaker, and logs post-mortem.
3. **Closing Breaker onto Ground (`52-L1`):** Blocked if `89G-HV` is CLOSED. If bypassed -> triggers `FaultType.BoltedGroundFault` and instant trip.

## Core Interaction Model
- **Tool 1 — Hands:** Toggle switches, operate manual cranks, open cabinet doors, press control panel buttons.
- **Tool 2 — Voltage Detector (Hot Stick):** Point at any bus/conductor to test live vs. de-energized (audible beep + red/green indicator).
- **Tool 3 — Engineering X-Ray Toggle (`X` key):** Color-codes 3D conductors live: Red = 69 kV Live, Amber = 13.8 kV Live, Blue = De-energized, Green = Grounded.
- **Focus / Zoom Mode:** Interacting with the Control Panel smoothly tweens the camera to a fixed viewpoint and unlocks the cursor so the player can click individual Trip/Close buttons, OLTC Tap Up/Down buttons, and read live kV/A/MW displays. `Esc` or `RMB` exits Focus Mode.
- **Nameplate Inspection (`I` key while aiming):** Displays equipment nameplate specs ($S_n$, voltage ratio, $Z\%$, ANSI code) and a short EE note.

## Slice 1 Definition of Done
1. Player spawns in a greybox 69/13.8 kV yard with `89-L1`, `52-L1`, `89G-HV`, `TR-1`, `52-T1`, `52-F1`, conductors, and a Control House panel.
2. Player can execute a full safe isolation sequence for `TR-1` (Open `52-F1` / `52-T1` -> Open `52-L1` -> Open `89-L1` -> Verify dead with Voltage Detector -> Close `89G-HV`).
3. Adjusting `TR-1` OLTC tap on the control panel visibly updates `BUS_A_13KV` voltage in real time.
4. Toggling `InterlocksEnabled = false` and opening `89-L1` under load triggers a visible/logged Arc Flash fault report explaining why disconnectors cannot break load current.

---

## Slice 2 — Full Dual-Transformer Substation (69/13.8 kV)
Slice 2 expands the station from the single-bay MVP to the full reference 69/13.8 kV dual-transformer substation while keeping `SubstationFactory.CreateSlice1Station()` intact for Slice 1 compatibility.

### Slice 2 Electrical Topology (`SubstationFactory.CreateSlice2Station()`)
- **69 kV HV Side:**
  - Incoming grid sources: `SRC_69KV_1` and `SRC_69KV_2` (1.00 pu, 69.0 kV nominal)
  - Incoming line disconnectors: `89-L1` (`SRC_69KV_1` <-> `NODE_HV_LINE_1`), `89-L2` (`SRC_69KV_2` <-> `NODE_HV_LINE_2`)
  - 69 kV bus sectionalizer disconnector: `89-S` (`NODE_HV_LINE_1` <-> `NODE_HV_LINE_2`, default `Open`)
  - 69 kV SF6 circuit breakers: `52-L1` (`NODE_HV_LINE_1` <-> `NODE_TR1_HV`), `52-L2` (`NODE_HV_LINE_2` <-> `NODE_TR2_HV`)
  - 69 kV earthing switches: `89G-HV1` (`NODE_TR1_HV` <-> `GND`), `89G-HV2` (`NODE_TR2_HV` <-> `GND`)
- **Transformers:**
  - `TR-1` and `TR-2`: Each 10 MVA, 69/13.8 kV, Dyn1, Z = 7.5%, X/R = 10, OLTC taps `-8` to `+8` at `1.25%/step`
- **13.8 kV MV Side & Four Feeders:**
  - `52-T1` (`NODE_TR1_LV` <-> `BUS_A_13KV`), `52-T2` (`NODE_TR2_LV` <-> `BUS_B_13KV`), Bus-Tie Breaker `52-T` (`BUS_A_13KV` <-> `BUS_B_13KV`, default `Open`)
  - `52-F1` (`BUS_A_13KV` <-> `NODE_F1_LOAD`): Urban Load (4.5 MW, 0.90 PF lagging)
  - `52-F2` (`BUS_B_13KV` <-> `NODE_F2_LOAD`): Industrial Load (5.5 MW, 0.78 PF lagging)
  - `52-F3` (`BUS_B_13KV` <-> `NODE_F3_CAP`): Switched Capacitor Bank (-2.4 Mvar capacitive compensation, default `Open`)
  - `52-F4` (`BUS_A_13KV` <-> `NODE_F4_AUX`): Auxiliary Services (0.15 MW, 0.95 PF lagging)
- **125 V DC Control Bus:**
  - `DC-MAIN` (`SRC_DC_125V` <-> `BUS_DC_125V`, default `Closed`): When `Open`, `IsDcControlPowerAvailable` becomes `false` and all electrical `52-*` circuit breaker operations are blocked (even if `InterlocksEnabled` is `false`), while manual air-break disconnectors (`89-*`, `89G-*`) remain locally operable.

### Slice 2 Physics & Interlock Rules
1. **Independent Dual-Bus Mode (`52-T` Open):** `BUS_A_13KV` and `BUS_B_13KV` solve independently via radial impedance voltage drop.
2. **$N-1$ Single-Transformer Transfer (`52-T` Closed, one transformer offline):** The remaining transformer carries the combined load of all closed feeders, reporting >100% overload if `F1 + F2` exceed 10 MVA without reactive compensation.
3. **Parallel Transformer Mode (`52-T` Closed, both `TR-1` and `TR-2` online):** Active and reactive loads split equally between `TR-1` and `TR-2`, and any OLTC tap mismatch computes circulating reactive current $I_{\text{circ}}$ based on $\Delta V_{\text{tap}} / (Z_1 + Z_2)$.
4. **Capacitor Bank (`52-F3`):** Closing `52-F3` subtracts 2.4 Mvar from net reactive demand on its bus (or unified bus), improving power factor, boosting bus voltage, and reducing transformer current/loading.
5. **Symmetrical Interlocks & `89-S`:** All Bay 1 rules (`89-L1`, `52-L1`, `89G-HV1`) apply symmetrically to Bay 2 (`89-L2`, `52-L2`, `89G-HV2`), and `89-S` is blocked if operating it would break or make significant load current (> 0.5 A).

---

## Slice 3 — Thermal & Phasor Telemetry, LOTO, Local/Remote & Live 2D Field Tablet SLD
- **Thermal Modeling (`ThermalModel`, `SubstationEngine.StepThermal`):** Tracks smooth exponential approach temperatures (ambient `28 °C`) for `TR-1` / `TR-2` (Top-Oil and Hot-Spot driven by $I^2R$ loading %, triggering `IsThermalWarning` > `95 °C` on overload) and for every `SwitchDevice` / `BusNode`, including a `HasLooseClampFault` flag (enabled on `89-L2` in Slice 2) that produces a `+45 °C` hotspot under load.
- **3-Phase Phasor Telemetry (`PhasorReading`):** Computes live $V_A, V_B, V_C$ and $I_A, I_B, I_C$ magnitudes and phase angles, capturing the $-30^\circ$ (`Dyn1`) phase shift from 69 kV primary to 13.8 kV secondary buses as well as lagging inductive vs. leading capacitive feeder angles.
- **LOTO Padlocks (`IsLockedOut`):** `RequestLotoToggle(deviceId)` applies a padlock ONLY when a switch is `Open` (or `Closed` on an `EarthingSwitch` to lock protective grounds in place) and non-bypassably blocks all switching while locked (`[L]` in yard).
- **Local/Remote Control (`ControlMode`, `OperationOrigin`):** Circuit breakers (`52-*`) default to `Remote` (operable from Control House panels, blocked from the yard unless toggled to `Local` via `[M]` or panel button).
- **Live 2D Field Tablet SLD (`Tab` or `3`):** Opens a read-only uGUI Single-Line Diagram showing live energization colors, switch open/closed states, yellow LOTO badges, `LOC/REM` tags, and a clickable right-side Live Telemetry Inspector (kV/pu, A, MW/Mvar, PF, °C, Dyn1 phasor angles, and nameplate).
- **Tool 4 — Thermal IR Camera (`4` key):** RenderGraph-safe Ironbow false-color material override driven by live component temperatures (`ThermalVisionController` + `ThermalCameraHUD`), highlighting `89-L2` loose-clamp hotspots and overloaded transformers (`HOTSPOT DETECTED >= 70 °C`).
- **Tool 5 — Clamp Meter / 3-Phase Phasor Probe (`5` key):** Non-blocking right-hand oscilloscope & polar phasor diagram (`PhasorProbeHUD`) plotting live 60 Hz A/B/C waveforms, voltage/current vectors (`Dyn1` `-30°` shift, lagging vs. leading PF angle), and pin/unpin (`LMB`/`E`).

---

## Slice 4 — ANSI Protection Relays, Alarm Annunciator & Structured EE Labs
- **ANSI Protection Relays (`ProtectionRelayEngine`, `AlarmAnnunciator`):**
  - `50/51` (Instantaneous/Time Overcurrent): Trips `52-F1`, `52-F2`, `52-L1`, or `52-L2` on injected overcurrent faults.
  - `87T` (Transformer Differential): Trips both HV and LV breakers (`52-L1+52-T1` or `52-L2+52-T2`) and locks out the transformer on injected internal winding faults.
  - `27/59` (Under/Overvoltage): Alarms `< 0.92 pu` or `> 1.06 pu` on energized 13.8 kV buses (critical trip `< 0.85 pu`).
  - `25` (Synchrocheck on `52-T`): Blocks closing `52-T` to parallel two live buses if $|\Delta V| > 3.5\%$ (> 2 OLTC tap steps).
  - `63` (Buchholz Gas/Pressure): Alarms at transformer hot-spot `>= 95 °C` and trips on heavy internal gas/winding faults.
- **Control House Panel 4 (`ProtectionAndAnnunciator`):** 10-tile backlit Alarm Annunciator grid (`ActiveUnacked` flashing, `ActiveAcked` steady, `Cleared`, `Normal`), `ACK ALARMS`, `RESET TARGETS`, live ANSI 25 $\Delta V\%$ readout, and Sandbox Fault Injection buttons.
- **Structured EE Labs (`LabScenarioEngine`, `F1` Lab Selector & Top-Right Checklist):**
  1. **Lab 1 — Safe N-1 Isolation & Grounding (TR-1)**
  2. **Lab 2 — Peak Voltage & Power Factor Regulation**
  3. **Lab 3 — Thermal & Protection Fault Hunting**
  4. **Lab 4 — Parallel Operation & Synchrocheck (ANSI 25)**
- **Interactive Flying Guide Drone (`GuideDroneController`, `GuideDroneHUD`):**
  - Procedural flying drone with hover bob, mood-reactive visor (Cyan/Amber/Red), holographic pointer beam, and `AudioClip.Create` hover hum + robotic chirps.
  - Controls (`UnityEngine.InputSystem`, modal-guarded): `[T]` Summon/Dismiss, `[G]` Toggle 11-stop power-flow Guided Tour / Proctor Follow, `[N]` Next Tour Stop, `[R]` Repeat / Hint.
  - Subscribes to `LabScenarioEngine`, `InterlockEngine`, `FaultEvent`, and `AlarmAnnunciator` to point out lab objectives and explain interlock blocks, faults, and relay trips in plain EE terms.

---

## Slice 5A — Visual & Lighting Polish, Main Menu, Pause/Settings & Build Setup
- **Procedural PBR Textures (`SubstationArtAssets`):** Generates tileable `.png` textures under `Assets/Textures/` (`T_SwitchyardGravel`, `T_WeatheredConcrete`, `T_GalvanizedSteel`, `T_SafetyStripe`, `T_ControlFloor`) bound to URP Lit materials.
- **3D Substation Visuals & Daylight Lighting (`GreyboxSubstationSlice2Builder`):**
  - Transformers (`TR-1`, `TR-2`): oil containment gravel pit curbing + safety apron, conservator expansion tank + Buchholz relay pipe/housing, 6-fin side radiator arrays, stacked-shed porcelain HV/LV bushings.
  - Switchgear & Gantries: stacked porcelain insulator sheds, gantry diagonal lattice bracing, yellow/black breaker bay safety striping, `69 kV DANGER` / `13.8 kV CAUTION` warning signs, perimeter concrete curb, Control House roof fascia, window mullions, and ceiling LED strips.
  - Warm daylight directional light + `AmbientMode.Trilight` + lightweight `Skybox/Procedural` + subtle exponential fog.
- **Front-End Main Menu & Pause/Settings (`SessionLaunchConfig`, `MainMenuUI`, `PauseMenuUI`, `MainMenuSceneBuilder`):**
  - `Assets/Scenes/MainMenu.unity` (Build index 0) with **Start Guided Tour**, **Structured EE Labs (1–4)**, **Free Sandbox Mode**, **Controls & Safety Reference**, and **Quit**; `Assets/Scenes/Substation_Slice2.unity` (Build index 1).
  - `[Esc]` Pause & Settings Menu with live `Mouse Sensitivity` and `Master Volume` sliders persisted in `PlayerPrefs`, `Reset Station`, `Return to Main Menu`, and `Quit` — prioritized cleanly after Focus Mode and all blocking modals.

---

## Slice 5B Pass 1 — URP ACES/Bloom, PBR Normals, Prefab Override Hook & Offline Drone Voice
- **URP Post-Processing & PBR Normal Maps (`SubstationArtAssets`, `GreyboxSubstationSlice2Builder`):**
  - Procedural tangent-space normal maps (`_BumpMap`, `TextureImporterType.NormalMap`) for gravel, concrete, galvanized steel, and transformer painted steel (`T_TransformerPaint`), plus glossy porcelain (`0.84`) and metallic aluminum/copper contrast.
  - RenderGraph-safe built-in URP `VolumeProfile` (`Assets/Materials/SubstationPostProfile.asset`) with `TonemappingMode.ACES`, subtle `Bloom` (`threshold=1.15, intensity=0.28, scatter=0.65`), `ColorAdjustments` (`contrast=8, saturation=6`), and camera `renderPostProcessing = true`.
- **Equipment Prefab Override Hook (`EquipmentPrefabRegistry`, `Assets/Prefabs/Equipment/`):**
  - Optional hero prefab drop-in (`TR_69_13kV`, `CB_69kV`, `CB_13kV`, `DS_69kV`, `ES_69kV`, `CapBank_13kV`, `GuideDrone`) with standardized child anchor binding (`BladePivot_A/B/C`, `StatusLamp`, `LotoAnchor`, `ModeLedAnchor`, `MechFlag`, `OverloadBeacon`, `HV_Terminals`, `LV_Terminals`, `CapBus_Root`, `Visor`, `HoverGlow`, `BeamOrigin`) and seamless procedural fallback.
- **Tier 1 Offline Guide Drone Voice (`Tools/DroneVoice/`, `GuideDroneVoicePlayer`):**
  - `drone_voice_manifest.json` + `generate_drone_voice.py` (`edge-tts` `en-US-AndrewNeural`, optional `ffmpeg` compact-speaker EQ to mono `.ogg`, `.mp3` fallback) outputting to `Assets/Resources/Audio/DroneVoice/`.
  - `GuideDroneVoicePlayer` loads clips via `Resources.Load<AudioClip>` (failing silently if ungenerated), interrupts cleanly on rapid switching, ducks the drone hover hum to ~35% while speaking, and exposes a live `Drone Voice` slider (`0%–100%`) in `PauseMenuUI`.
