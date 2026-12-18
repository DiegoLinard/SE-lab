SE-Lab 69/13.8 kV — Optional Equipment Hero Prefab Overrides
=============================================================

Drop custom 3D equipment prefabs into Assets/Prefabs/Equipment/ using these exact filenames.
When present, GreyboxSubstationSlice2Builder automatically instantiates the prefab instead of
procedural greybox geometry and wires SwitchEquipment3D / Transformer3D / ConductorBus3D / GuideDroneController.

Supported Prefab Names & Target Dimensions (Pivot at Ground Y = 0 for Yard Gear):
- TR_69_13kV.prefab   : Power Transformer (footprint ~4.8m x 4.0m, height ~4.0m)
- CB_69kV.prefab      : 69 kV SF6 Circuit Breaker (footprint ~4.6m x 2.2m, height ~3.4m)
- CB_13kV.prefab      : 13.8 kV MV Breaker Cubicle (footprint ~2.8m x 2.0m, height ~2.8m)
- DS_69kV.prefab      : 69 kV Center/Side-Break Disconnector (footprint ~4.6m x 2.2m, height ~3.4m)
- ES_69kV.prefab      : 69 kV Earthing Switch (footprint ~4.4m x 1.5m, height ~3.4m)
- CapBank_13kV.prefab : 2.4 Mvar Capacitor Bank Rack (footprint ~3.4m x 3.2m, height ~2.6m)
- GuideDrone.prefab   : Flying Guide Drone (diameter ~0.9m, centered pivot)

Optional Standardized Child Anchor Names (case-insensitive):
- BladePivot_A, BladePivot_B, BladePivot_C : Rotating knife/earthing blade pivots
- StatusLamp       : Renderer for Open (Green) / Closed (Red) status light
- LotoAnchor       : Transform where yellow LOTO padlock attaches (or padlock GameObject itself)
- ModeLedAnchor    : Renderer for Local/Remote indicator lamp on 52-* breakers
- MechFlag         : Transform for mechanical open/closed flag on 52-* breakers
- OverloadBeacon   : Renderer for Transformer overload warning lamp
- HV_Terminals     : Parent Transform of HV terminal/bushing meshes (for X-Ray + Hot Stick)
- LV_Terminals     : Parent Transform of LV terminal/bushing meshes (for X-Ray + Hot Stick)
- CapBus_Root      : Parent Transform of Capacitor Bank bus meshes (for X-Ray + Hot Stick)
- Visor            : Renderer for Guide Drone mood-reactive visor
- HoverGlow        : Renderer for Guide Drone emissive hover ring
- BeamOrigin       : Transform where the holographic LineRenderer pointer beam originates
