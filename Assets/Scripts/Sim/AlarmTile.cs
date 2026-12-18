using System;

namespace SELab.Sim
{
    /// <summary>
    /// Single backlit window on the Control House Alarm Annunciator.
    /// </summary>
    public sealed class AlarmTile
    {
        public string TileId { get; }
        public string AnsiCode { get; }
        public string Label { get; }
        public bool IsTripCritical { get; }

        public AlarmState State { get; internal set; }
        public bool ConditionActive { get; internal set; }
        public string DetailMessage { get; internal set; }

        public AlarmTile(string tileId, string ansiCode, string label, bool isTripCritical)
        {
            if (string.IsNullOrWhiteSpace(tileId))
            {
                throw new ArgumentException("TileId cannot be empty.", nameof(tileId));
            }

            TileId = tileId;
            AnsiCode = ansiCode ?? string.Empty;
            Label = label ?? tileId;
            IsTripCritical = isTripCritical;
            State = AlarmState.Normal;
            ConditionActive = false;
            DetailMessage = string.Empty;
        }
    }
}
