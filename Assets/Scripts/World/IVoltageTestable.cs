using SELab.Sim;

namespace SELab.World
{
    /// <summary>
    /// Contract for conductors, buses, and terminals testable by the Voltage Detector (Hot Stick).
    /// </summary>
    public interface IVoltageTestable
    {
        string NodeId { get; }

        EnergizationState GetEnergizationState();
    }
}
