using System;
using System.Collections.Generic;
using SELab.UI;
using UnityEngine;

namespace SELab.World
{
    /// <summary>
    /// Attaches electrical engineering metadata to yard and Control House equipment so the
    /// Guide Drone can fly over, point its holographic beam, and explain it on demand ([Q]).
    /// </summary>
    public sealed class DroneExplainableEquipment : MonoBehaviour
    {
        [SerializeField] private string equipmentId;
        [SerializeField] private string displayName;
        [SerializeField] private string category;
        [TextArea(2, 4)]
        [SerializeField] private string description;
        [SerializeField] private string specsLine;
        [SerializeField] private string linkedDeviceOrNodeId;
        [SerializeField] private string voiceClipId;
        [SerializeField] private Vector3 beamTargetLocalOffset;
        [SerializeField] private string localizationKeyPrefix;

        private static readonly Dictionary<string, string> EquipmentIdToKeyPrefix =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "SRC_69KV_1", "eq.src1" },
                { "SRC_69KV_2", "eq.src2" },
                { "89-L1", "eq.89l1" },
                { "89-L2", "eq.89l2" },
                { "89-S", "eq.89s" },
                { "52-L1", "eq.52l1" },
                { "52-L2", "eq.52l2" },
                { "89G-HV1", "eq.89g1" },
                { "89G-HV2", "eq.89g2" },
                { "TR-1", "eq.tr1" },
                { "TR-2", "eq.tr2" },
                { "FIRE_WALL", "eq.firewall" },
                { "52-T1", "eq.52t1" },
                { "52-T2", "eq.52t2" },
                { "52-T", "eq.52t" },
                { "BUS_A_13KV", "eq.busa" },
                { "BUS_B_13KV", "eq.busb" },
                { "52-F1", "eq.52f1" },
                { "52-F2", "eq.52f2" },
                { "52-F3", "eq.52f3" },
                { "52-F4", "eq.52f4" },
                { "CapBank_13kV", "eq.capbank" },
                { "AuxTx_13kV", "eq.auxtx" },
                { "NODE_F1_LOAD", "eq.f1portal" },
                { "NODE_F2_LOAD", "eq.f2portal" },
                { "PANEL_1", "eq.panel1" },
                { "PANEL_2", "eq.panel2" },
                { "PANEL_3", "eq.panel3" },
                { "PANEL_4", "eq.panel4" },
                { "RELAY_RACK_BAY1", "eq.rack1" },
                { "RELAY_RACK_BAY2", "eq.rack2" },
                { "RELAY_RACK_BAY3", "eq.rack3" },
                { "RELAY_RACK_BAY4", "eq.rack4" },
                { "CHARGER_125V", "eq.charger" },
                { "BATTERY_125VDC", "eq.battery" },
                { "DC-MAIN", "eq.dcmain" },
                { "SCADA_DESK", "eq.scada" }
            };

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public string Category => category;
        public string Description => description;
        public string SpecsLine => specsLine;
        public string LinkedDeviceOrNodeId => linkedDeviceOrNodeId;
        public string VoiceClipId => voiceClipId;
        public Vector3 BeamTargetLocalOffset => beamTargetLocalOffset;
        public string LocalizationKeyPrefix => localizationKeyPrefix;

        private string ResolveKeyPrefix()
        {
            if (!string.IsNullOrEmpty(localizationKeyPrefix))
            {
                return localizationKeyPrefix;
            }

            if (!string.IsNullOrEmpty(equipmentId) && EquipmentIdToKeyPrefix.TryGetValue(equipmentId, out string mapped))
            {
                return mapped;
            }

            return string.Empty;
        }

        public string LocalizedDisplayName
        {
            get
            {
                string prefix = ResolveKeyPrefix();
                return string.IsNullOrEmpty(prefix) ? displayName : LocalizationManager.Get($"{prefix}.name", displayName);
            }
        }

        public string LocalizedCategory
        {
            get
            {
                string prefix = ResolveKeyPrefix();
                return string.IsNullOrEmpty(prefix) ? category : LocalizationManager.Get($"{prefix}.cat", category);
            }
        }

        public string LocalizedDescription
        {
            get
            {
                string prefix = ResolveKeyPrefix();
                return string.IsNullOrEmpty(prefix) ? description : LocalizationManager.Get($"{prefix}.desc", description);
            }
        }

        public string LocalizedSpecsLine
        {
            get
            {
                string prefix = ResolveKeyPrefix();
                return string.IsNullOrEmpty(prefix) ? specsLine : LocalizationManager.Get($"{prefix}.specs", specsLine);
            }
        }

        public void Configure(
            string id,
            string eqDisplayName,
            string eqCategory,
            string eqDescription,
            string eqSpecsLine,
            string linkedId,
            string clipId = "",
            Vector3 beamOffset = default,
            string locKeyPrefix = "")
        {
            equipmentId = id;
            displayName = eqDisplayName;
            category = eqCategory;
            description = eqDescription;
            specsLine = eqSpecsLine;
            linkedDeviceOrNodeId = linkedId;
            voiceClipId = clipId;
            beamTargetLocalOffset = beamOffset;
            localizationKeyPrefix = locKeyPrefix;
        }

        public Vector3 GetBeamTargetWorldPosition()
        {
            if (beamTargetLocalOffset.sqrMagnitude > 0.0001f)
            {
                return transform.TransformPoint(beamTargetLocalOffset);
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(false);
            bool hasBounds = false;
            Bounds combined = default;
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col == null || col.isTrigger) continue;
                if (!hasBounds)
                {
                    combined = col.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(col.bounds);
                }
            }

            if (hasBounds)
            {
                return combined.center;
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            return hasBounds ? combined.center : transform.position + (Vector3.up * 1.2f);
        }
    }
}
