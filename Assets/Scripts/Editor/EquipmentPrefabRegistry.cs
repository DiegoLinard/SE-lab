using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    /// <summary>
    /// Checks Assets/Prefabs/Equipment/ for optional hero 3D equipment prefabs and binds
    /// standardized child anchors so custom models drop in without breaking sim/world scripts.
    /// </summary>
    public static class EquipmentPrefabRegistry
    {
        public const string PrefabFolder = "Assets/Prefabs/Equipment";

        public const string TransformerPrefab = "TR_69_13kV";
        public const string Breaker69kVPrefab = "CB_69kV";
        public const string Breaker13kVPrefab = "CB_13kV";
        public const string Disconnector69kVPrefab = "DS_69kV";
        public const string EarthingSwitch69kVPrefab = "ES_69kV";
        public const string CapBank13kVPrefab = "CapBank_13kV";
        public const string GuideDronePrefab = "GuideDrone";

        public static void EnsurePrefabsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "Equipment");
            }
        }

        public static GameObject TryInstantiateEquipmentPrefab(
            string prefabBaseName,
            Transform parent,
            Vector3 worldPos,
            Quaternion worldRot,
            bool alignBottomToGround = true)
        {
            if (string.IsNullOrEmpty(prefabBaseName))
            {
                return null;
            }

            string path = $"{PrefabFolder}/{prefabBaseName}.prefab";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (instance == null)
            {
                return null;
            }

            if (parent != null)
            {
                instance.transform.SetParent(parent, false);
            }

            instance.transform.position = worldPos;
            instance.transform.rotation = worldRot;

            if (alignBottomToGround)
            {
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }

                    float dy = worldPos.y - b.min.y;
                    instance.transform.position += new Vector3(0f, dy, 0f);
                }
            }

            return instance;
        }

        public static Transform FindAnchorRecursive(Transform root, string anchorName)
        {
            if (root == null || string.IsNullOrEmpty(anchorName))
            {
                return null;
            }

            if (string.Equals(root.name, anchorName, StringComparison.OrdinalIgnoreCase))
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindAnchorRecursive(root.GetChild(i), anchorName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        public static Renderer[] CollectHighlightRenderers(Transform root)
        {
            List<Renderer> results = new List<Renderer>();
            if (root == null)
            {
                return results.ToArray();
            }

            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null)
                {
                    continue;
                }

                string n = mr.gameObject.name;
                if (n.IndexOf("StatusLamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ModeLamp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ModeLed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("OverloadBeacon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Loto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("WorldLabel", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                results.Add(mr);
            }

            return results.ToArray();
        }
    }
}
