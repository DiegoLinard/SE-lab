# AGENTS.md — SE-Lab 69/13.8 kV (Unity 6)

## Tech Stack & Environment
- Engine: Unity 6 (URP / Universal 3D template), C# (.NET Standard 2.1).
- Input: Use the new `UnityEngine.InputSystem` package ONLY (do not use legacy `UnityEngine.Input`).
- UI: Use uGUI (`UnityEngine.UI`) + `TMPro` for HUD prompts, panels, and world-space labels.
- Architecture: Strict separation between pure C# electrical simulation (`Assets/Scripts/Sim/`) and Unity 3D/Visual MonoBehaviours (`Assets/Scripts/World/`, `Assets/Scripts/Player/`, `Assets/Scripts/UI/`).

## Hard Rules
1. **Pure Simulation Layer:** Scripts inside `Assets/Scripts/Sim/` MUST NOT import `UnityEngine`. They must be plain C# classes/structs/events so electrical logic stays testable and engine-independent.
2. **Never Hand-Edit Scene/Prefab YAML:** NEVER directly edit `.unity` or `.prefab` files as raw text. To generate or wire up greybox objects in a scene, create an Editor script under `Assets/Scripts/Editor/` exposed via `[MenuItem("Tools/SE-Lab/...")]`.
3. **Preserve `.meta` Files:** Never delete, move without updating, or ignore `.meta` files inside `Assets/`.
4. **Data-Driven Interaction:** All 3D interactive equipment must implement `IInteractable` and communicate intent to `SubstationController` rather than mutating electrical states directly.
5. **Small Verified Slices:** Implement one vertical feature at a time, keep methods concise, and verify compilation with zero warnings or errors before moving on.

## Coding Conventions
- Namespace root: `SELab` (sub-namespaces: `SELab.Sim`, `SELab.World`, `SELab.Player`, `SELab.UI`, `SELab.Editor`).
- One public type per file; filename must match class/interface name.
- Use C# events (`event Action<...>`) for state updates from `SubstationEngine` to Unity visuals/audio/UI.
