using SELab.Sim;

namespace SELab.World
{
    /// <summary>
    /// Contract for all 3D interactive equipment, doors, and control panels.
    /// </summary>
    public interface IInteractable
    {
        string GetInteractionPrompt(ToolType activeTool);

        void Interact(ToolType activeTool);

        /// <summary>
        /// Returns equipment nameplate data, or null for non-equipment objects (e.g., doors, panels).
        /// </summary>
        EquipmentNameplate GetNameplate();

        void SetHighlighted(bool highlighted);
    }
}
