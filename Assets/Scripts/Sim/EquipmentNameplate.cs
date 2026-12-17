using System;

namespace SELab.Sim
{
    /// <summary>
    /// Immutable electrical nameplate metadata for substation equipment.
    /// </summary>
    public sealed class EquipmentNameplate
    {
        public string EquipmentId { get; }
        public string DisplayName { get; }
        public string AnsiCode { get; }
        public string RatedVoltage { get; }
        public string RatedPowerOrCurrent { get; }
        public string ImpedanceSpec { get; }
        public string EngineeringNote { get; }

        public EquipmentNameplate(
            string equipmentId,
            string displayName,
            string ansiCode,
            string ratedVoltage,
            string ratedPowerOrCurrent,
            string impedanceSpec = "",
            string engineeringNote = "")
        {
            if (string.IsNullOrWhiteSpace(equipmentId))
            {
                throw new ArgumentException("Equipment ID cannot be empty.", nameof(equipmentId));
            }

            EquipmentId = equipmentId;
            DisplayName = displayName ?? string.Empty;
            AnsiCode = ansiCode ?? string.Empty;
            RatedVoltage = ratedVoltage ?? string.Empty;
            RatedPowerOrCurrent = ratedPowerOrCurrent ?? string.Empty;
            ImpedanceSpec = impedanceSpec ?? string.Empty;
            EngineeringNote = engineeringNote ?? string.Empty;
        }

        public string ToSummaryString()
        {
            string impedancePart = string.IsNullOrWhiteSpace(ImpedanceSpec) ? string.Empty : $" | {ImpedanceSpec}";
            string notePart = string.IsNullOrWhiteSpace(EngineeringNote) ? string.Empty : $" — {EngineeringNote}";
            return $"[{AnsiCode}] {EquipmentId} ({DisplayName}) | {RatedVoltage} | {RatedPowerOrCurrent}{impedancePart}{notePart}";
        }
    }
}
