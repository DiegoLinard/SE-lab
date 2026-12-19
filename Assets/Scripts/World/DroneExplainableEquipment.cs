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

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public string Category => category;
        public string Description => description;
        public string SpecsLine => specsLine;
        public string LinkedDeviceOrNodeId => linkedDeviceOrNodeId;
        public string VoiceClipId => voiceClipId;
        public Vector3 BeamTargetLocalOffset => beamTargetLocalOffset;

        public void Configure(
            string id,
            string eqDisplayName,
            string eqCategory,
            string eqDescription,
            string eqSpecsLine,
            string linkedId,
            string clipId = "",
            Vector3 beamOffset = default)
        {
            equipmentId = id;
            displayName = eqDisplayName;
            category = eqCategory;
            description = eqDescription;
            specsLine = eqSpecsLine;
            linkedDeviceOrNodeId = linkedId;
            voiceClipId = clipId;
            beamTargetLocalOffset = beamOffset;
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
