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
        public const string BusSupport13kVPrefab = "BusSupport_13kV";
        public const string AuxTx13kVPrefab = "AuxTx_13kV";
        public const string RelayRack19inPrefab = "RelayRack_19in";
        public const string BatteryCharger125VPrefab = "BatteryCharger_125V";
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

            if (!string.Equals(prefabBaseName, GuideDronePrefab, StringComparison.OrdinalIgnoreCase))
            {
                EnsureSolidCollider(instance);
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

        /// <summary>
        /// Adds a fitted solid BoxCollider on a child object if the instantiated hero prefab
        /// does not already contain any non-trigger Collider. Safe for rotated roots and -90 X FBX children.
        /// </summary>
        public static void EnsureSolidCollider(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            Collider[] existingColliders = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < existingColliders.Length; i++)
            {
                if (existingColliders[i] != null && !existingColliders[i].isTrigger)
                {
                    return;
                }
            }

            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>(true);
            if (meshFilters == null || meshFilters.Length == 0)
            {
                return;
            }

            Transform rootTx = instance.transform;
            bool hasBounds = false;
            Bounds localBounds = default;

            // Pass 1: Fit around structural meshes (ignore lamps/flags/animated blades)
            AccumulateLocalBounds(rootTx, meshFilters, ignoreDynamicParts: true, ref hasBounds, ref localBounds);

            // Fallback: If every mesh was filtered out, include all meshes
            if (!hasBounds)
            {
                AccumulateLocalBounds(rootTx, meshFilters, ignoreDynamicParts: false, ref hasBounds, ref localBounds);
            }

            if (!hasBounds)
            {
                return;
            }

            GameObject colliderGo = new GameObject("AutoBodyCollider");
            colliderGo.layer = instance.layer;
            colliderGo.transform.SetParent(rootTx, false);
            colliderGo.transform.localPosition = Vector3.zero;
            colliderGo.transform.localRotation = Quaternion.identity;
            colliderGo.transform.localScale = Vector3.one;

            BoxCollider box = colliderGo.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = localBounds.center;
            box.size = new Vector3(
                Mathf.Max(localBounds.size.x, 0.25f),
                Mathf.Max(localBounds.size.y, 0.25f),
                Mathf.Max(localBounds.size.z, 0.25f)
            );
        }

        private static void AccumulateLocalBounds(
            Transform rootTx,
            MeshFilter[] meshFilters,
            bool ignoreDynamicParts,
            ref bool hasBounds,
            ref Bounds localBounds)
        {
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter mf = meshFilters[i];
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                if (ignoreDynamicParts)
                {
                    string n = mf.gameObject.name;
                    if (n.StartsWith("BladePivot", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(n, "StatusLamp", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(n, "ModeLedAnchor", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(n, "MechFlag", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(n, "OverloadBeacon", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;

                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 corner = new Vector3(c.x + e.x * ix, c.y + e.y * iy, c.z + e.z * iz);
                    Vector3 worldPt = mf.transform.TransformPoint(corner);
                    Vector3 rootLocalPt = rootTx.InverseTransformPoint(worldPt);

                    if (!hasBounds)
                    {
                        localBounds = new Bounds(rootLocalPt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(rootLocalPt);
                    }
                }
            }
        }
    }
}
