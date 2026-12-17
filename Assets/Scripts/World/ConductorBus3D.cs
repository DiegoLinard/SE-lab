using SELab.Player;
using SELab.Sim;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Maps a 3D busbar/conductor mesh to a simulation BusNode and switches materials
    /// between normal aluminum and Engineering X-Ray energization colors.
    /// </summary>
    public sealed class ConductorBus3D : MonoBehaviour, IVoltageTestable
    {
        [SerializeField] private SubstationController substationController;
        [SerializeField] private ToolManager toolManager;
        [SerializeField] private string nodeId;
        [SerializeField] private Renderer[] conductorRenderers;
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material energized69kVMaterial;
        [SerializeField] private Material energized13kVMaterial;
        [SerializeField] private Material deEnergizedMaterial;
        [SerializeField] private Material groundedMaterial;

        public string NodeId => nodeId;

        private void Awake()
        {
            if (substationController == null)
            {
                substationController = FindFirstObjectByType<SubstationController>();
            }

            if (toolManager == null)
            {
                toolManager = FindFirstObjectByType<ToolManager>();
            }

            if (conductorRenderers == null || conductorRenderers.Length == 0)
            {
                conductorRenderers = GetComponentsInChildren<Renderer>();
            }
        }

        private void OnEnable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated += HandleGridUpdated;
                substationController.OnStationReset += HandleGridUpdated;
            }

            if (toolManager != null)
            {
                toolManager.OnXRayToggled += HandleXRayToggled;
                toolManager.OnToolChanged += HandleToolChanged;
            }
        }

        private void OnDisable()
        {
            if (substationController != null)
            {
                substationController.OnGridUpdated -= HandleGridUpdated;
                substationController.OnStationReset -= HandleGridUpdated;
            }

            if (toolManager != null)
            {
                toolManager.OnXRayToggled -= HandleXRayToggled;
                toolManager.OnToolChanged -= HandleToolChanged;
            }
        }

        private void Start()
        {
            RefreshVisual();
        }

        public void Configure(
            SubstationController controller,
            ToolManager tools,
            string busNodeId,
            Renderer[] renderers,
            Material normalMat,
            Material mat69kV,
            Material mat13kV,
            Material matDeEnergized,
            Material matGrounded)
        {
            substationController = controller;
            toolManager = tools;
            nodeId = busNodeId;
            conductorRenderers = renderers;
            normalMaterial = normalMat;
            energized69kVMaterial = mat69kV;
            energized13kVMaterial = mat13kV;
            deEnergizedMaterial = matDeEnergized;
            groundedMaterial = matGrounded;
        }

        public EnergizationState GetEnergizationState()
        {
            if (substationController == null || string.IsNullOrEmpty(nodeId))
            {
                return EnergizationState.DeEnergized;
            }

            return substationController.Engine.TryGetNode(nodeId, out BusNode node)
                ? node.State
                : EnergizationState.DeEnergized;
        }

        private void HandleGridUpdated(SubstationEngine engine)
        {
            RefreshVisual();
        }

        private void HandleXRayToggled(bool isXRayEnabled)
        {
            RefreshVisual();
        }

        private void HandleToolChanged(ToolType activeTool)
        {
            if (activeTool != ToolType.ThermalCamera)
            {
                RefreshVisual();
            }
        }

        private void RefreshVisual()
        {
            if (conductorRenderers == null || conductorRenderers.Length == 0)
            {
                return;
            }

            if (toolManager != null && toolManager.ActiveTool == ToolType.ThermalCamera)
            {
                return;
            }

            bool xRayOn = toolManager != null && toolManager.IsXRayEnabled;
            Material targetMat = xRayOn ? ResolveXRayMaterial(GetEnergizationState()) : normalMaterial;

            if (targetMat == null)
            {
                return;
            }

            for (int i = 0; i < conductorRenderers.Length; i++)
            {
                Renderer r = conductorRenderers[i];
                if (r != null)
                {
                    r.sharedMaterial = targetMat;
                }
            }
        }

        private Material ResolveXRayMaterial(EnergizationState state)
        {
            switch (state)
            {
                case EnergizationState.Energized69kV:
                    return energized69kVMaterial != null ? energized69kVMaterial : normalMaterial;
                case EnergizationState.Energized13kV:
                    return energized13kVMaterial != null ? energized13kVMaterial : normalMaterial;
                case EnergizationState.Grounded:
                    return groundedMaterial != null ? groundedMaterial : normalMaterial;
                case EnergizationState.DeEnergized:
                default:
                    return deEnergizedMaterial != null ? deEnergizedMaterial : normalMaterial;
            }
        }
    }
}
