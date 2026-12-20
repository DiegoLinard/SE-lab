# SE-Lab — 69/13.8 kV Electrical Substation Simulator

**SE-Lab** is an interactive 3D electrical substation simulation built in **Unity (URP)** and **C#** for electrical engineering training and exploration. Walk through a 69/13.8 kV switchyard and Control House, operate breakers and disconnectors under real safety interlocks, inspect live electrical telemetry, and interact with a bilingual (**EN / PT-BR**) voice-guided drone.

<!-- Drop 2–3 screenshots into docs/images/ and uncomment:
![Switchyard Overview](docs/images/switchyard.png)
![Control House Interior](docs/images/control-house.png)
![Guide Drone Inspection](docs/images/guide-drone.png)
-->

---

## Key Features

### 69/13.8 kV Switchyard
* **69 kV Incoming & Switching:** Galvanized take-off portals (`LINE 1` / `LINE 2`), catenary conductors, vertical-break disconnectors (`89-L1`, `89-L2`), bus sectionalizer (`89-S`), circuit breakers (`52-L1`, `52-L2`), and earthing switches (`89G-HV1`, `89G-HV2`).
* **Transformation:** Dual 69/13.8 kV power transformers (`TR-1`, `TR-2`) with On-Load Tap Changers (OLTC), oil-containment bunds, and a reinforced concrete fire/blast wall.
* **13.8 kV Distribution & Auxiliary Power:** Rigid tubular aluminum main buses (`BUS_A_13KV`, `BUS_B_13KV`) with Hot-Stick test stubs, bus-tie and feeder breakers (`52-T1`, `52-T2`, `52-T`, `52-F1`–`52-F4`), switched capacitor bank (`CapBank_13kV` / `52-F3`), and station auxiliary transformer (`AuxTx_13kV` / `NODE_F4_AUX`).

### Tier 1 Control House
* **Operator Consoles (`ControlPanel_1`–`4`):** Interactive local/remote switching, OLTC tap regulation, alarm annunciator, interlock status, and fault testing.
* **Protection Relay Racks (`BAY 1`–`4`):** Four 19-inch `RelayRack_19in` cabinets with live status/trip indicators wired to the substation protection system (`50/51`, `87T`, `25` Synchrocheck).
* **125 V DC Station System:** `DC-MAIN` breaker, two-tier 12-cell `BatteryRack_125VDC`, and `BatteryCharger_125V` whose float/alarm indicators respond live to auxiliary AC status (`52-F4` / `AuxTx_13kV`).

### Engineering Tools & Overlays
* **Field Tools:** Hands (`[1]`), Hot Stick voltage verification (`[2]`), Lockout/Tagout (`[L]`), and Local/Remote switching (`[M]`).
* **Diagnostic Views:** Single-Line Diagram (`[Tab]` / `[3]`), Thermal IR (`[4]`), Phasor diagram (`[5]`), X-Ray energization view (`[X]`), Equipment Nameplate Info (`[I]`), and Guided Labs (`[F1]`).

### Voice-Enabled Guide Drone
* **3-State Controller:** `Dismissed`, `ProctorFollow` (shoulder-follow + lab proctor + automatic Focus Mode retreat), and `GuidedTour`.
* **17-Stop Power-Flow Tour (`[G]`):** Guides the player from 69 kV incoming portals through the 13.8 kV yard and into the Control House using doorway transit routing to avoid wall and cable-tray clipping.
* **On-Demand `[Q]` Ask Drone:** Aim at any yard or Control House asset and press `[Q]`—the drone flies to a clean vantage point, locks its scanner beam on the equipment, displays live telemetry, and speaks both an engineering explanation and its real-time operating status.

### Full Bilingual Support (`en-US` & `pt-BR`)
* Live language switching from both the **Main Menu** and **Pause Menu** without reloading the scene.
* Powered by a custom `LocalizationManager` reading UTF-8 JSON string tables (`Assets/Resources/Localization/en.json` and `pt-br.json`), covering menus, HUDs, Control House panels, 3D world labels, labs, and Guide Drone subtitles.
* Parallel offline **English** and **Brazilian Portuguese** voice packs for `GuideDroneVoicePlayer` with automatic locale-aware duration timing.

---

## Controls

| Key | Action |
|---|---|
| `WASD` / Mouse | Move & Look |
| `Left Click` | Operate / Interact / Focus Control Panel |
| `[1]` | Equip Hands |
| `[2]` | Equip Hot Stick (voltage check on `TestStub`s) |
| `[Tab]` / `[3]` | Toggle Single-Line Diagram (SLD) |
| `[4]` | Toggle Thermal IR Mode |
| `[5]` | Toggle Phasor Diagram |
| `[X]` | Toggle X-Ray View |
| `[L]` | Apply / Remove LOTO Padlock |
| `[M]` | Switch Local / Remote Mode |
| `[I]` | Equipment Info / Nameplate |
| `[F1]` | Open Guided Labs |
| `[T]` | Summon / Dismiss Guide Drone |
| `[Q]` | Ask Drone (explain aimed equipment + live status) |
| `[G]` | Start / Toggle Guided Tour |
| `[N]` / `[R]` | Next Tour Stop / Repeat Hint |
| `Esc` | Pause Menu (includes EN / PT-BR language toggle) |

---

## Architecture & Development Workflow

* **Engine:** Unity (URP) — *tested on Unity `<6.7>`*
* **3D Hero Assets:** Procedural Blender Python scripts (`RelayRack_19in`, `BatteryCharger_125V`, `AuxTx_13kV`, `BusSupport_13kV`, etc.) exported as FBX prefabs.
* **Procedural Scene Assembly:** Scenes are generated from C# builders (`GreyboxSubstationSlice2Builder.cs`) rather than hand-edited in the hierarchy.

### Opening & Rebuilding Locally
1. Clone the repository and open the root folder in Unity Hub.
2. Wait for Unity to import packages, assets, and localized audio clips.
3. After modifying builder scripts or prefabs, rebuild scenes via:
   **`Tools -> SE-Lab -> Build All Scenes`**
   *(Avoid manually editing `.unity` scene files directly so changes stay reproducible.)*

### Core Scripts
* `SubstationController.cs` — Electrical topology, energization solver, interlocks, OLTC taps, protection events, and lab state.
* `GreyboxSubstationSlice2Builder.cs` — Procedural switchyard, Control House interior, waypoints, and `DroneExplainableEquipment` tagging.
* `ControlPanel3D.cs` — Interactive Control House console UIs and live telemetry panels.
* `GuideDroneController.cs` & `GuideDroneVoicePlayer.cs` — 3-state drone controller, doorway routing, `[Q]` inspection, and locale-aware sequential voice playback.
* `LocalizationManager.cs` — Runtime EN/PT-BR JSON localization engine with `OnLanguageChanged` live refresh.

---

## Roadmap (Future Ideas)
* Stateful ANSI protection engine (`51` IEC/IEEE inverse-time curves, latched `86` lockout relays, `50BF` breaker failure, and `74TC` DC trip-coil supervision).
* Additional guided lab scenarios (zero-outage `TR-1` LOTO transfer, `50BF` stuck-breaker recovery, and Volt/VAR capacitor bank optimization).
* Standalone Windows build release via GitHub Releases.
