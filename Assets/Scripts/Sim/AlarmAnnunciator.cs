using System;
using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Pure C# Control House Alarm Annunciator managing standard ISA-18.1 / ANSI alarm states.
    /// </summary>
    public sealed class AlarmAnnunciator
    {
        private readonly List<AlarmTile> _tiles = new List<AlarmTile>();
        private readonly Dictionary<string, AlarmTile> _tilesById = new Dictionary<string, AlarmTile>(StringComparer.Ordinal);

        public IReadOnlyList<AlarmTile> Tiles => _tiles;

        public bool HasAnyActiveUnacked
        {
            get
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    if (_tiles[i].State == AlarmState.ActiveUnacked)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public bool HasAnyActiveOrCleared
        {
            get
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    if (_tiles[i].State != AlarmState.Normal)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public event Action<AlarmAnnunciator> OnAlarmsUpdated;

        public AlarmAnnunciator()
        {
            AddTile("ALM_50_51", "50/51", "OVERCURRENT TRIP", true);
            AddTile("ALM_87T_TR1", "87T", "TR-1 DIFF TRIP", true);
            AddTile("ALM_87T_TR2", "87T", "TR-2 DIFF TRIP", true);
            AddTile("ALM_63_TR1", "63", "TR-1 BUCHHOLZ", true);
            AddTile("ALM_63_TR2", "63", "TR-2 BUCHHOLZ", true);
            AddTile("ALM_27_UV", "27", "BUS UNDERVOLT", false);
            AddTile("ALM_59_OV", "59", "BUS OVERVOLT", false);
            AddTile("ALM_25_SYNC", "25", "SYNC CHECK BLOCK", false);
            AddTile("ALM_DC_FAIL", "72", "125V DC LOST", true);
            AddTile("ALM_OVLD", "49", "XFMR OVERLOAD", false);
        }

        public AlarmTile GetTile(string tileId)
        {
            if (!_tilesById.TryGetValue(tileId, out AlarmTile tile))
            {
                throw new KeyNotFoundException($"AlarmTile '{tileId}' not found.");
            }
            return tile;
        }

        public bool TryGetTile(string tileId, out AlarmTile tile)
        {
            return _tilesById.TryGetValue(tileId, out tile);
        }

        public void SetCondition(string tileId, bool isActive, string detail = "")
        {
            if (!_tilesById.TryGetValue(tileId, out AlarmTile tile))
            {
                return;
            }

            bool changed = false;

            if (isActive)
            {
                if (!tile.ConditionActive)
                {
                    tile.ConditionActive = true;
                    tile.State = AlarmState.ActiveUnacked;
                    changed = true;
                }

                if (!string.IsNullOrEmpty(detail) && !string.Equals(tile.DetailMessage, detail, StringComparison.Ordinal))
                {
                    tile.DetailMessage = detail;
                    changed = true;
                }
            }
            else if (tile.ConditionActive)
            {
                tile.ConditionActive = false;
                if (tile.State == AlarmState.ActiveAcked)
                {
                    tile.State = AlarmState.Cleared;
                }
                else if (tile.State == AlarmState.ActiveUnacked)
                {
                    // Keep ActiveUnacked until operator acknowledges, or transition to Cleared on Ack
                }
                changed = true;
            }

            if (changed)
            {
                OnAlarmsUpdated?.Invoke(this);
            }
        }

        public void LatchTripAlarm(string tileId, string detail)
        {
            if (!_tilesById.TryGetValue(tileId, out AlarmTile tile))
            {
                return;
            }

            tile.ConditionActive = true;
            tile.State = AlarmState.ActiveUnacked;
            tile.DetailMessage = detail ?? string.Empty;
            OnAlarmsUpdated?.Invoke(this);
        }

        public void AcknowledgeAll()
        {
            bool changed = false;
            for (int i = 0; i < _tiles.Count; i++)
            {
                AlarmTile tile = _tiles[i];
                if (tile.State == AlarmState.ActiveUnacked)
                {
                    tile.State = tile.ConditionActive ? AlarmState.ActiveAcked : AlarmState.Cleared;
                    changed = true;
                }
            }

            if (changed)
            {
                OnAlarmsUpdated?.Invoke(this);
            }
        }

        public void ResetClearedAlarms()
        {
            bool changed = false;
            for (int i = 0; i < _tiles.Count; i++)
            {
                AlarmTile tile = _tiles[i];
                if (!tile.ConditionActive && tile.State != AlarmState.Normal)
                {
                    tile.State = AlarmState.Normal;
                    tile.DetailMessage = string.Empty;
                    changed = true;
                }
            }

            if (changed)
            {
                OnAlarmsUpdated?.Invoke(this);
            }
        }

        private void AddTile(string id, string ansi, string label, bool isTripCritical)
        {
            AlarmTile tile = new AlarmTile(id, ansi, label, isTripCritical);
            _tiles.Add(tile);
            _tilesById.Add(id, tile);
        }
    }
}
