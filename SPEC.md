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
