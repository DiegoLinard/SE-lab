using System.Collections.Generic;
using SELab.Player;
using SELab.UI;
using SELab.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SELab.Editor
{
    public static class GreyboxSubstationSlice2Builder
    {
        private const string ScenePath = "Assets/Scenes/Substation_Slice2.unity";
        private const string MaterialsFolder = "Assets/Materials";

        private sealed class MaterialSet
        {
            public Material Gravel;
            public Material Concrete;
            public Material Steel;
            public Material Porcelain;
            public Material Copper;
            public Material Aluminum;
            public Material TransformerTank;
            public Material CabinetDark;
            public Material ControlHouseWall;
            public Material Glass;
            public Material GroundGreen;
            public Material CapacitorCan;
            public Material BatteryCell;
            public Material XRay69kV;
            public Material XRay13kV;
            public Material XRayDeEnergized;
            public Material XRayGrounded;
            public Material LampInitial;
            public Material LotoYellow;
            public Material ModeLamp;
            public Material DroneChassis;
            public Material DroneVisor;
            public Material DroneBeam;
            public Material SafetyStripe;
            public Material ControlFloor;
            public Material LedStrip;
            public Material OilPitGravel;
        }

        [MenuItem("Tools/SE-Lab/Build Slice 2 Greybox")]
        public static void BuildSlice2Greybox()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Materials");
            EquipmentPrefabRegistry.EnsurePrefabsFolder();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MaterialSet mats = CreateOrLoadMaterials();
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                          ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            SetupLighting();
            SetupPostProcessingVolume();

            GameObject managersGo = new GameObject("SubstationManagers");
            SubstationController substationController = managersGo.AddComponent<SubstationController>();
            substationController.SetStationPreset(StationPreset.Slice2DualBay);
            SubstationAudio substationAudio = managersGo.AddComponent<SubstationAudio>();
            ArcFlashEffect arcFlashEffect = managersGo.AddComponent<ArcFlashEffect>();
            ThermalVisionController thermalVision = managersGo.AddComponent<ThermalVisionController>();

            BuildPlayer(out Camera mainCamera, out FirstPersonController fps,
                out FocusCameraController focusCam, out ToolManager toolManager, out PlayerInteractor interactor);

            substationAudio.Configure(substationController, interactor);
            arcFlashEffect.Configure(substationController);
            thermalVision.Configure(substationController, toolManager);

            GameObject yardRoot = new GameObject("SubstationYard_Slice2");
            BuildEnvironment(yardRoot.transform, mats, uiFont);

            // HV 69 kV Zone (Bay 1 at X = -9.5, Bay 2 at X = +9.5, Sectionalizer 89-S at X = 0)
            BuildIncomingGantry(yardRoot.transform, "SRC_69KV_1", "69 kV INCOMER 1", new Vector3(-9.5f, 0f, 20.0f), substationController, toolManager, mats, uiFont);
            BuildIncomingGantry(yardRoot.transform, "SRC_69KV_2", "69 kV INCOMER 2", new Vector3(9.5f, 0f, 20.0f), substationController, toolManager, mats, uiFont);

            BuildDisconnector(yardRoot.transform, "89-L1", "69 kV LINE 1 DISC", "NODE_HV_LINE_1", new Vector3(-9.5f, 0f, 15.5f), substationController, mats, uiFont);
            BuildDisconnector(yardRoot.transform, "89-L2", "69 kV LINE 2 DISC", "NODE_HV_LINE_2", new Vector3(9.5f, 0f, 15.5f), substationController, mats, uiFont);
            BuildSectionalizer89S(yardRoot.transform, substationController, mats, uiFont);

            BuildHvBreaker(yardRoot.transform, "52-L1", "69 kV BAY 1 BREAKER", "NODE_TR1_HV", new Vector3(-9.5f, 0f, 9.5f), substationController, mats, uiFont);
            BuildHvBreaker(yardRoot.transform, "52-L2", "69 kV BAY 2 BREAKER", "NODE_TR2_HV", new Vector3(9.5f, 0f, 9.5f), substationController, mats, uiFont);

            BuildEarthingSwitch(yardRoot.transform, "89G-HV1", "NODE_TR1_HV", new Vector3(-9.5f, 0f, 6.2f), substationController, toolManager, mats, uiFont);
            BuildEarthingSwitch(yardRoot.transform, "89G-HV2", "NODE_TR2_HV", new Vector3(9.5f, 0f, 6.2f), substationController, toolManager, mats, uiFont);

            // Transformation Zone (TR-1, Fire Wall, TR-2)
            BuildTransformer(yardRoot.transform, "TR-1", "NODE_TR1_HV", "NODE_TR1_LV", new Vector3(-6.0f, 0f, 2.5f), substationController, toolManager, mats, uiFont);
            BuildTransformer(yardRoot.transform, "TR-2", "NODE_TR2_HV", "NODE_TR2_LV", new Vector3(6.0f, 0f, 2.5f), substationController, toolManager, mats, uiFont);
            CreateBox("Transformer_FireWall", yardRoot.transform, new Vector3(0f, 2.4f, 2.5f), new Vector3(0.45f, 4.8f, 6.2f), mats.Concrete);
            CreateWorldLabel(yardRoot.transform, "FIRE WALL", new Vector3(0f, 5.1f, 2.5f), uiFont);

            // MV 13.8 kV Zone
            BuildLvBreaker(yardRoot.transform, "52-T1", "13.8 kV TR-1 BREAKER", "BUS_A_13KV", new Vector3(-6.0f, 0f, -2.0f), substationController, mats, uiFont);
            BuildLvBreaker(yardRoot.transform, "52-T2", "13.8 kV TR-2 BREAKER", "BUS_B_13KV", new Vector3(6.0f, 0f, -2.0f), substationController, mats, uiFont);

            BuildMvBusSection(yardRoot.transform, "BUS_A_13KV", "13.8 kV MAIN BUS A", new Vector3(-6.5f, 0f, -5.0f), 9.0f, substationController, toolManager, mats, uiFont);
            BuildMvBusSection(yardRoot.transform, "BUS_B_13KV", "13.8 kV MAIN BUS B", new Vector3(6.5f, 0f, -5.0f), 9.0f, substationController, toolManager, mats, uiFont);
            BuildLvBreaker(yardRoot.transform, "52-T", "13.8 kV BUS-TIE BREAKER", "BUS_A_13KV", new Vector3(0f, 0f, -5.0f), substationController, mats, uiFont);

            // Four Outgoing MV Feeders (F1, F4 on Bus A West; F2, F3 on Bus B East)
            BuildLvBreaker(yardRoot.transform, "52-F1", "URBAN FEEDER 1", "NODE_F1_LOAD", new Vector3(-14.0f, 0f, -3.5f), substationController, mats, uiFont);
            BuildFeederGantry(yardRoot.transform, "NODE_F1_LOAD", "F1 URBAN LOAD (4.5 MW)", new Vector3(-19.0f, 0f, -3.5f), substationController, toolManager, mats, uiFont);

            BuildLvBreaker(yardRoot.transform, "52-F4", "AUX SERVICES BREAKER", "NODE_F4_AUX", new Vector3(-14.0f, 0f, -7.5f), substationController, mats, uiFont);
            BuildAuxiliaryMiniTransformer(yardRoot.transform, new Vector3(-18.5f, 0f, -7.5f), substationController, toolManager, mats, uiFont);

            BuildLvBreaker(yardRoot.transform, "52-F2", "INDUSTRIAL FEEDER 2", "NODE_F2_LOAD", new Vector3(14.0f, 0f, -3.5f), substationController, mats, uiFont);
            BuildFeederGantry(yardRoot.transform, "NODE_F2_LOAD", "F2 INDUSTRIAL (5.5 MW)", new Vector3(19.0f, 0f, -3.5f), substationController, toolManager, mats, uiFont);

            BuildLvBreaker(yardRoot.transform, "52-F3", "CAP BANK BREAKER", "NODE_F3_CAP", new Vector3(14.0f, 0f, -7.5f), substationController, mats, uiFont);
            BuildCapacitorBankRack(yardRoot.transform, new Vector3(19.0f, 0f, -7.5f), substationController, toolManager, mats, uiFont);

            // Overhead X-Ray Conductor Runs
            BuildConductorRuns(yardRoot.transform, substationController, toolManager, mats);

            // Control House with 4 Panels + 125V DC Battery Rack + DC-MAIN
            BuildControlHouse(yardRoot.transform, substationController, focusCam, mainCamera, mats, uiFont);

            // Interactive Flying Guide Drone + Waypoint Registry
            GuideDroneController guideDrone = BuildGuideDrone(
                yardRoot.transform, substationController, toolManager, focusCam,
                fps.transform, mainCamera.transform, mats);

            BuildScreenUI(substationController, fps, focusCam, toolManager, interactor, mainCamera, guideDrone, uiFont);
            BuildEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[SE-Lab] Slice 2 Dual-Transformer Greybox saved to '{ScenePath}'. Press Play to explore!");
        }

        private static void SetupLighting()
        {
            GameObject sunGo = new GameObject("Directional Light");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.87f, 1f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sunGo.transform.rotation = Quaternion.Euler(44f, -36f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.62f, 0.76f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.48f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.24f, 1f);

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                string skyPath = $"{MaterialsFolder}/M_DaylightSky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                else if (skyMat.shader != skyShader)
                {
                    skyMat.shader = skyShader;
                }

                skyMat.SetFloat("_SunSize", 0.04f);
                skyMat.SetFloat("_AtmosphereThickness", 0.85f);
                skyMat.SetFloat("_Exposure", 1.15f);
                skyMat.SetColor("_SkyTint", new Color(0.45f, 0.56f, 0.72f, 1f));
                skyMat.SetColor("_GroundColor", new Color(0.34f, 0.33f, 0.30f, 1f));
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.76f, 0.82f, 0.88f, 1f);
        }

        private static void SetupPostProcessingVolume()
        {
            const string profilePath = MaterialsFolder + "/SubstationPostProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet(out Tonemapping tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
                AssetDatabase.AddObjectToAsset(tonemapping, profile);
            }
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.15f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.28f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            if (!profile.TryGet(out ColorAdjustments colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(colorAdj, profile);
            }
            colorAdj.active = true;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 8f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 6f;

            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("GlobalPostProcessVolume");
            Volume volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static void BuildPlayer(
            out Camera mainCamera,
            out FirstPersonController fps,
            out FocusCameraController focusCam,
            out ToolManager toolManager,
            out PlayerInteractor interactor)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.05f, -9.2f);
            playerGo.transform.rotation = Quaternion.identity;

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = Vector3.zero;
            cc.stepOffset = 0.35f;

            GameObject pivotGo = new GameObject("CameraPivot");
            pivotGo.transform.SetParent(playerGo.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivotGo.transform, false);
            mainCamera = camGo.AddComponent<Camera>();
            mainCamera.nearClipPlane = 0.08f;
            mainCamera.farClipPlane = 260f;
            mainCamera.fieldOfView = 62f;
            UniversalAdditionalCameraData urpCamData = mainCamera.GetUniversalAdditionalCameraData();
            urpCamData.renderPostProcessing = true;
            urpCamData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<AudioListener>();

            fps = playerGo.AddComponent<FirstPersonController>();
            fps.Configure(pivotGo.transform);

            toolManager = playerGo.AddComponent<ToolManager>();
            focusCam = playerGo.AddComponent<FocusCameraController>();
            focusCam.Configure(mainCamera, pivotGo.transform, fps);

            interactor = playerGo.AddComponent<PlayerInteractor>();
            interactor.Configure(mainCamera, toolManager, focusCam);
        }

        private static void BuildEnvironment(Transform parent, MaterialSet mats, Font font)
        {
            GameObject env = new GameObject("Environment");
            env.transform.SetParent(parent, false);

            CreateBox("GravelYardPad", env.transform, new Vector3(0f, -0.1f, 1.5f), new Vector3(54f, 0.2f, 48f), mats.Gravel);
            CreateBox("Walkway_ControlHouse", env.transform, new Vector3(-5.7f, 0.01f, -9.2f), new Vector3(2.4f, 0.04f, 5.2f), mats.Concrete);

            float halfW = 26.5f;
            float minZ = -22.0f;
            float maxZ = 25.0f;
            float centerZ = (minZ + maxZ) * 0.5f;
            float depth = maxZ - minZ;

            // Perimeter concrete curb + chain-link/steel fence lines
            CreateBox("Curb_North", env.transform, new Vector3(0f, 0.10f, maxZ), new Vector3(53.4f, 0.20f, 0.35f), mats.Concrete);
            CreateBox("Curb_South", env.transform, new Vector3(0f, 0.10f, minZ), new Vector3(53.4f, 0.20f, 0.35f), mats.Concrete);
            CreateBox("Curb_West", env.transform, new Vector3(-halfW, 0.10f, centerZ), new Vector3(0.35f, 0.20f, depth + 0.3f), mats.Concrete);
            CreateBox("Curb_East", env.transform, new Vector3(halfW, 0.10f, centerZ), new Vector3(0.35f, 0.20f, depth + 0.3f), mats.Concrete);

            CreateBox("Fence_North", env.transform, new Vector3(0f, 1.1f, maxZ), new Vector3(53f, 2.2f, 0.14f), mats.Steel);
            CreateBox("Fence_South", env.transform, new Vector3(0f, 1.1f, minZ), new Vector3(53f, 2.2f, 0.14f), mats.Steel);
            CreateBox("Fence_West", env.transform, new Vector3(-halfW, 1.1f, centerZ), new Vector3(0.14f, 2.2f, depth), mats.Steel);
            CreateBox("Fence_East", env.transform, new Vector3(halfW, 1.1f, centerZ), new Vector3(0.14f, 2.2f, depth), mats.Steel);

            // High-voltage zone safety signage
            CreateWarningSign(env.transform, "DANGER — 69,000 VOLTS", "HIGH VOLTAGE YARD\nAUTHORIZED PERSONNEL ONLY",
                new Color(0.78f, 0.12f, 0.10f, 1f), new Vector3(-13.2f, 0f, 12.5f), 25f, mats.Steel, font);
            CreateWarningSign(env.transform, "DANGER — 69,000 VOLTS", "HIGH VOLTAGE YARD\nVERIFY DEAD BEFORE GROUNDING",
                new Color(0.78f, 0.12f, 0.10f, 1f), new Vector3(13.2f, 0f, 12.5f), -25f, mats.Steel, font);
            CreateWarningSign(env.transform, "CAUTION — 13.8 kV", "MEDIUM VOLTAGE BUS A\nWEAR ARC-RATED PPE",
                new Color(0.86f, 0.56f, 0.08f, 1f), new Vector3(-11.2f, 0f, -8.8f), 15f, mats.Steel, font);
            CreateWarningSign(env.transform, "CAUTION — 13.8 kV", "MEDIUM VOLTAGE BUS B\nCAPACITOR BANK & FEEDERS",
                new Color(0.86f, 0.56f, 0.08f, 1f), new Vector3(11.2f, 0f, -8.8f), -15f, mats.Steel, font);
        }

        private static void BuildIncomingGantry(
            Transform parent,
            string nodeId,
            string subtitle,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject($"Gantry_{nodeId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateBox("Pad", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(4.6f, 0.2f, 1.6f), mats.Concrete);
            CreateBox("Leg_W", root.transform, new Vector3(-1.9f, 2.6f, 0f), new Vector3(0.35f, 5.2f, 0.35f), mats.Steel);
            CreateBox("Leg_E", root.transform, new Vector3(1.9f, 2.6f, 0f), new Vector3(0.35f, 5.2f, 0.35f), mats.Steel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 5.0f, 0f), new Vector3(4.4f, 0.35f, 0.4f), mats.Steel);
            AddGantryLatticeBracingX(root.transform, -1.75f, 1.75f, 1.4f, 4.7f, 0f, mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.25f;
                CreateStackedPorcelainInsulator($"Insulator_{p}", root.transform, new Vector3(x, 4.4f, 0f), 0.14f, 0.90f, 5, mats.Porcelain);
                busRenderers.Add(CreateCylinder($"DropJumper_{p}", root.transform, new Vector3(x, 3.72f, -0.15f), new Vector3(0.06f, 0.35f, 0.06f), mats.Aluminum).GetComponent<Renderer>());
            }
            busRenderers.Add(CreateCylinder("TestStub", root.transform, new Vector3(-1.25f, 2.7f, -0.8f), new Vector3(0.08f, 1.0f, 0.08f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, $"{nodeId}\n{subtitle}", new Vector3(0f, 5.8f, 0f), font);
        }

        private static void BuildDisconnector(
            Transform parent,
            string deviceId,
            string subtitle,
            string testNodeId,
            Vector3 worldPos,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.Disconnector69kVPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = $"Switch_{deviceId}";
                Transform[] prefabBlades = CollectThreePhasePivots(prefabInstance.transform);
                Renderer prefabLamp = FindAnchorRenderer(prefabInstance.transform, "StatusLamp")
                    ?? CreateSphere("StatusLamp", prefabInstance.transform, new Vector3(-2.15f, 1.6f, 0f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
                GameObject prefabPadlock = EnsureLotoAnchor(prefabInstance.transform, new Vector3(-2.15f, 1.1f, -0.30f), mats);
                SwitchEquipment3D prefabSw = prefabInstance.AddComponent<SwitchEquipment3D>();
                prefabSw.Configure(controller, deviceId, testNodeId, prefabBlades,
                    Vector3.zero, new Vector3(-65f, 0f, 0f),
                    null, Vector3.zero, Vector3.zero, prefabLamp,
                    EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabPadlock);
                CreateWorldLabel(prefabInstance.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 4.3f, 0f), font);
                return;
            }

            GameObject root = new GameObject($"Switch_{deviceId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            List<Transform> blades = new List<Transform>();

            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(4.6f, 0.2f, 2.2f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("Frame", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(4.0f, 2.1f, 1.5f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("MechBox", root.transform, new Vector3(-2.15f, 1.1f, 0f), new Vector3(0.35f, 0.65f, 0.45f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(-2.15f, 1.6f, 0f), 0.18f, mats.LampInitial).GetComponent<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.25f;
                CreateStackedPorcelainInsulator($"PostN_{p}", root.transform, new Vector3(x, 2.75f, 0.55f), 0.12f, 0.90f, 4, mats.Porcelain);
                CreateStackedPorcelainInsulator($"PostS_{p}", root.transform, new Vector3(x, 2.75f, -0.55f), 0.12f, 0.90f, 4, mats.Porcelain);

                GameObject pivot = new GameObject($"BladePivot_{p}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(x, 3.25f, 0.55f);

                Renderer bladeR = CreateBox($"Blade_{p}", pivot.transform, new Vector3(0f, 0f, -0.55f), new Vector3(0.10f, 0.08f, 1.15f), mats.Copper).GetComponent<Renderer>();
                highlights.Add(bladeR);
                blades.Add(pivot.transform);
            }

            GameObject padlock = CreateLotoPadlock(root.transform, new Vector3(-2.15f, 1.1f, -0.30f), mats);

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, deviceId, testNodeId, blades.ToArray(),
                Vector3.zero, new Vector3(-65f, 0f, 0f),
                null, Vector3.zero, Vector3.zero, lamp, highlights.ToArray(), padlock);

            CreateWorldLabel(root.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 4.3f, 0f), font);
        }

        private static void BuildSectionalizer89S(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            Vector3 worldPos = new Vector3(0f, 0f, 12.5f);
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.Disconnector69kVPrefab, parent, worldPos, Quaternion.Euler(0f, 90f, 0f));
            if (prefabInstance != null)
            {
                prefabInstance.name = "Switch_89-S";
                Transform[] prefabBlades = CollectThreePhasePivots(prefabInstance.transform);
                Renderer prefabLamp = FindAnchorRenderer(prefabInstance.transform, "StatusLamp")
                    ?? CreateSphere("StatusLamp", prefabInstance.transform, new Vector3(0f, 1.6f, -2.05f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
                GameObject prefabPadlock = EnsureLotoAnchor(prefabInstance.transform, new Vector3(0f, 1.1f, -2.28f), mats);
                SwitchEquipment3D prefabSw = prefabInstance.AddComponent<SwitchEquipment3D>();
                prefabSw.Configure(controller, "89-S", "NODE_HV_LINE_1", prefabBlades,
                    Vector3.zero, new Vector3(-65f, 0f, 0f),
                    null, Vector3.zero, Vector3.zero, prefabLamp,
                    EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabPadlock);
                CreateWorldLabel(prefabInstance.transform, "89-S\n69 kV BUS SECTIONALIZER", new Vector3(0f, 4.3f, 0f), font);
                return;
            }

            GameObject root = new GameObject("Switch_89-S");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(0f, 0f, 12.5f);

            List<Renderer> highlights = new List<Renderer>();
            List<Transform> blades = new List<Transform>();

            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 4.4f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("Frame", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.5f, 2.1f, 3.8f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("MechBox", root.transform, new Vector3(0f, 1.1f, -2.05f), new Vector3(0.45f, 0.65f, 0.35f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 1.6f, -2.05f), 0.18f, mats.LampInitial).GetComponent<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.15f;
                CreateStackedPorcelainInsulator($"PostW_{p}", root.transform, new Vector3(-0.55f, 2.75f, z), 0.12f, 0.90f, 4, mats.Porcelain);
                CreateStackedPorcelainInsulator($"PostE_{p}", root.transform, new Vector3(0.55f, 2.75f, z), 0.12f, 0.90f, 4, mats.Porcelain);

                GameObject pivot = new GameObject($"BladePivot_{p}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(-0.55f, 3.25f, z);

                Renderer bladeR = CreateBox($"Blade_{p}", pivot.transform, new Vector3(0.55f, 0f, 0f), new Vector3(1.15f, 0.08f, 0.10f), mats.Copper).GetComponent<Renderer>();
                highlights.Add(bladeR);
                blades.Add(pivot.transform);
            }

            GameObject padlock = CreateLotoPadlock(root.transform, new Vector3(0f, 1.1f, -2.28f), mats);

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "89-S", "NODE_HV_LINE_1", blades.ToArray(),
                Vector3.zero, new Vector3(0f, 0f, 65f),
                null, Vector3.zero, Vector3.zero, lamp, highlights.ToArray(), padlock);

            CreateWorldLabel(root.transform, "89-S\n69 kV BUS SECTIONALIZER", new Vector3(0f, 4.3f, 0f), font);
        }

        private static void BuildHvBreaker(
            Transform parent,
            string deviceId,
            string subtitle,
            string testNodeId,
            Vector3 worldPos,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.Breaker69kVPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = $"Breaker_{deviceId}";
                Renderer prefabLamp = FindAnchorRenderer(prefabInstance.transform, "StatusLamp")
                    ?? CreateSphere("StatusLamp", prefabInstance.transform, new Vector3(-2.15f, 1.95f, 0f), 0.20f, mats.LampInitial).GetComponent<Renderer>();
                Renderer prefabModeLamp = FindAnchorRenderer(prefabInstance.transform, "ModeLedAnchor")
                    ?? CreateSphere("ModeLamp", prefabInstance.transform, new Vector3(-2.15f, 1.95f, -0.30f), 0.14f, mats.ModeLamp).GetComponent<Renderer>();
                GameObject prefabPadlock = EnsureLotoAnchor(prefabInstance.transform, new Vector3(-2.45f, 1.0f, -0.25f), mats);
                Transform mechFlag = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, "MechFlag");
                Vector3 closedPos = mechFlag != null ? mechFlag.localPosition : Vector3.zero;
                Vector3 openPos = mechFlag != null ? mechFlag.localPosition + new Vector3(0f, -0.35f, 0f) : Vector3.zero;
                SwitchEquipment3D prefabSw = prefabInstance.AddComponent<SwitchEquipment3D>();
                prefabSw.Configure(controller, deviceId, testNodeId, new Transform[0],
                    Vector3.zero, Vector3.zero,
                    mechFlag, closedPos, openPos,
                    prefabLamp, EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabPadlock, prefabModeLamp);
                CreateWorldLabel(prefabInstance.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 4.2f, 0f), font);
                return;
            }

            GameObject root = new GameObject($"Breaker_{deviceId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(4.6f, 0.2f, 2.2f), mats.Concrete).GetComponent<Renderer>());
            CreateSafetyPerimeterBorder(root.transform, 4.7f, 2.3f, mats.SafetyStripe);
            highlights.Add(CreateBox("SF6Tank", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(4.0f, 1.6f, 1.35f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("Cabinet", root.transform, new Vector3(-2.15f, 1.2f, 0f), new Vector3(0.45f, 1.1f, 0.65f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(-2.15f, 1.95f, 0f), 0.20f, mats.LampInitial).GetComponent<Renderer>();
            Renderer modeLamp = CreateSphere("ModeLamp", root.transform, new Vector3(-2.15f, 1.95f, -0.30f), 0.14f, mats.ModeLamp).GetComponent<Renderer>();
            GameObject padlock = CreateLotoPadlock(root.transform, new Vector3(-2.45f, 1.0f, -0.25f), mats);
            Transform indicator = CreateBox("MechFlag", root.transform, new Vector3(-2.42f, 1.2f, 0.2f), new Vector3(0.06f, 0.30f, 0.14f), mats.Copper).transform;

            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.25f;
                highlights.Add(CreateStackedPorcelainInsulator($"PoleN_{p}", root.transform, new Vector3(x, 2.7f, 0.32f), 0.14f, 1.30f, 5, mats.Porcelain));
                highlights.Add(CreateStackedPorcelainInsulator($"PoleS_{p}", root.transform, new Vector3(x, 2.7f, -0.32f), 0.14f, 1.30f, 5, mats.Porcelain));
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, deviceId, testNodeId, new Transform[0],
                Vector3.zero, Vector3.zero,
                indicator, new Vector3(-2.42f, 1.35f, 0.2f), new Vector3(-2.42f, 0.95f, 0.2f),
                lamp, highlights.ToArray(), padlock, modeLamp);

            CreateWorldLabel(root.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 4.2f, 0f), font);
        }

        private static void BuildEarthingSwitch(
            Transform parent,
            string deviceId,
            string testNodeId,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.EarthingSwitch69kVPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = $"EarthingSwitch_{deviceId}";
                Transform[] prefabBlades = CollectThreePhasePivots(prefabInstance.transform);
                Renderer prefabLamp = FindAnchorRenderer(prefabInstance.transform, "StatusLamp")
                    ?? CreateSphere("StatusLamp", prefabInstance.transform, new Vector3(-2.05f, 1.55f, 0f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
                GameObject prefabPadlock = EnsureLotoAnchor(prefabInstance.transform, new Vector3(-2.05f, 1.1f, -0.28f), mats);
                SwitchEquipment3D prefabSw = prefabInstance.AddComponent<SwitchEquipment3D>();
                prefabSw.Configure(controller, deviceId, testNodeId, prefabBlades,
                    Vector3.zero, new Vector3(-70f, 0f, 0f),
                    null, Vector3.zero, Vector3.zero, prefabLamp,
                    EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabPadlock);
                CreateWorldLabel(prefabInstance.transform, $"{deviceId}\n69 kV EARTH SWITCH", new Vector3(0f, 4.1f, 0f), font);
                return;
            }

            GameObject root = new GameObject($"EarthingSwitch_{deviceId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            List<Transform> blades = new List<Transform>();
            List<Renderer> gndRenderers = new List<Renderer>();

            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(4.4f, 0.2f, 1.5f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("Frame", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(3.8f, 1.9f, 0.85f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("MechBox", root.transform, new Vector3(-2.05f, 1.1f, 0f), new Vector3(0.35f, 0.6f, 0.45f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(-2.05f, 1.55f, 0f), 0.18f, mats.LampInitial).GetComponent<Renderer>();

            GameObject gndBarGo = new GameObject("GND_Riser");
            gndBarGo.transform.SetParent(root.transform, false);
            gndRenderers.Add(CreateBox("EarthBus", gndBarGo.transform, new Vector3(0f, 2.15f, 0.3f), new Vector3(3.2f, 0.12f, 0.12f), mats.GroundGreen).GetComponent<Renderer>());
            gndRenderers.Add(CreateBox("EarthDowncomer", gndBarGo.transform, new Vector3(-1.55f, 1.1f, 0.3f), new Vector3(0.10f, 2.2f, 0.10f), mats.GroundGreen).GetComponent<Renderer>());

            ConductorBus3D gndBus = gndBarGo.AddComponent<ConductorBus3D>();
            gndBus.Configure(controller, toolManager, "GND", gndRenderers.ToArray(),
                mats.GroundGreen, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.25f;
                GameObject pivot = new GameObject($"EarthBladePivot_{p}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(x, 2.2f, 0.3f);

                Renderer bladeR = CreateBox($"EarthBlade_{p}", pivot.transform, new Vector3(0f, 0.65f, -0.3f), new Vector3(0.10f, 1.3f, 0.10f), mats.GroundGreen).GetComponent<Renderer>();
                highlights.Add(bladeR);
                blades.Add(pivot.transform);
            }

            GameObject padlock = CreateLotoPadlock(root.transform, new Vector3(-2.05f, 1.1f, -0.28f), mats);

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, deviceId, testNodeId, blades.ToArray(),
                Vector3.zero, new Vector3(-70f, 0f, 0f),
                null, Vector3.zero, Vector3.zero, lamp, highlights.ToArray(), padlock);

            CreateWorldLabel(root.transform, $"{deviceId}\n69 kV EARTH SWITCH", new Vector3(0f, 4.1f, 0f), font);
        }

        private static void BuildTransformer(
            Transform parent,
            string xfmrId,
            string hvNodeId,
            string lvNodeId,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.TransformerPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = $"Transformer_{xfmrId}";
                Renderer overloadBeacon = FindAnchorRenderer(prefabInstance.transform, "OverloadBeacon")
                    ?? CreateSphere("OverloadBeacon", prefabInstance.transform, new Vector3(0f, 3.15f, -1.35f), 0.28f, mats.LampInitial).GetComponent<Renderer>();

                Transform hvRoot = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, "HV_Terminals");
                if (hvRoot != null)
                {
                    ConductorBus3D hv = hvRoot.gameObject.AddComponent<ConductorBus3D>();
                    hv.Configure(controller, toolManager, hvNodeId, hvRoot.GetComponentsInChildren<Renderer>(true),
                        mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
                }

                Transform lvRoot = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, "LV_Terminals");
                if (lvRoot != null)
                {
                    ConductorBus3D lv = lvRoot.gameObject.AddComponent<ConductorBus3D>();
                    lv.Configure(controller, toolManager, lvNodeId, lvRoot.GetComponentsInChildren<Renderer>(true),
                        mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
                }

                AudioSource prefabHum = prefabInstance.GetComponent<AudioSource>() ?? prefabInstance.AddComponent<AudioSource>();
                Transformer3D prefabXfmr = prefabInstance.AddComponent<Transformer3D>();
                prefabXfmr.Configure(controller, xfmrId, hvNodeId,
                    EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabHum, overloadBeacon);
                CreateWorldLabel(prefabInstance.transform, $"{xfmrId}\n10 MVA  69/13.8 kV", new Vector3(0f, 4.5f, 0f), font);
                return;
            }

            GameObject root = new GameObject($"Transformer_{xfmrId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            // Oil containment gravel pit + concrete curbing + safety border
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.10f, 0f), new Vector3(4.9f, 0.20f, 4.1f), mats.Concrete).GetComponent<Renderer>());
            CreateBox("OilPit_Bed", root.transform, new Vector3(0f, 0.21f, 0f), new Vector3(4.5f, 0.04f, 3.7f), mats.OilPitGravel);
            CreateBox("OilCurb_N", root.transform, new Vector3(0f, 0.26f, 1.95f), new Vector3(4.9f, 0.14f, 0.18f), mats.Concrete);
            CreateBox("OilCurb_S", root.transform, new Vector3(0f, 0.26f, -1.95f), new Vector3(4.9f, 0.14f, 0.18f), mats.Concrete);
            CreateBox("OilCurb_W", root.transform, new Vector3(-2.36f, 0.26f, 0f), new Vector3(0.18f, 0.14f, 3.72f), mats.Concrete);
            CreateBox("OilCurb_E", root.transform, new Vector3(2.36f, 0.26f, 0f), new Vector3(0.18f, 0.14f, 3.72f), mats.Concrete);
            CreateSafetyPerimeterBorder(root.transform, 5.15f, 4.35f, mats.SafetyStripe);

            highlights.Add(CreateBox("MainTank", root.transform, new Vector3(0f, 1.55f, 0f), new Vector3(3.4f, 2.5f, 2.5f), mats.TransformerTank).GetComponent<Renderer>());
            CreateBox("TankCoverLip", root.transform, new Vector3(0f, 2.84f, 0f), new Vector3(3.52f, 0.09f, 2.62f), mats.CabinetDark);
            highlights.Add(CreateCylinder("Conservator", root.transform, new Vector3(0f, 3.45f, 0.55f), new Vector3(0.56f, 1.35f, 0.56f), mats.TransformerTank, Quaternion.Euler(0f, 0f, 90f)).GetComponent<Renderer>());
            CreateBox("ConservatorBracket_W", root.transform, new Vector3(-0.95f, 3.10f, 0.55f), new Vector3(0.10f, 0.50f, 0.12f), mats.Steel);
            CreateBox("ConservatorBracket_E", root.transform, new Vector3(0.95f, 3.10f, 0.55f), new Vector3(0.10f, 0.50f, 0.12f), mats.Steel);
            CreateCylinder("BuchholzPipe", root.transform, new Vector3(0.45f, 3.12f, 0.28f), new Vector3(0.08f, 0.42f, 0.08f), mats.Steel, Quaternion.Euler(35f, 0f, 0f));
            CreateBox("BuchholzRelay", root.transform, new Vector3(0.45f, 3.12f, 0.28f), new Vector3(0.22f, 0.18f, 0.24f), mats.CabinetDark);

            // Side radiator cooling fin arrays + header manifolds
            for (int f = 0; f < 6; f++)
            {
                float zFin = -0.75f + (f * 0.30f);
                Renderer finW = CreateBox($"RadiatorFinW_{f}", root.transform, new Vector3(-1.95f, 1.55f, zFin), new Vector3(0.48f, 1.85f, 0.08f), mats.Steel).GetComponent<Renderer>();
                Renderer finE = CreateBox($"RadiatorFinE_{f}", root.transform, new Vector3(1.95f, 1.55f, zFin), new Vector3(0.48f, 1.85f, 0.08f), mats.Steel).GetComponent<Renderer>();
                if (f == 0 || f == 5)
                {
                    highlights.Add(finW);
                    highlights.Add(finE);
                }
            }
            CreateCylinder("RadHeaderW_Top", root.transform, new Vector3(-1.95f, 2.38f, 0f), new Vector3(0.10f, 0.90f, 0.10f), mats.Steel, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("RadHeaderW_Bot", root.transform, new Vector3(-1.95f, 0.72f, 0f), new Vector3(0.10f, 0.90f, 0.10f), mats.Steel, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("RadHeaderE_Top", root.transform, new Vector3(1.95f, 2.38f, 0f), new Vector3(0.10f, 0.90f, 0.10f), mats.Steel, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinder("RadHeaderE_Bot", root.transform, new Vector3(1.95f, 0.72f, 0f), new Vector3(0.10f, 0.90f, 0.10f), mats.Steel, Quaternion.Euler(90f, 0f, 0f));

            Renderer overloadLamp = CreateSphere("OverloadBeacon", root.transform, new Vector3(0f, 3.15f, -1.35f), 0.28f, mats.LampInitial).GetComponent<Renderer>();

            // HV bushings (North side -> hvNodeId)
            GameObject hvBushingsGo = new GameObject($"{xfmrId}_HV_Bushings");
            hvBushingsGo.transform.SetParent(root.transform, false);
            List<Renderer> hvRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.05f;
                CreateStackedPorcelainInsulator($"HV_Porcelain_{p}", hvBushingsGo.transform, new Vector3(x, 3.25f, 0.9f), 0.14f, 0.95f, 5, mats.Porcelain);
                hvRenderers.Add(CreateCylinder($"HV_Terminal_{p}", hvBushingsGo.transform, new Vector3(x, 3.82f, 0.9f), new Vector3(0.10f, 0.16f, 0.10f), mats.Aluminum).GetComponent<Renderer>());
            }
            ConductorBus3D hvBus = hvBushingsGo.AddComponent<ConductorBus3D>();
            hvBus.Configure(controller, toolManager, hvNodeId, hvRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            // LV bushings (South side -> lvNodeId)
            GameObject lvBushingsGo = new GameObject($"{xfmrId}_LV_Bushings");
            lvBushingsGo.transform.SetParent(root.transform, false);
            List<Renderer> lvRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float x = p * 0.95f;
                CreateStackedPorcelainInsulator($"LV_Porcelain_{p}", lvBushingsGo.transform, new Vector3(x, 3.05f, -0.9f), 0.12f, 0.65f, 3, mats.Porcelain);
                lvRenderers.Add(CreateCylinder($"LV_Terminal_{p}", lvBushingsGo.transform, new Vector3(x, 3.45f, -0.9f), new Vector3(0.09f, 0.14f, 0.09f), mats.Aluminum).GetComponent<Renderer>());
            }
            ConductorBus3D lvBus = lvBushingsGo.AddComponent<ConductorBus3D>();
            lvBus.Configure(controller, toolManager, lvNodeId, lvRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            AudioSource humSource = root.AddComponent<AudioSource>();
            Transformer3D xfmr3D = root.AddComponent<Transformer3D>();
            xfmr3D.Configure(controller, xfmrId, hvNodeId, highlights.ToArray(), humSource, overloadLamp);

            CreateWorldLabel(root.transform, $"{xfmrId}\n10 MVA  69/13.8 kV", new Vector3(0f, 4.5f, 0f), font);
        }

        private static void BuildLvBreaker(
            Transform parent,
            string deviceId,
            string subtitle,
            string testNodeId,
            Vector3 worldPos,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.Breaker13kVPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = $"Breaker_{deviceId}";
                Renderer prefabLamp = FindAnchorRenderer(prefabInstance.transform, "StatusLamp")
                    ?? CreateSphere("StatusLamp", prefabInstance.transform, new Vector3(0f, 2.38f, -0.62f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
                Renderer prefabModeLamp = FindAnchorRenderer(prefabInstance.transform, "ModeLedAnchor")
                    ?? CreateSphere("ModeLamp", prefabInstance.transform, new Vector3(-0.35f, 2.38f, -0.62f), 0.13f, mats.ModeLamp).GetComponent<Renderer>();
                GameObject prefabPadlock = EnsureLotoAnchor(prefabInstance.transform, new Vector3(-0.45f, 1.35f, -0.74f), mats);
                Transform mechFlag = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, "MechFlag");
                Vector3 closedPos = mechFlag != null ? mechFlag.localPosition : Vector3.zero;
                Vector3 openPos = mechFlag != null ? mechFlag.localPosition + new Vector3(0f, -0.35f, 0f) : Vector3.zero;
                SwitchEquipment3D prefabSw = prefabInstance.AddComponent<SwitchEquipment3D>();
                prefabSw.Configure(controller, deviceId, testNodeId, new Transform[0],
                    Vector3.zero, Vector3.zero,
                    mechFlag, closedPos, openPos,
                    prefabLamp, EquipmentPrefabRegistry.CollectHighlightRenderers(prefabInstance.transform), prefabPadlock, prefabModeLamp);
                CreateWorldLabel(prefabInstance.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 3.65f, 0f), font);
                return;
            }

            GameObject root = new GameObject($"Breaker_{deviceId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.8f, 0.2f, 2.0f), mats.Concrete).GetComponent<Renderer>());
            CreateSafetyPerimeterBorder(root.transform, 2.95f, 2.15f, mats.SafetyStripe);
            highlights.Add(CreateBox("Cabinet", root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(2.2f, 2.0f, 1.35f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 2.38f, -0.62f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
            Renderer modeLamp = CreateSphere("ModeLamp", root.transform, new Vector3(-0.35f, 2.38f, -0.62f), 0.13f, mats.ModeLamp).GetComponent<Renderer>();
            GameObject padlock = CreateLotoPadlock(root.transform, new Vector3(-0.45f, 1.35f, -0.74f), mats);
            Transform indicator = CreateBox("MechFlag", root.transform, new Vector3(0.45f, 1.35f, -0.72f), new Vector3(0.14f, 0.28f, 0.06f), mats.Copper).transform;

            for (int p = -1; p <= 1; p++)
            {
                float x = p * 0.72f;
                highlights.Add(CreateStackedPorcelainInsulator($"Bushing_{p}", root.transform, new Vector3(x, 2.48f, 0f), 0.11f, 0.64f, 3, mats.Porcelain));
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, deviceId, testNodeId, new Transform[0],
                Vector3.zero, Vector3.zero,
                indicator, new Vector3(0.45f, 1.50f, -0.72f), new Vector3(0.45f, 1.12f, -0.72f),
                lamp, highlights.ToArray(), padlock, modeLamp);

            CreateWorldLabel(root.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 3.65f, 0f), font);
        }

        private static void BuildMvBusSection(
            Transform parent,
            string nodeId,
            string subtitle,
            Vector3 worldPos,
            float busLengthX,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject($"Bus_{nodeId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(busLengthX, 0.2f, 2.2f), mats.Concrete);
            CreateBox("Frame", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(busLengthX - 0.6f, 2.0f, 0.85f), mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 0.75f;
                CreateStackedPorcelainInsulator($"PostL_{p}", root.transform, new Vector3(-busLengthX * 0.32f, 2.45f, z), 0.10f, 0.56f, 3, mats.Porcelain);
                CreateStackedPorcelainInsulator($"PostR_{p}", root.transform, new Vector3(busLengthX * 0.32f, 2.45f, z), 0.10f, 0.56f, 3, mats.Porcelain);
                busRenderers.Add(CreateBox($"Busbar_{p}", root.transform, new Vector3(0f, 2.80f, z), new Vector3(busLengthX, 0.10f, 0.10f), mats.Aluminum).GetComponent<Renderer>());
            }

            busRenderers.Add(CreateCylinder("TestStub", root.transform, new Vector3(0f, 1.95f, -0.95f), new Vector3(0.07f, 0.85f, 0.07f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, $"{nodeId}\n{subtitle}", new Vector3(0f, 3.85f, 0f), font);
        }

        private static void BuildFeederGantry(
            Transform parent,
            string nodeId,
            string subtitle,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject($"Gantry_{nodeId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateBox("Pad", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 0.2f, 3.6f), mats.Concrete);
            CreateBox("Leg_S", root.transform, new Vector3(0f, 2.1f, -1.4f), new Vector3(0.28f, 4.2f, 0.28f), mats.Steel);
            CreateBox("Leg_N", root.transform, new Vector3(0f, 2.1f, 1.4f), new Vector3(0.28f, 4.2f, 0.28f), mats.Steel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 4.0f, 0f), new Vector3(0.32f, 0.28f, 3.3f), mats.Steel);
            AddGantryLatticeBracingZ(root.transform, -1.28f, 1.28f, 1.1f, 3.8f, 0f, mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 0.85f;
                CreateStackedPorcelainInsulator($"Insulator_{p}", root.transform, new Vector3(0f, 3.55f, z), 0.11f, 0.60f, 3, mats.Porcelain);
                busRenderers.Add(CreateCylinder($"DropJumper_{p}", root.transform, new Vector3(-0.14f, 3.12f, z), new Vector3(0.05f, 0.25f, 0.05f), mats.Aluminum).GetComponent<Renderer>());
            }
            busRenderers.Add(CreateCylinder("TestStub", root.transform, new Vector3(0f, 2.3f, -1.1f), new Vector3(0.07f, 0.9f, 0.07f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, $"{nodeId}\n{subtitle}", new Vector3(0f, 4.8f, 0f), font);
        }

        private static void BuildCapacitorBankRack(
            Transform parent,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.CapBank13kVPrefab, parent, worldPos, Quaternion.identity);
            if (prefabInstance != null)
            {
                prefabInstance.name = "CapBank_NODE_F3_CAP";
                Transform capBusRoot = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, "CapBus_Root")
                    ?? prefabInstance.transform;
                ConductorBus3D prefabBus = capBusRoot.gameObject.AddComponent<ConductorBus3D>();
                prefabBus.Configure(controller, toolManager, "NODE_F3_CAP", capBusRoot.GetComponentsInChildren<Renderer>(true),
                    mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
                CreateWorldLabel(prefabInstance.transform, "NODE_F3_CAP\n2.4 MVAR CAPACITOR BANK", new Vector3(0f, 3.6f, 0f), font);
                return;
            }

            GameObject root = new GameObject("CapBank_NODE_F3_CAP");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(3.4f, 0.2f, 3.2f), mats.Concrete);
            CreateBox("RackFrame", root.transform, new Vector3(0f, 0.95f, 0f), new Vector3(2.8f, 1.4f, 2.5f), mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int row = -1; row <= 1; row++)
            {
                float z = row * 0.8f;
                CreateCylinder($"RackInsulator_{row}", root.transform, new Vector3(-1.1f, 1.85f, z), new Vector3(0.14f, 0.22f, 0.14f), mats.Porcelain);
                busRenderers.Add(CreateBox($"CapBus_{row}", root.transform, new Vector3(0f, 2.45f, z), new Vector3(2.4f, 0.07f, 0.07f), mats.Aluminum).GetComponent<Renderer>());

                for (int col = 0; col < 4; col++)
                {
                    float x = -0.9f + (col * 0.6f);
                    CreateBox($"CapCan_{row}_{col}", root.transform, new Vector3(x, 2.0f, z), new Vector3(0.28f, 0.55f, 0.22f), mats.CapacitorCan);
                }
            }

            busRenderers.Add(CreateCylinder("CapTestStub", root.transform, new Vector3(-1.2f, 1.85f, -1.0f), new Vector3(0.07f, 0.65f, 0.07f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, "NODE_F3_CAP", busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, "NODE_F3_CAP\n2.4 MVAR CAPACITOR BANK", new Vector3(0f, 3.6f, 0f), font);
        }

        private static void BuildAuxiliaryMiniTransformer(
            Transform parent,
            Vector3 worldPos,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("AuxService_NODE_F4_AUX");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 2.4f), mats.Concrete);
            CreateBox("AuxTank", root.transform, new Vector3(0f, 1.0f, 0f), new Vector3(1.5f, 1.6f, 1.5f), mats.TransformerTank);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 0.45f;
                CreateCylinder($"AuxBushing_{p}", root.transform, new Vector3(0.45f, 2.0f, z), new Vector3(0.12f, 0.22f, 0.12f), mats.Porcelain);
                busRenderers.Add(CreateCylinder($"AuxTerm_{p}", root.transform, new Vector3(0.45f, 2.3f, z), new Vector3(0.06f, 0.10f, 0.06f), mats.Aluminum).GetComponent<Renderer>());
            }

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, "NODE_F4_AUX", busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, "NODE_F4_AUX\nSTATION AUX (AC/DC CHARGER)", new Vector3(0f, 3.3f, 0f), font);
        }

        private static void BuildConductorRuns(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats)
        {
            GameObject runsRoot = new GameObject("Conductors");
            runsRoot.transform.SetParent(parent, false);

            // HV Bay 1 (North -> South at X = -9.5)
            CreateThreePhaseRunZ(runsRoot.transform, "Run_SRC_69KV_1", "SRC_69KV_1", -9.5f, 1.25f, 20.0f, 16.05f, 3.35f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_HV_LINE_1", "NODE_HV_LINE_1", -9.5f, 1.25f, 14.95f, 9.85f, 3.35f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_TR1_HV_A", "NODE_TR1_HV", -9.5f, 1.25f, 9.15f, 6.2f, 3.45f, true, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_TR1_HV_B", "NODE_TR1_HV", -9.5f, -6.0f, 3.45f, 1.05f, 4.8f, false, controller, toolManager, mats);

            // HV Bay 2 (North -> South at X = +9.5)
            CreateThreePhaseRunZ(runsRoot.transform, "Run_SRC_69KV_2", "SRC_69KV_2", 9.5f, 1.25f, 20.0f, 16.05f, 3.35f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_HV_LINE_2", "NODE_HV_LINE_2", 9.5f, 1.25f, 14.95f, 9.85f, 3.35f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_TR2_HV_A", "NODE_TR2_HV", 9.5f, 1.25f, 9.15f, 6.2f, 3.45f, true, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_TR2_HV_B", "NODE_TR2_HV", 6.0f, 9.5f, 3.45f, 1.05f, 4.8f, false, controller, toolManager, mats);

            // HV Bus Sectionalizer 89-S cross-runs (Z = 12.5)
            CreateThreePhaseRunX(runsRoot.transform, "Run_89S_West", "NODE_HV_LINE_1", -9.5f, -0.55f, 3.25f, 1.15f, 12.5f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_89S_East", "NODE_HV_LINE_2", 0.55f, 9.5f, 3.25f, 1.15f, 12.5f, false, controller, toolManager, mats);

            // LV Transformer -> Bus A / Bus B
            CreateThreePhaseRunZ(runsRoot.transform, "Run_TR1_LV", "NODE_TR1_LV", -6.0f, 0.72f, 1.6f, -2.0f, 3.15f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_TR2_LV", "NODE_TR2_LV", 6.0f, 0.72f, 1.6f, -2.0f, 3.15f, true, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_52T1_BusA", "BUS_A_13KV", -6.0f, 0.72f, -2.0f, -5.0f, 2.85f, false, controller, toolManager, mats);
            CreateThreePhaseRunZ(runsRoot.transform, "Run_52T2_BusB", "BUS_B_13KV", 6.0f, 0.72f, -2.0f, -5.0f, 2.85f, false, controller, toolManager, mats);

            // Bus-Tie 52-T bridges
            CreateThreePhaseRunX(runsRoot.transform, "Run_Tie_A", "BUS_A_13KV", -2.0f, -0.7f, 2.80f, 0.72f, -5.0f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_Tie_B", "BUS_B_13KV", 0.7f, 2.0f, 2.80f, 0.72f, -5.0f, false, controller, toolManager, mats);

            // Outgoing Feeders F1..F4
            CreateThreePhaseRunX(runsRoot.transform, "Run_BusA_F1", "BUS_A_13KV", -14.0f, -11.0f, 2.80f, 0.75f, -3.5f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_F1_Load", "NODE_F1_LOAD", -19.0f, -14.0f, 3.15f, 0.85f, -3.5f, false, controller, toolManager, mats);

            CreateThreePhaseRunX(runsRoot.transform, "Run_BusA_F4", "BUS_A_13KV", -14.0f, -11.0f, 2.80f, 0.75f, -7.5f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_F4_Aux", "NODE_F4_AUX", -18.5f, -14.0f, 2.55f, 0.45f, -7.5f, false, controller, toolManager, mats);

            CreateThreePhaseRunX(runsRoot.transform, "Run_BusB_F2", "BUS_B_13KV", 11.0f, 14.0f, 2.80f, 0.75f, -3.5f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_F2_Load", "NODE_F2_LOAD", 14.0f, 19.0f, 3.15f, 0.85f, -3.5f, false, controller, toolManager, mats);

            CreateThreePhaseRunX(runsRoot.transform, "Run_BusB_F3", "BUS_B_13KV", 11.0f, 14.0f, 2.80f, 0.75f, -7.5f, false, controller, toolManager, mats);
            CreateThreePhaseRunX(runsRoot.transform, "Run_F3_Cap", "NODE_F3_CAP", 14.0f, 19.0f, 2.45f, 0.80f, -7.5f, false, controller, toolManager, mats);
        }

        private static void CreateThreePhaseRunX(
            Transform parent, string name, string nodeId,
            float startX, float endX, float heightY, float phaseSpacing, float centerZ,
            bool addTestStub, SubstationController controller, ToolManager toolManager, MaterialSet mats)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float midX = (startX + endX) * 0.5f;
            float length = Mathf.Abs(endX - startX);
            List<Renderer> renderers = new List<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float z = centerZ + (p * phaseSpacing);
                renderers.Add(CreateCylinder($"Phase_{p}", go.transform, new Vector3(midX, heightY, z),
                    new Vector3(0.07f, length * 0.5f, 0.07f), mats.Aluminum, Quaternion.Euler(0f, 0f, 90f)).GetComponent<Renderer>());
            }

            if (addTestStub)
            {
                renderers.Add(CreateCylinder("TestDrop", go.transform, new Vector3(midX, heightY - 0.8f, centerZ - phaseSpacing),
                    new Vector3(0.06f, 0.8f, 0.06f), mats.Aluminum).GetComponent<Renderer>());
            }

            ConductorBus3D bus = go.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, renderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
        }

        private static void CreateThreePhaseRunZ(
            Transform parent, string name, string nodeId,
            float centerX, float phaseSpacing, float startZ, float endZ, float heightY,
            bool addTestStub, SubstationController controller, ToolManager toolManager, MaterialSet mats)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float midZ = (startZ + endZ) * 0.5f;
            float length = Mathf.Abs(endZ - startZ);
            List<Renderer> renderers = new List<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float x = centerX + (p * phaseSpacing);
                renderers.Add(CreateCylinder($"Phase_{p}", go.transform, new Vector3(x, heightY, midZ),
                    new Vector3(0.07f, length * 0.5f, 0.07f), mats.Aluminum, Quaternion.Euler(90f, 0f, 0f)).GetComponent<Renderer>());
            }

            if (addTestStub)
            {
                renderers.Add(CreateCylinder("TestDrop", go.transform, new Vector3(centerX - phaseSpacing, heightY - 0.8f, midZ),
                    new Vector3(0.06f, 0.8f, 0.06f), mats.Aluminum).GetComponent<Renderer>());
            }

            ConductorBus3D bus = go.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, renderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
        }

        private static void BuildControlHouse(
            Transform parent,
            SubstationController controller,
            FocusCameraController focusCam,
            Camera mainCamera,
            MaterialSet mats,
            Font font)
        {
            GameObject house = new GameObject("ControlHouse");
            house.transform.SetParent(parent, false);

            // Floor & roof: X in [-8.6, +8.6], Z in [-18.5, -11.5]
            CreateBox("Floor", house.transform, new Vector3(0f, 0.05f, -15.0f), new Vector3(17.4f, 0.1f, 7.2f), mats.ControlFloor);
            CreateBox("Roof", house.transform, new Vector3(0f, 3.85f, -15.0f), new Vector3(17.6f, 0.25f, 7.4f), mats.Concrete);
            CreateBox("RoofFascia_N", house.transform, new Vector3(0f, 3.85f, -11.24f), new Vector3(17.8f, 0.30f, 0.14f), mats.CabinetDark);
            CreateBox("RoofFascia_S", house.transform, new Vector3(0f, 3.85f, -18.76f), new Vector3(17.8f, 0.30f, 0.14f), mats.CabinetDark);
            CreateBox("RoofFascia_W", house.transform, new Vector3(-8.84f, 3.85f, -15.0f), new Vector3(0.14f, 0.30f, 7.64f), mats.CabinetDark);
            CreateBox("RoofFascia_E", house.transform, new Vector3(8.84f, 3.85f, -15.0f), new Vector3(0.14f, 0.30f, 7.64f), mats.CabinetDark);

            CreateBox("Wall_South", house.transform, new Vector3(0f, 1.95f, -18.5f), new Vector3(17.2f, 3.7f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_West", house.transform, new Vector3(-8.6f, 1.95f, -15.0f), new Vector3(0.2f, 3.7f, 7.0f), mats.ControlHouseWall);
            CreateBox("Wall_East", house.transform, new Vector3(8.6f, 1.95f, -15.0f), new Vector3(0.2f, 3.7f, 7.0f), mats.ControlHouseWall);

            // North wall (Z = -11.5): open doorway at X = [-8.2, -6.2], wide observation window X = [-5.6, +7.8]
            CreateBox("Wall_North_DoorLintel", house.transform, new Vector3(-7.2f, 3.20f, -11.5f), new Vector3(2.8f, 1.2f, 0.2f), mats.ControlHouseWall);
            CreateBox("DoorFrame_W", house.transform, new Vector3(-8.45f, 1.32f, -11.5f), new Vector3(0.12f, 2.64f, 0.26f), mats.CabinetDark);
            CreateBox("DoorFrame_E", house.transform, new Vector3(-6.22f, 1.32f, -11.5f), new Vector3(0.12f, 2.64f, 0.26f), mats.CabinetDark);
            CreateBox("DoorFrame_Top", house.transform, new Vector3(-7.33f, 2.60f, -11.5f), new Vector3(2.35f, 0.12f, 0.26f), mats.CabinetDark);
            CreateBox("Wall_North_Pillar", house.transform, new Vector3(-5.9f, 1.95f, -11.5f), new Vector3(0.6f, 3.7f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_WindowSill", house.transform, new Vector3(1.1f, 0.72f, -11.5f), new Vector3(13.6f, 1.45f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_WindowHeader", house.transform, new Vector3(1.1f, 3.52f, -11.5f), new Vector3(13.6f, 0.56f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_EastPier", house.transform, new Vector3(8.2f, 1.95f, -11.5f), new Vector3(0.8f, 3.7f, 0.2f), mats.ControlHouseWall);
            CreateBox("ObservationWindow_Glass", house.transform, new Vector3(1.1f, 2.34f, -11.5f), new Vector3(13.4f, 1.78f, 0.05f), mats.Glass);

            for (int m = 0; m < 4; m++)
            {
                float mullionX = -2.2f + (m * 2.6f);
                CreateBox($"WindowMullion_{m}", house.transform, new Vector3(mullionX, 2.34f, -11.5f), new Vector3(0.08f, 1.78f, 0.14f), mats.CabinetDark);
            }

            // Interior ceiling LED light strips & point lights
            CreateCeilingLight(house.transform, "Light_West", new Vector3(-4.0f, 3.4f, -14.8f));
            CreateCeilingLight(house.transform, "Light_East", new Vector3(4.0f, 3.4f, -14.8f));
            CreateBox("LedStrip_West", house.transform, new Vector3(-4.5f, 3.68f, -14.8f), new Vector3(3.2f, 0.05f, 0.28f), mats.LedStrip);
            CreateBox("LedStrip_Center", house.transform, new Vector3(0.0f, 3.68f, -14.8f), new Vector3(3.2f, 0.05f, 0.28f), mats.LedStrip);
            CreateBox("LedStrip_East", house.transform, new Vector3(4.5f, 3.68f, -14.8f), new Vector3(3.2f, 0.05f, 0.28f), mats.LedStrip);

            CreateWorldLabel(house.transform, "CONTROL HOUSE (DUAL BAY)", new Vector3(-7.2f, 3.45f, -11.3f), font);

            // Four side-by-side panels
            BuildBayControlPanel(house.transform, "ControlPanel_1_Bay1", "Panel 1 (Bay 1 & Bus A)",
                ControlPanelMode.Bay1BusA, "BUS_A_13KV", "TR-1",
                new[] { "52-L1", "52-T1", "52-F1", "52-F4" },
                new[] { "52-L1 (69kV)", "52-T1 (TR-1)", "52-F1 (Urban)", "52-F4 (Aux)" },
                new Vector3(-4.55f, 0f, -12.6f), controller, focusCam, mainCamera, mats, font);

            BuildBayControlPanel(house.transform, "ControlPanel_2_Bay2", "Panel 2 (Bay 2 & Bus B)",
                ControlPanelMode.Bay2BusB, "BUS_B_13KV", "TR-2",
                new[] { "52-L2", "52-T2", "52-F2", "52-F3" },
                new[] { "52-L2 (69kV)", "52-T2 (TR-2)", "52-F2 (Ind.)", "52-F3 (CapBank)" },
                new Vector3(-1.50f, 0f, -12.6f), controller, focusCam, mainCamera, mats, font);

            BuildStationTieControlPanel(house.transform, new Vector3(1.55f, 0f, -12.6f),
                controller, focusCam, mainCamera, mats, font);

            BuildProtectionControlPanel(house.transform, new Vector3(4.60f, 0f, -12.6f),
                controller, focusCam, mainCamera, mats, font);

            // 125 V DC Battery Rack & physical DC-MAIN switch cabinet on East wall
            BuildDcBatteryRackAndSwitch(house.transform, controller, mats, font);
        }

        private static void BuildBayControlPanel(
            Transform parent,
            string goName,
            string displayName,
            ControlPanelMode mode,
            string busNodeId,
            string xfmrId,
            string[] switchIds,
            string[] rowLabels,
            Vector3 localPos,
            SubstationController controller,
            FocusCameraController focusCam,
            Camera mainCamera,
            MaterialSet mats,
            Font font)
        {
            CreatePanelCabinetFrame(parent, goName, localPos, mainCamera, mats,
                out GameObject panelGo, out Transform focusAnchor, out Canvas canvas, out Renderer[] highlights);

            Text header = CreateUiText("Header", canvas.transform, font, displayName.ToUpperInvariant(),
                20, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.97f));
            header.raycastTarget = false;

            Text telemetry = CreateUiText("TelemetryText", canvas.transform, font, "Loading...",
                15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.66f), new Vector2(0.97f, 0.86f));
            telemetry.lineSpacing = 1.12f;

            Image[] lamps = new Image[4];
            Text[] statuses = new Text[4];
            Button[] closeBtns = new Button[4];
            Button[] tripBtns = new Button[4];
            Button[] modeBtns = new Button[4];
            Text[] modeTxts = new Text[4];

            float[] yMins = { 0.50f, 0.36f, 0.22f, 0.08f };
            float rowH = 0.11f;

            for (int i = 0; i < 4; i++)
            {
                CreateCompactBreakerRow(canvas.transform, font, rowLabels[i],
                    yMins[i], yMins[i] + rowH, 0.03f, 0.60f, true,
                    out lamps[i], out statuses[i], out closeBtns[i], out tripBtns[i], out modeBtns[i], out modeTxts[i]);
            }

            Text tapText = CreateUiText("OltcTapText", canvas.transform, font, "TAP: 0",
                17, FontStyle.Bold, new Color(0.60f, 0.90f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.62f, 0.44f), new Vector2(0.97f, 0.60f));

            Button tapDownBtn = CreateUiButton("BtnTapDown", canvas.transform, font, $"{xfmrId} TAP -",
                new Color(0.20f, 0.30f, 0.45f, 1f), new Vector2(0.62f, 0.26f), new Vector2(0.785f, 0.40f));

            Button tapUpBtn = CreateUiButton("BtnTapUp", canvas.transform, font, $"{xfmrId} TAP +",
                new Color(0.20f, 0.30f, 0.45f, 1f), new Vector2(0.805f, 0.26f), new Vector2(0.97f, 0.40f));

            ControlPanel3D panel3D = panelGo.AddComponent<ControlPanel3D>();
            panel3D.ConfigureBayPanel(
                controller, focusCam, focusAnchor, canvas, highlights,
                mode, displayName, busNodeId, xfmrId,
                telemetry, tapText, switchIds, lamps, statuses, closeBtns, tripBtns, tapUpBtn, tapDownBtn,
                modeBtns, modeTxts);
        }

        private static void BuildStationTieControlPanel(
            Transform parent,
            Vector3 localPos,
            SubstationController controller,
            FocusCameraController focusCam,
            Camera mainCamera,
            MaterialSet mats,
            Font font)
        {
            CreatePanelCabinetFrame(parent, "ControlPanel_3_TieAndDc", localPos, mainCamera, mats,
                out GameObject panelGo, out Transform focusAnchor, out Canvas canvas, out Renderer[] highlights);

            Text header = CreateUiText("Header", canvas.transform, font, "PANEL 3 — STATION TIE, 125V DC & SAFETY",
                20, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.97f));
            header.raycastTarget = false;

            Text telemetry = CreateUiText("TelemetryText", canvas.transform, font, "Loading...",
                15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.67f), new Vector2(0.97f, 0.86f));
            telemetry.lineSpacing = 1.12f;

            GameObject warnBox = CreatePanel("WarningBanner", canvas.transform, new Color(0.12f, 0.38f, 0.20f, 1f),
                new Vector2(0.03f, 0.54f), new Vector2(0.97f, 0.64f));
            Image warnImg = warnBox.GetComponent<Image>();
            Text warnTxt = CreateUiText("WarningText", warnBox.transform, font, "STATUS NORMAL",
                15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));

            string[] switchIds = { "52-T", "DC-MAIN" };
            string[] rowLabels = { "52-T (Bus-Tie)", "DC-MAIN (125V)" };
            Image[] lamps = new Image[2];
            Text[] statuses = new Text[2];
            Button[] closeBtns = new Button[2];
            Button[] tripBtns = new Button[2];
            Button[] modeBtns = new Button[2];
            Text[] modeTxts = new Text[2];

            CreateCompactBreakerRow(canvas.transform, font, rowLabels[0], 0.35f, 0.49f, 0.03f, 0.60f, true,
                out lamps[0], out statuses[0], out closeBtns[0], out tripBtns[0], out modeBtns[0], out modeTxts[0]);

            CreateCompactBreakerRow(canvas.transform, font, rowLabels[1], 0.14f, 0.28f, 0.03f, 0.60f, false,
                out lamps[1], out statuses[1], out closeBtns[1], out tripBtns[1], out modeBtns[1], out modeTxts[1]);

            Button interlocksBtn = CreateUiButton("BtnInterlocks", canvas.transform, font, "INTERLOCKS: ON (SAFE)",
                new Color(0.16f, 0.55f, 0.28f, 1f), new Vector2(0.62f, 0.35f), new Vector2(0.97f, 0.49f));
            Text interlocksTxt = interlocksBtn.GetComponentInChildren<Text>();
            Image interlocksImg = interlocksBtn.GetComponent<Image>();

            Button resetBtn = CreateUiButton("BtnResetStation", canvas.transform, font, "RESET STATION",
                new Color(0.24f, 0.36f, 0.54f, 1f), new Vector2(0.62f, 0.14f), new Vector2(0.97f, 0.28f));

            ControlPanel3D panel3D = panelGo.AddComponent<ControlPanel3D>();
            panel3D.ConfigureStationTiePanel(
                controller, focusCam, focusAnchor, canvas, highlights,
                "Panel 3 (Tie & 125V DC)",
                telemetry, warnImg, warnTxt, switchIds, lamps, statuses, closeBtns, tripBtns,
                interlocksBtn, interlocksTxt, interlocksImg, resetBtn, modeBtns, modeTxts);
        }

        private static void BuildProtectionControlPanel(
            Transform parent,
            Vector3 localPos,
            SubstationController controller,
            FocusCameraController focusCam,
            Camera mainCamera,
            MaterialSet mats,
            Font font)
        {
            CreatePanelCabinetFrame(parent, "ControlPanel_4_Protection", localPos, mainCamera, mats,
                out GameObject panelGo, out Transform focusAnchor, out Canvas canvas, out Renderer[] highlights);

            Text header = CreateUiText("Header", canvas.transform, font, "PANEL 4 — ANSI PROTECTION & ANNUNCIATOR",
                19, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.97f));
            header.raycastTarget = false;

            Text syncTxt = CreateUiText("SynchrocheckText", canvas.transform, font, "ANSI 25 SYNCHROCHECK: IN SYNC",
                14, FontStyle.Bold, new Color(0.50f, 0.95f, 0.60f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.78f), new Vector2(0.97f, 0.87f));

            // 10-tile Annunciator Grid (2 rows x 5 cols)
            Image[] tileImgs = new Image[10];
            Text[] tileTxts = new Text[10];
            for (int i = 0; i < 10; i++)
            {
                int row = i / 5;
                int col = i % 5;
                float xMin = 0.03f + (col * 0.19f);
                float xMax = xMin + 0.178f;
                float yMax = row == 0 ? 0.75f : 0.56f;
                float yMin = yMax - 0.17f;

                GameObject tileGo = CreatePanel($"Tile_{i}", canvas.transform, new Color(0.12f, 0.15f, 0.20f, 1f),
                    new Vector2(xMin, yMin), new Vector2(xMax, yMax));
                tileImgs[i] = tileGo.GetComponent<Image>();
                tileTxts[i] = CreateUiText("Lbl", tileGo.transform, font, $"TILE {i}",
                    11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            }

            Button ackBtn = CreateUiButton("BtnAckAlarms", canvas.transform, font, "ACK ALARMS",
                new Color(0.75f, 0.45f, 0.10f, 1f), new Vector2(0.03f, 0.23f), new Vector2(0.49f, 0.36f));
            Button resetTargetsBtn = CreateUiButton("BtnResetTargets", canvas.transform, font, "RESET TARGETS",
                new Color(0.20f, 0.36f, 0.52f, 1f), new Vector2(0.51f, 0.23f), new Vector2(0.97f, 0.36f));

            Button inj50Btn = CreateUiButton("BtnTest50F2", canvas.transform, font, "TEST 50/51 (52-F2)",
                new Color(0.58f, 0.18f, 0.16f, 1f), new Vector2(0.03f, 0.08f), new Vector2(0.34f, 0.20f));
            Button inj87Btn = CreateUiButton("BtnTest87TR1", canvas.transform, font, "TEST 87T (TR-1)",
                new Color(0.58f, 0.18f, 0.16f, 1f), new Vector2(0.36f, 0.08f), new Vector2(0.67f, 0.20f));
            Button clearBtn = CreateUiButton("BtnClearFaults", canvas.transform, font, "CLEAR FAULTS",
                new Color(0.16f, 0.50f, 0.28f, 1f), new Vector2(0.69f, 0.08f), new Vector2(0.97f, 0.20f));

            ControlPanel3D panel3D = panelGo.AddComponent<ControlPanel3D>();
            panel3D.ConfigureProtectionPanel(
                controller, focusCam, focusAnchor, canvas, highlights,
                "Panel 4 (Protection & Annunciator)",
                syncTxt, tileImgs, tileTxts, ackBtn, resetTargetsBtn, inj50Btn, inj87Btn, clearBtn);
        }

        private static void CreatePanelCabinetFrame(
            Transform parent,
            string goName,
            Vector3 localPos,
            Camera mainCamera,
            MaterialSet mats,
            out GameObject panelGo,
            out Transform focusAnchor,
            out Canvas canvas,
            out Renderer[] highlights)
        {
            panelGo = new GameObject(goName);
            panelGo.transform.SetParent(parent, false);
            panelGo.transform.localPosition = localPos;

            Renderer deskR = CreateBox("DeskBase", panelGo.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.85f, 0.96f, 0.85f), mats.CabinetDark).GetComponent<Renderer>();
            Renderer consoleR = CreateBox("ConsoleFace", panelGo.transform, new Vector3(0f, 1.50f, -0.05f), new Vector3(2.68f, 1.06f, 0.16f), mats.Steel).GetComponent<Renderer>();
            highlights = new[] { deskR, consoleR };

            GameObject focusAnchorGo = new GameObject("FocusAnchor");
            focusAnchorGo.transform.SetParent(panelGo.transform, false);
            focusAnchorGo.transform.localPosition = new Vector3(0f, 1.52f, -1.82f);
            focusAnchorGo.transform.localRotation = Quaternion.Euler(1f, 0f, 0f);
            focusAnchor = focusAnchorGo.transform;

            GameObject canvasGo = new GameObject("ControlPanelCanvas");
            canvasGo.transform.SetParent(panelGo.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.50f, -0.14f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.0024f;

            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = mainCamera;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(1060f, 420f);

            Image bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.15f, 0.98f);
        }

        private static void CreateCompactBreakerRow(
            Transform parent,
            Font font,
            string label,
            float yMin,
            float yMax,
            float xMin,
            float xMax,
            bool includeModeButton,
            out Image lamp,
            out Text statusText,
            out Button closeBtn,
            out Button tripBtn,
            out Button modeBtn,
            out Text modeText)
        {
            float w = xMax - xMin;
            Text nameTxt = CreateUiText($"Lbl_{label}", parent, font, label,
                13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(xMin, yMin), new Vector2(xMin + (w * 0.30f), yMax));
            nameTxt.raycastTarget = false;

            GameObject lampGo = new GameObject($"Lamp_{label}");
            lampGo.transform.SetParent(parent, false);
            RectTransform lampRt = lampGo.AddComponent<RectTransform>();
            lampRt.anchorMin = new Vector2(xMin + (w * 0.31f), yMin + 0.02f);
            lampRt.anchorMax = new Vector2(xMin + (w * 0.35f), yMax - 0.02f);
            lampRt.offsetMin = Vector2.zero;
            lampRt.offsetMax = Vector2.zero;
            lamp = lampGo.AddComponent<Image>();
            lamp.color = Color.red;

            statusText = CreateUiText($"Stat_{label}", parent, font, "CLOSED",
                12, FontStyle.Bold, new Color(0.9f, 0.9f, 0.9f, 1f), TextAnchor.MiddleLeft,
                new Vector2(xMin + (w * 0.36f), yMin), new Vector2(xMin + (w * 0.50f), yMax));

            closeBtn = CreateUiButton($"Close_{label}", parent, font, "CLOSE",
                new Color(0.55f, 0.18f, 0.16f, 1f),
                new Vector2(xMin + (w * 0.51f), yMin), new Vector2(xMin + (w * 0.67f), yMax));

            tripBtn = CreateUiButton($"Trip_{label}", parent, font, "TRIP",
                new Color(0.16f, 0.45f, 0.24f, 1f),
                new Vector2(xMin + (w * 0.68f), yMin), new Vector2(xMin + (w * 0.84f), yMax));

            if (includeModeButton)
            {
                modeBtn = CreateUiButton($"Mode_{label}", parent, font, "REM",
                    new Color(0.18f, 0.34f, 0.48f, 1f),
                    new Vector2(xMin + (w * 0.85f), yMin), new Vector2(xMax, yMax));
                modeText = modeBtn.GetComponentInChildren<Text>();
            }
            else
            {
                modeBtn = null;
                modeText = null;
            }
        }

        private static void BuildDcBatteryRackAndSwitch(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject rackGo = new GameObject("BatteryRack_125VDC");
            rackGo.transform.SetParent(parent, false);
            rackGo.transform.localPosition = new Vector3(7.7f, 0f, -15.8f);

            CreateBox("RackFrame", rackGo.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.95f, 1.9f, 2.8f), mats.Steel);
            for (int tier = 0; tier < 2; tier++)
            {
                float y = 0.55f + (tier * 0.75f);
                for (int c = 0; c < 6; c++)
                {
                    float z = -1.05f + (c * 0.42f);
                    CreateBox($"BatteryCell_{tier}_{c}", rackGo.transform, new Vector3(0f, y, z), new Vector3(0.55f, 0.45f, 0.30f), mats.BatteryCell);
                }
            }
            CreateWorldLabel(rackGo.transform, "125 V DC STATION BATTERY", new Vector3(-0.6f, 2.3f, 0f), font);

            // Physical DC-MAIN Switch Cabinet
            GameObject dcSwGo = new GameObject("Switch_DC-MAIN");
            dcSwGo.transform.SetParent(parent, false);
            dcSwGo.transform.localPosition = new Vector3(7.8f, 0f, -13.5f);

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Cabinet", dcSwGo.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.55f, 1.9f, 0.9f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", dcSwGo.transform, new Vector3(-0.32f, 1.85f, 0f), 0.14f, mats.LampInitial).GetComponent<Renderer>();
            GameObject padlock = CreateLotoPadlock(dcSwGo.transform, new Vector3(-0.35f, 1.1f, 0.22f), mats);
            Transform handle = CreateBox("BreakerHandle", dcSwGo.transform, new Vector3(-0.34f, 1.25f, 0f), new Vector3(0.12f, 0.25f, 0.10f), mats.Copper).transform;

            SwitchEquipment3D sw = dcSwGo.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "DC-MAIN", "BUS_DC_125V", new Transform[0],
                Vector3.zero, Vector3.zero,
                handle, new Vector3(-0.34f, 1.38f, 0f), new Vector3(-0.34f, 1.05f, 0f),
                lamp, highlights.ToArray(), padlock);

            CreateWorldLabel(dcSwGo.transform, "DC-MAIN\n125 V DC BREAKER", new Vector3(-0.4f, 2.45f, 0f), font);
        }

        private static GuideDroneController BuildGuideDrone(
            Transform yardRoot,
            SubstationController controller,
            ToolManager toolManager,
            FocusCameraController focusCam,
            Transform playerTransform,
            Transform camTransform,
            MaterialSet mats)
        {
            GameObject parkAnchorGo = new GameObject("GuideDrone_ParkAnchor");
            parkAnchorGo.transform.SetParent(yardRoot, false);
            parkAnchorGo.transform.position = new Vector3(-4.8f, 2.25f, -10.4f);

            // Deterministic equipment waypoints for the 11-stop tour & Lab 1-4 proctor beams
            GameObject wpRoot = new GameObject("DroneWaypoints");
            wpRoot.transform.SetParent(yardRoot, false);

            KeyValuePair<string, Vector3>[] anchorDefs =
            {
                new KeyValuePair<string, Vector3>("SRC_69KV_1", new Vector3(-9.5f, 3.6f, 20.0f)),
                new KeyValuePair<string, Vector3>("89-L1", new Vector3(-9.5f, 2.6f, 15.5f)),
                new KeyValuePair<string, Vector3>("52-L1", new Vector3(-9.5f, 2.5f, 9.5f)),
                new KeyValuePair<string, Vector3>("89G-HV1", new Vector3(-9.5f, 2.2f, 6.2f)),
                new KeyValuePair<string, Vector3>("TR-1", new Vector3(-6.0f, 2.5f, 2.5f)),
                new KeyValuePair<string, Vector3>("52-T1", new Vector3(-6.0f, 2.1f, -2.0f)),
                new KeyValuePair<string, Vector3>("BUS_A_13KV", new Vector3(-6.5f, 2.8f, -5.0f)),
                new KeyValuePair<string, Vector3>("52-T", new Vector3(0.0f, 2.1f, -5.0f)),
                new KeyValuePair<string, Vector3>("52-F3", new Vector3(16.5f, 2.2f, -7.5f)),
                new KeyValuePair<string, Vector3>("TR-2", new Vector3(6.0f, 2.5f, 2.5f)),
                new KeyValuePair<string, Vector3>("89-L2", new Vector3(9.5f, 2.6f, 15.5f)),
                new KeyValuePair<string, Vector3>("ControlPanel_1_Bay1", new Vector3(-4.55f, 1.55f, -12.6f)),
                new KeyValuePair<string, Vector3>("ControlPanel_2_Bay2", new Vector3(-1.50f, 1.55f, -12.6f)),
                new KeyValuePair<string, Vector3>("ControlPanel_3_TieAndDc", new Vector3(1.55f, 1.55f, -12.6f)),
                new KeyValuePair<string, Vector3>("ControlPanel_4_Protection", new Vector3(4.60f, 1.55f, -12.6f)),
                new KeyValuePair<string, Vector3>("BatteryRack_125VDC", new Vector3(7.7f, 1.4f, -15.8f))
            };

            string[] wpIds = new string[anchorDefs.Length];
            Transform[] wpTransforms = new Transform[anchorDefs.Length];
            for (int i = 0; i < anchorDefs.Length; i++)
            {
                GameObject wpGo = new GameObject($"WP_{anchorDefs[i].Key}");
                wpGo.transform.SetParent(wpRoot.transform, false);
                wpGo.transform.position = anchorDefs[i].Value;
                wpIds[i] = anchorDefs[i].Key;
                wpTransforms[i] = wpGo.transform;
            }

            GameObject droneGo = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.GuideDronePrefab, null, parkAnchorGo.transform.position, Quaternion.identity, false);
            Transform visualRootTransform;
            Transform emitterTransform;
            Renderer visorRenderer;
            Renderer glowRenderer;
            Light statusLight;

            if (droneGo != null)
            {
                droneGo.name = "GuideDrone";
                visualRootTransform = EquipmentPrefabRegistry.FindAnchorRecursive(droneGo.transform, "VisualRoot") ?? droneGo.transform;
                emitterTransform = EquipmentPrefabRegistry.FindAnchorRecursive(droneGo.transform, "BeamOrigin") ?? visualRootTransform;
                visorRenderer = FindAnchorRenderer(droneGo.transform, "Visor");
                glowRenderer = FindAnchorRenderer(droneGo.transform, "HoverGlow");
                statusLight = droneGo.GetComponentInChildren<Light>(true);
                if (statusLight == null)
                {
                    GameObject lightGo = new GameObject("DroneStatusLight");
                    lightGo.transform.SetParent(visualRootTransform, false);
                    statusLight = lightGo.AddComponent<Light>();
                    statusLight.type = LightType.Point;
                    statusLight.intensity = 1.8f;
                    statusLight.range = 4.5f;
                    statusLight.color = new Color(0.10f, 0.88f, 1.0f, 1f);
                }
            }
            else
            {
                droneGo = new GameObject("GuideDrone");
                droneGo.transform.position = parkAnchorGo.transform.position;

                GameObject visualRoot = new GameObject("VisualRoot");
                visualRoot.transform.SetParent(droneGo.transform, false);
                visualRootTransform = visualRoot.transform;

                GameObject chassis = CreateSphere("Chassis", visualRoot.transform, Vector3.zero, 0.56f, mats.DroneChassis);
                chassis.transform.localScale = new Vector3(0.54f, 0.42f, 0.58f);
                StripCollider(chassis);

                GameObject duct = CreateCylinder("HoverDuct", visualRoot.transform, new Vector3(0f, -0.14f, 0f), new Vector3(0.90f, 0.04f, 0.90f), mats.CabinetDark);
                StripCollider(duct);

                GameObject glow = CreateCylinder("HoverGlow", visualRoot.transform, new Vector3(0f, -0.15f, 0f), new Vector3(0.68f, 0.045f, 0.68f), mats.DroneVisor);
                StripCollider(glow);
                glowRenderer = glow.GetComponent<Renderer>();

                GameObject visor = CreateBox("Visor", visualRoot.transform, new Vector3(0f, 0.03f, 0.24f), new Vector3(0.34f, 0.14f, 0.10f), mats.DroneVisor);
                StripCollider(visor);
                visorRenderer = visor.GetComponent<Renderer>();

                GameObject fin = CreateBox("TopFin", visualRoot.transform, new Vector3(0f, 0.23f, -0.04f), new Vector3(0.10f, 0.10f, 0.24f), mats.CabinetDark);
                StripCollider(fin);

                GameObject emitterGo = new GameObject("BeamEmitter");
                emitterGo.transform.SetParent(visualRoot.transform, false);
                emitterGo.transform.localPosition = new Vector3(0f, -0.06f, 0.29f);
                emitterTransform = emitterGo.transform;

                GameObject lightGo = new GameObject("DroneStatusLight");
                lightGo.transform.SetParent(visualRoot.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, -0.04f, 0.34f);
                statusLight = lightGo.AddComponent<Light>();
                statusLight.type = LightType.Point;
                statusLight.intensity = 1.8f;
                statusLight.range = 4.5f;
                statusLight.color = new Color(0.10f, 0.88f, 1.0f, 1f);
            }

            GameObject beamGo = new GameObject("PointerBeam");
            beamGo.transform.SetParent(droneGo.transform, false);
            LineRenderer beam = beamGo.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.038f;
            beam.endWidth = 0.016f;
            beam.useWorldSpace = true;
            beam.sharedMaterial = mats.DroneBeam;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.enabled = false;

            AudioSource hoverSrc = droneGo.AddComponent<AudioSource>();
            hoverSrc.playOnAwake = false;
            hoverSrc.spatialBlend = 1.0f;
            hoverSrc.minDistance = 1.5f;
            hoverSrc.maxDistance = 18.0f;
            hoverSrc.rolloffMode = AudioRolloffMode.Linear;

            AudioSource chirpSrc = droneGo.AddComponent<AudioSource>();
            chirpSrc.playOnAwake = false;
            chirpSrc.spatialBlend = 0.35f;

            AudioSource voiceSrc = droneGo.AddComponent<AudioSource>();
            voiceSrc.playOnAwake = false;
            voiceSrc.loop = false;
            voiceSrc.spatialBlend = 0.35f;

            GuideDroneVoicePlayer voicePlayer = droneGo.AddComponent<GuideDroneVoicePlayer>();
            voicePlayer.Configure(voiceSrc);

            GuideDroneController drone = droneGo.AddComponent<GuideDroneController>();
            drone.Configure(
                controller, toolManager, focusCam, playerTransform, camTransform,
                parkAnchorGo.transform, visualRootTransform, emitterTransform,
                beam, visorRenderer, glowRenderer,
                statusLight, hoverSrc, chirpSrc, wpIds, wpTransforms, voicePlayer);

            return drone;
        }

        private static Transform[] CollectThreePhasePivots(Transform root)
        {
            List<Transform> pivots = new List<Transform>(3);
            string[] names = { "BladePivot_A", "BladePivot_B", "BladePivot_C" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform t = EquipmentPrefabRegistry.FindAnchorRecursive(root, names[i]);
                if (t != null)
                {
                    pivots.Add(t);
                }
            }
            return pivots.ToArray();
        }

        private static Renderer FindAnchorRenderer(Transform root, string anchorName)
        {
            Transform t = EquipmentPrefabRegistry.FindAnchorRecursive(root, anchorName);
            return t != null ? t.GetComponentInChildren<Renderer>(true) : null;
        }

        private static GameObject EnsureLotoAnchor(Transform root, Vector3 fallbackLocalPos, MaterialSet mats)
        {
            Transform t = EquipmentPrefabRegistry.FindAnchorRecursive(root, "LotoAnchor");
            if (t != null)
            {
                GameObject existing = t.gameObject;
                if (existing.GetComponentInChildren<Renderer>(true) == null)
                {
                    return CreateLotoPadlock(t, Vector3.zero, mats);
                }
                existing.SetActive(false);
                return existing;
            }

            return CreateLotoPadlock(root, fallbackLocalPos, mats);
        }

        private static void StripCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static void BuildScreenUI(
            SubstationController controller,
            FirstPersonController fps,
            FocusCameraController focusCam,
            ToolManager toolManager,
            PlayerInteractor interactor,
            Camera mainCamera,
            GuideDroneController guideDrone,
            Font font)
        {
            GameObject canvasGo = new GameObject("HUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject crosshair = new GameObject("Crosshair");
            crosshair.transform.SetParent(canvasGo.transform, false);
            RectTransform chRt = crosshair.AddComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.5f, 0.5f);
            chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.sizeDelta = new Vector2(8f, 8f);
            Image chImg = crosshair.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.raycastTarget = false;

            GameObject statusBgGo = CreatePanel("StatusBar", canvasGo.transform, new Color(0.06f, 0.08f, 0.11f, 0.78f),
                new Vector2(0.015f, 0.89f), new Vector2(0.65f, 0.985f));
            Text statusTxt = CreateUiText("StatusBarText", statusBgGo.transform, font, "SE-Lab 69/13.8 kV",
                16, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.92f));

            // Top-left red alarm badge (below StatusBar)
            GameObject warningBox = CreatePanel("WarningBadge", canvasGo.transform, new Color(0.82f, 0.12f, 0.10f, 0.95f),
                new Vector2(0.015f, 0.835f), new Vector2(0.46f, 0.882f));
            Image warningBg = warningBox.GetComponent<Image>();
            Text warningTxt = CreateUiText("WarningBadgeText", warningBox.transform, font, string.Empty,
                16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));
            warningBox.SetActive(false);

            GameObject promptBox = CreatePanel("PromptBox", canvasGo.transform, new Color(0.06f, 0.08f, 0.11f, 0.82f),
                new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.11f));
            Text promptTxt = CreateUiText("PromptText", promptBox.transform, font, string.Empty,
                18, FontStyle.Bold, new Color(0.98f, 0.92f, 0.55f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));

            GameObject toastBox = CreatePanel("ToastBanner", canvasGo.transform, new Color(0.65f, 0.25f, 0.08f, 0.92f),
                new Vector2(0.22f, 0.81f), new Vector2(0.78f, 0.88f));
            Image toastBg = toastBox.GetComponent<Image>();
            Text toastTxt = CreateUiText("ToastText", toastBox.transform, font, string.Empty,
                18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));

            InteractionHUD hud = canvasGo.AddComponent<InteractionHUD>();
            hud.Configure(controller, interactor, toolManager, focusCam,
                crosshair, promptBox, promptTxt, statusTxt, toastBox, toastBg, toastTxt,
                warningBox, warningBg, warningTxt);

            // Nameplate Modal
            GameObject npRoot = CreatePanel("NameplateModal", canvasGo.transform, new Color(0.07f, 0.09f, 0.13f, 0.96f),
                new Vector2(0.25f, 0.22f), new Vector2(0.75f, 0.78f));
            Text npTitle = CreateUiText("Title", npRoot.transform, font, "NAMEPLATE",
                24, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.94f));
            Text npSpecs = CreateUiText("Specs", npRoot.transform, font, string.Empty,
                18, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.80f));
            Text npNote = CreateUiText("Note", npRoot.transform, font, string.Empty,
                17, FontStyle.Italic, new Color(0.75f, 0.90f, 1f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.43f));
            Button npClose = CreateUiButton("CloseButton", npRoot.transform, font, "CLOSE [I / Esc]",
                new Color(0.22f, 0.34f, 0.50f, 1f), new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.13f));

            NameplateModal npModal = canvasGo.AddComponent<NameplateModal>();
            npModal.Configure(interactor, fps, focusCam, toolManager, npRoot, npTitle, npSpecs, npNote, npClose);

            // Fault Report Modal
            GameObject frRoot = CreatePanel("FaultReportModal", canvasGo.transform, new Color(0.14f, 0.04f, 0.04f, 0.97f),
                new Vector2(0.20f, 0.16f), new Vector2(0.80f, 0.84f));
            Text frHeader = CreateUiText("Header", frRoot.transform, font, "FAULT REPORT",
                26, FontStyle.Bold, new Color(1f, 0.35f, 0.30f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.95f));
            Text frSummary = CreateUiText("Summary", frRoot.transform, font, string.Empty,
                20, FontStyle.Bold, new Color(1f, 0.85f, 0.40f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.82f));
            Text frDetails = CreateUiText("Details", frRoot.transform, font, string.Empty,
                18, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.66f));
            Text frPostMortem = CreateUiText("PostMortem", frRoot.transform, font, string.Empty,
                17, FontStyle.Normal, new Color(0.92f, 0.92f, 0.95f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.42f));
            Button frReset = CreateUiButton("ResetStationButton", frRoot.transform, font, "RESET STATION",
                new Color(0.18f, 0.55f, 0.28f, 1f), new Vector2(0.18f, 0.04f), new Vector2(0.46f, 0.13f));
            Button frDismiss = CreateUiButton("DismissButton", frRoot.transform, font, "DISMISS (KEEP TRIPPED)",
                new Color(0.40f, 0.22f, 0.22f, 1f), new Vector2(0.54f, 0.04f), new Vector2(0.82f, 0.13f));

            FaultReportModal frModal = canvasGo.AddComponent<FaultReportModal>();
            frModal.Configure(controller, fps, focusCam, interactor, toolManager,
                frRoot, frHeader, frSummary, frDetails, frPostMortem, frReset, frDismiss);

            // Live 2D Field Tablet SLD
            GameObject sldRoot = CreatePanel("TabletSldPanel", canvasGo.transform, new Color(0.05f, 0.07f, 0.10f, 0.97f),
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));

            Text sldTitle = CreateUiText("SldTitle", sldRoot.transform, font,
                "FIELD TABLET — LIVE 69/13.8 kV SINGLE-LINE DIAGRAM (READ-ONLY TELEMETRY)",
                20, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.92f), new Vector2(0.84f, 0.98f));
            Button sldClose = CreateUiButton("CloseSldButton", sldRoot.transform, font, "CLOSE [Tab / Esc]",
                new Color(0.24f, 0.34f, 0.48f, 1f), new Vector2(0.85f, 0.92f), new Vector2(0.98f, 0.98f));

            GameObject diagramPanel = CreatePanel("DiagramArea", sldRoot.transform, new Color(0.08f, 0.10f, 0.14f, 1f),
                new Vector2(0.02f, 0.03f), new Vector2(0.66f, 0.90f));

            GameObject inspPanel = CreatePanel("TelemetryInspector", sldRoot.transform, new Color(0.09f, 0.12f, 0.17f, 1f),
                new Vector2(0.68f, 0.03f), new Vector2(0.98f, 0.90f));
            Text inspTitle = CreateUiText("InspectorTitle", inspPanel.transform, font, "LIVE TELEMETRY INSPECTOR",
                19, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            Text inspBody = CreateUiText("InspectorBody", inspPanel.transform, font, "Select any device or bus...",
                15, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.86f));
            inspBody.lineSpacing = 1.2f;

            TabletSldUI tabletSld = canvasGo.AddComponent<TabletSldUI>();
            tabletSld.Configure(controller, fps, focusCam, interactor, toolManager,
                sldRoot, diagramPanel.GetComponent<RectTransform>(), inspTitle, inspBody, sldClose);

            // Thermal IR Camera Viewfinder HUD
            GameObject irRoot = CreatePanel("ThermalViewfinder", canvasGo.transform, new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one);
            irRoot.GetComponent<Image>().raycastTarget = false;

            CreateUiText("IrModeBadge", irRoot.transform, font, "THERMAL IR CAM [FLIR IRONBOW]",
                18, FontStyle.Bold, new Color(1f, 0.72f, 0.25f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.91f), new Vector2(0.65f, 0.96f));

            // Center targeting reticle
            CreatePanel("Reticle_H", irRoot.transform, new Color(1f, 1f, 1f, 0.8f),
                new Vector2(0.488f, 0.499f), new Vector2(0.512f, 0.501f)).GetComponent<Image>().raycastTarget = false;
            CreatePanel("Reticle_V", irRoot.transform, new Color(1f, 1f, 1f, 0.8f),
                new Vector2(0.4993f, 0.482f), new Vector2(0.5007f, 0.518f)).GetComponent<Image>().raycastTarget = false;

            GameObject spotBox = CreatePanel("IrSpotBox", irRoot.transform, new Color(0.05f, 0.06f, 0.12f, 0.85f),
                new Vector2(0.36f, 0.40f), new Vector2(0.64f, 0.45f));
            spotBox.GetComponent<Image>().raycastTarget = false;
            Text spotText = CreateUiText("IrSpotText", spotBox.transform, font, "IR SPOT: 28.0 °C",
                17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            GameObject hotspotBox = CreatePanel("IrHotspotAlert", irRoot.transform, new Color(0.88f, 0.22f, 0.06f, 0.9f),
                new Vector2(0.30f, 0.73f), new Vector2(0.70f, 0.79f));
            Image hotspotBg = hotspotBox.GetComponent<Image>();
            hotspotBg.raycastTarget = false;
            Text hotspotTxt = CreateUiText("IrHotspotText", hotspotBox.transform, font, "HOTSPOT DETECTED",
                18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            hotspotBox.SetActive(false);

            // Right-edge Ironbow scale legend
            GameObject scaleBox = CreatePanel("IrScaleBox", irRoot.transform, new Color(0.05f, 0.06f, 0.12f, 0.85f),
                new Vector2(0.935f, 0.25f), new Vector2(0.988f, 0.75f));
            scaleBox.GetComponent<Image>().raycastTarget = false;

            GameObject scaleImgGo = new GameObject("IronbowGradient");
            scaleImgGo.transform.SetParent(scaleBox.transform, false);
            RectTransform scaleImgRt = scaleImgGo.AddComponent<RectTransform>();
            scaleImgRt.anchorMin = new Vector2(0.15f, 0.10f);
            scaleImgRt.anchorMax = new Vector2(0.45f, 0.90f);
            scaleImgRt.offsetMin = Vector2.zero;
            scaleImgRt.offsetMax = Vector2.zero;
            RawImage scaleRaw = scaleImgGo.AddComponent<RawImage>();
            scaleRaw.raycastTarget = false;

            CreateUiText("ScaleTop", scaleBox.transform, font, "110°C", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight,
                new Vector2(0.46f, 0.84f), new Vector2(0.96f, 0.92f));
            CreateUiText("ScaleMidHi", scaleBox.transform, font, "85°C", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight,
                new Vector2(0.46f, 0.58f), new Vector2(0.96f, 0.66f));
            CreateUiText("ScaleMidLo", scaleBox.transform, font, "55°C", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight,
                new Vector2(0.46f, 0.34f), new Vector2(0.96f, 0.42f));
            CreateUiText("ScaleBot", scaleBox.transform, font, "25°C", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleRight,
                new Vector2(0.46f, 0.08f), new Vector2(0.96f, 0.16f));

            ThermalCameraHUD thermalHud = canvasGo.AddComponent<ThermalCameraHUD>();
            thermalHud.Configure(controller, toolManager, focusCam, mainCamera,
                irRoot, spotText, hotspotBox, hotspotBg, hotspotTxt, scaleRaw);

            // Clamp Meter / 3-Phase Phasor Probe Panel (Right-hand non-blocking, below Lab Checklist)
            GameObject probeRoot = CreatePanel("PhasorProbePanel", canvasGo.transform, new Color(0.05f, 0.08f, 0.12f, 0.92f),
                new Vector2(0.67f, 0.12f), new Vector2(0.985f, 0.74f));
            probeRoot.GetComponent<Image>().raycastTarget = false;

            Text probeHeader = CreateUiText("ProbeHeader", probeRoot.transform, font, "3-PHASE PHASOR PROBE [LIVE]",
                15, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.98f));

            GameObject waveGo = new GameObject("WaveformPlot");
            waveGo.transform.SetParent(probeRoot.transform, false);
            RectTransform waveRt = waveGo.AddComponent<RectTransform>();
            waveRt.anchorMin = new Vector2(0.04f, 0.59f);
            waveRt.anchorMax = new Vector2(0.96f, 0.90f);
            waveRt.offsetMin = Vector2.zero;
            waveRt.offsetMax = Vector2.zero;
            RawImage waveRaw = waveGo.AddComponent<RawImage>();
            waveRaw.raycastTarget = false;

            GameObject polarGo = new GameObject("PhasorPolarDiagram");
            polarGo.transform.SetParent(probeRoot.transform, false);
            RectTransform polarRt = polarGo.AddComponent<RectTransform>();
            polarRt.anchorMin = new Vector2(0.22f, 0.21f);
            polarRt.anchorMax = new Vector2(0.78f, 0.57f);
            polarRt.offsetMin = Vector2.zero;
            polarRt.offsetMax = Vector2.zero;
            RawImage polarRaw = polarGo.AddComponent<RawImage>();
            polarRaw.raycastTarget = false;

            Text probeReadout = CreateUiText("ProbeReadout", probeRoot.transform, font, "Aim at bus or switch...",
                13, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.20f));
            probeReadout.lineSpacing = 1.15f;

            PhasorProbeHUD phasorHud = canvasGo.AddComponent<PhasorProbeHUD>();
            phasorHud.Configure(controller, toolManager, focusCam, interactor, mainCamera,
                probeRoot, probeHeader, waveRaw, polarRaw, probeReadout);

            // Lab Objective Checklist (Top-Right) & Lab Selector Modal [F1]
            GameObject checklistBox = CreatePanel("LabChecklistPanel", canvasGo.transform, new Color(0.06f, 0.09f, 0.13f, 0.88f),
                new Vector2(0.67f, 0.755f), new Vector2(0.985f, 0.985f));
            checklistBox.GetComponent<Image>().raycastTarget = false;
            Text checklistHdr = CreateUiText("ChecklistHeader", checklistBox.transform, font, "EE LAB",
                14, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.97f));
            Text checklistBody = CreateUiText("ChecklistBody", checklistBox.transform, font, string.Empty,
                12, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.82f));
            checklistBody.lineSpacing = 1.15f;
            checklistBox.SetActive(false);

            GameObject labModal = CreatePanel("LabSelectorModal", canvasGo.transform, new Color(0.06f, 0.08f, 0.12f, 0.96f),
                new Vector2(0.24f, 0.16f), new Vector2(0.76f, 0.84f));
            CreateUiText("LabModalTitle", labModal.transform, font, "SELECT EE LABORATORY SCENARIO [F1]",
                22, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));

            Button btnSandbox = CreateUiButton("BtnSandbox", labModal.transform, font, "SANDBOX MODE — Free Substation Operation",
                new Color(0.20f, 0.34f, 0.48f, 1f), new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.82f));
            Button btnLab1 = CreateUiButton("BtnLab1", labModal.transform, font, "LAB 1 — Safe N-1 Isolation & Grounding (TR-1)",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.68f));
            Button btnLab2 = CreateUiButton("BtnLab2", labModal.transform, font, "LAB 2 — Peak Voltage & Power Factor Regulation",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.54f));
            Button btnLab3 = CreateUiButton("BtnLab3", labModal.transform, font, "LAB 3 — Thermal & Protection Fault Hunting",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.40f));
            Button btnLab4 = CreateUiButton("BtnLab4", labModal.transform, font, "LAB 4 — Parallel Operation & Synchrocheck (ANSI 25)",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.26f));
            Button btnLabClose = CreateUiButton("BtnCloseLabModal", labModal.transform, font, "CLOSE [F1 / Esc]",
                new Color(0.36f, 0.22f, 0.22f, 1f), new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.12f));

            LabScenarioHUD labHud = canvasGo.AddComponent<LabScenarioHUD>();
            labHud.Configure(controller, fps, focusCam, interactor, toolManager,
                checklistBox, checklistHdr, checklistBody, labModal,
                btnSandbox, btnLab1, btnLab2, btnLab3, btnLab4, btnLabClose);

            // Guide Drone Subtitle HUD (bottom-center, cleanly above PromptBox)
            GameObject droneCard = CreatePanel("GuideDroneCard", canvasGo.transform, new Color(0.05f, 0.08f, 0.13f, 0.91f),
                new Vector2(0.23f, 0.125f), new Vector2(0.77f, 0.270f));
            droneCard.GetComponent<Image>().raycastTarget = false;

            GameObject droneAccentGo = CreatePanel("AccentBar", droneCard.transform, new Color(0.10f, 0.88f, 1.00f, 1f),
                new Vector2(0.00f, 0.00f), new Vector2(0.012f, 1.00f));
            Image droneAccent = droneAccentGo.GetComponent<Image>();
            droneAccent.raycastTarget = false;

            Text droneModeBadge = CreateUiText("ModeBadge", droneCard.transform, font, "GUIDE DRONE",
                12, FontStyle.Bold, new Color(0.10f, 0.88f, 1.00f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.78f), new Vector2(0.975f, 0.96f));
            Text droneTitle = CreateUiText("TitleText", droneCard.transform, font, "Ready",
                16, FontStyle.Bold, new Color(0.96f, 0.88f, 0.42f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.58f), new Vector2(0.975f, 0.78f));
            Text droneBody = CreateUiText("BodyText", droneCard.transform, font, string.Empty,
                13, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.025f, 0.18f), new Vector2(0.975f, 0.58f));
            droneBody.lineSpacing = 1.12f;
            Text droneFooter = CreateUiText("FooterText", droneCard.transform, font,
                "[N] Next Stop  |  [R] Repeat / Hint  |  [G] Tour / Proctor  |  [T] Dismiss",
                12, FontStyle.Bold, new Color(0.62f, 0.84f, 0.94f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.03f), new Vector2(0.975f, 0.17f));
            droneCard.SetActive(false);

            GuideDroneHUD droneHud = canvasGo.AddComponent<GuideDroneHUD>();
            droneHud.Configure(guideDrone, toolManager, droneCard, droneCard.GetComponent<RectTransform>(),
                droneAccent, droneModeBadge, droneTitle, droneBody, droneFooter);

            // Pause & Settings Menu [Esc]
            GameObject pauseRoot = CreatePanel("PauseMenuModal", canvasGo.transform, new Color(0.05f, 0.07f, 0.11f, 0.96f),
                new Vector2(0.32f, 0.13f), new Vector2(0.68f, 0.87f));
            CreateUiText("PauseTitle", pauseRoot.transform, font, "PAUSED — SETTINGS & SESSION",
                22, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));

            Button pauseResume = CreateUiButton("BtnPauseResume", pauseRoot.transform, font, "RESUME [Esc]",
                new Color(0.16f, 0.50f, 0.28f, 1f), new Vector2(0.12f, 0.76f), new Vector2(0.88f, 0.85f));

            CreateUiText("SensLabel", pauseRoot.transform, font, "Mouse Sensitivity",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.67f), new Vector2(0.68f, 0.73f));
            Text sensValTxt = CreateUiText("SensValue", pauseRoot.transform, font, "0.15",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.67f), new Vector2(0.88f, 0.73f));
            Slider sensSlider = CreateUiSlider("SensSlider", pauseRoot.transform, new Vector2(0.12f, 0.62f), new Vector2(0.88f, 0.66f));

            CreateUiText("VolLabel", pauseRoot.transform, font, "Master Volume",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.54f), new Vector2(0.68f, 0.60f));
            Text volValTxt = CreateUiText("VolValue", pauseRoot.transform, font, "85%",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.54f), new Vector2(0.88f, 0.60f));
            Slider volSlider = CreateUiSlider("VolSlider", pauseRoot.transform, new Vector2(0.12f, 0.49f), new Vector2(0.88f, 0.53f));

            CreateUiText("VoiceLabel", pauseRoot.transform, font, "Drone Voice",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.41f), new Vector2(0.68f, 0.47f));
            Text voiceValTxt = CreateUiText("VoiceValue", pauseRoot.transform, font, "90%",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.41f), new Vector2(0.88f, 0.47f));
            Slider voiceSlider = CreateUiSlider("DroneVoiceSlider", pauseRoot.transform, new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.40f));

            Button pauseReset = CreateUiButton("BtnPauseReset", pauseRoot.transform, font, "RESET STATION",
                new Color(0.22f, 0.36f, 0.52f, 1f), new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.32f));
            Button pauseMainMenu = CreateUiButton("BtnPauseMainMenu", pauseRoot.transform, font, "RETURN TO MAIN MENU",
                new Color(0.28f, 0.30f, 0.42f, 1f), new Vector2(0.12f, 0.14f), new Vector2(0.88f, 0.22f));
            Button pauseQuit = CreateUiButton("BtnPauseQuit", pauseRoot.transform, font, "QUIT",
                new Color(0.50f, 0.18f, 0.18f, 1f), new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.12f));

            PauseMenuUI pauseMenu = canvasGo.AddComponent<PauseMenuUI>();
            pauseMenu.Configure(controller, fps, focusCam, interactor, toolManager,
                tabletSld, npModal, labHud, frModal,
                pauseRoot, pauseResume, sensSlider, sensValTxt, volSlider, volValTxt,
                pauseReset, pauseMainMenu, pauseQuit,
                guideDrone != null ? guideDrone.GetComponent<GuideDroneVoicePlayer>() : null,
                voiceSlider, voiceValTxt);

            controller.ConfigureDiagnostics(interactor, thermalHud);
        }

        private static void BuildEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = esGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private static Renderer CreateStackedPorcelainInsulator(
            string name, Transform parent, Vector3 centerPos, float coreRadius, float totalHeight, int shedCount, Material porcelainMat)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.localPosition = centerPos;

            Renderer coreR = CreateCylinder("Core", group.transform, Vector3.zero,
                new Vector3(coreRadius * 2f, totalHeight * 0.5f, coreRadius * 2f), porcelainMat).GetComponent<Renderer>();

            int count = Mathf.Max(2, shedCount);
            float span = totalHeight * 0.80f;
            float shedDiam = coreRadius * 3.1f;
            float shedH = Mathf.Min(0.032f, totalHeight / (count * 3.2f));
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / (count - 1);
                float y = -span * 0.5f + (u * span);
                CreateCylinder($"Shed_{i}", group.transform, new Vector3(0f, y, 0f),
                    new Vector3(shedDiam, shedH, shedDiam), porcelainMat);
            }

            return coreR;
        }

        private static void CreateSafetyPerimeterBorder(Transform parent, float widthX, float depthZ, Material stripeMat)
        {
            float t = 0.14f;
            float y = 0.025f;
            float hx = widthX * 0.5f;
            float hz = depthZ * 0.5f;
            CreateBox("SafetyStripe_N", parent, new Vector3(0f, y, hz), new Vector3(widthX + t, 0.02f, t), stripeMat);
            CreateBox("SafetyStripe_S", parent, new Vector3(0f, y, -hz), new Vector3(widthX + t, 0.02f, t), stripeMat);
            CreateBox("SafetyStripe_W", parent, new Vector3(-hx, y, 0f), new Vector3(t, 0.02f, depthZ), stripeMat);
            CreateBox("SafetyStripe_E", parent, new Vector3(hx, y, 0f), new Vector3(t, 0.02f, depthZ), stripeMat);
        }

        private static void AddGantryLatticeBracingX(
            Transform parent, float minX, float maxX, float minY, float maxY, float z, Material steelMat)
        {
            Vector3 p00 = new Vector3(minX, minY, z);
            Vector3 p11 = new Vector3(maxX, maxY, z);
            Vector3 p10 = new Vector3(maxX, minY, z);
            Vector3 p01 = new Vector3(minX, maxY, z);
            CreateStrut("Brace_A", parent, p00, p11, 0.08f, steelMat);
            CreateStrut("Brace_B", parent, p10, p01, 0.08f, steelMat);
        }

        private static void AddGantryLatticeBracingZ(
            Transform parent, float minZ, float maxZ, float minY, float maxY, float x, Material steelMat)
        {
            Vector3 p00 = new Vector3(x, minY, minZ);
            Vector3 p11 = new Vector3(x, maxY, maxZ);
            Vector3 p10 = new Vector3(x, minY, maxZ);
            Vector3 p01 = new Vector3(x, maxY, minZ);
            CreateStrut("Brace_A", parent, p00, p11, 0.07f, steelMat);
            CreateStrut("Brace_B", parent, p10, p01, 0.07f, steelMat);
        }

        private static void CreateStrut(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.05f) return;

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * 0.5f;
            go.transform.localRotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
            go.transform.localScale = new Vector3(thickness, thickness, len);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateWarningSign(
            Transform parent, string header, string body, Color bannerColor,
            Vector3 worldPos, float yawDeg, Material steelMat, Font font)
        {
            GameObject signRoot = new GameObject($"Sign_{header}");
            signRoot.transform.SetParent(parent, false);
            signRoot.transform.position = worldPos;
            signRoot.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            CreateCylinder("Post", signRoot.transform, new Vector3(0f, 1.0f, 0f), new Vector3(0.10f, 1.0f, 0.10f), steelMat);
            CreateBox("BackingPlate", signRoot.transform, new Vector3(0f, 1.75f, 0f), new Vector3(1.55f, 0.85f, 0.06f), steelMat);

            GameObject canvasGo = new GameObject("SignCanvas");
            canvasGo.transform.SetParent(signRoot.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.75f, -0.04f);
            canvasGo.transform.localScale = Vector3.one * 0.0055f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(270f, 145f);

            Image bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.94f, 0.94f, 0.92f, 1f);
            bg.raycastTarget = false;

            GameObject hdrPanel = CreatePanel("Hdr", canvasGo.transform, bannerColor, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.95f));
            hdrPanel.GetComponent<Image>().raycastTarget = false;
            CreateUiText("HdrTxt", hdrPanel.transform, font, header, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            CreateUiText("BodyTxt", canvasGo.transform, font, body, 15, FontStyle.Bold, new Color(0.10f, 0.10f, 0.12f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.58f));
        }

        private static Slider CreateUiSlider(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = anchorMin;
            rootRt.anchorMax = anchorMax;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            GameObject bg = CreatePanel("Background", root.transform, new Color(0.14f, 0.18f, 0.24f, 1f),
                new Vector2(0f, 0.25f), new Vector2(1f, 0.75f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRt.offsetMin = Vector2.zero;
            fillAreaRt.offsetMax = Vector2.zero;

            GameObject fill = CreatePanel("Fill", fillArea.transform, new Color(0.18f, 0.68f, 0.88f, 1f),
                Vector2.zero, Vector2.one);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(root.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(8f, 0f);
            handleAreaRt.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRt = handle.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(18f, 0f);
            handleRt.anchorMin = new Vector2(0f, 0f);
            handleRt.anchorMax = new Vector2(0f, 1f);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(0.95f, 0.96f, 0.98f, 1f);

            Slider slider = root.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void CreateCeilingLight(Transform parent, string name, Vector3 localPos)
        {
            GameObject lightGo = new GameObject(name);
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = localPos;
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.intensity = 4.5f;
            l.range = 14f;
            l.color = new Color(1f, 0.98f, 0.92f, 1f);
        }

        private static void CreateWorldLabel(Transform parent, string text, Vector3 localPos, Font font)
        {
            GameObject labelGo = new GameObject("WorldLabel");
            labelGo.transform.SetParent(parent, false);
            labelGo.transform.localPosition = localPos;
            labelGo.transform.localScale = Vector3.one * 0.011f;

            Canvas c = labelGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = labelGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280f, 75f);

            Image bg = labelGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.85f);
            bg.raycastTarget = false;

            Text t = CreateUiText("LabelText", labelGo.transform, font, text,
                21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            t.raycastTarget = false;
        }

        private static GameObject CreateLotoPadlock(Transform parent, Vector3 localPos, MaterialSet mats)
        {
            GameObject padlock = CreateBox("LotoPadlock", parent, localPos, new Vector3(0.22f, 0.26f, 0.14f), mats.LotoYellow);
            padlock.SetActive(false);
            return padlock;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinder(
            string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? localRot = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 localPos, float diameter, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateUiText(
            string name, Transform parent, Font font, string content,
            int fontSize, FontStyle style, Color color, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateUiButton(
            string name, Transform parent, Font font, string label,
            Color bgColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateUiText("Text", go.transform, font, label,
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            txt.raycastTarget = false;

            return btn;
        }

        private static MaterialSet CreateOrLoadMaterials()
        {
            Texture2D gravelTex = SubstationArtAssets.GetOrCreateGravelTexture();
            Texture2D gravelNorm = SubstationArtAssets.GetOrCreateGravelNormalMap();
            Texture2D concreteTex = SubstationArtAssets.GetOrCreateConcreteTexture();
            Texture2D concreteNorm = SubstationArtAssets.GetOrCreateConcreteNormalMap();
            Texture2D steelTex = SubstationArtAssets.GetOrCreateGalvanizedSteelTexture();
            Texture2D steelNorm = SubstationArtAssets.GetOrCreateGalvanizedSteelNormalMap();
            Texture2D xfmrTex = SubstationArtAssets.GetOrCreateTransformerPaintTexture();
            Texture2D xfmrNorm = SubstationArtAssets.GetOrCreateTransformerPaintNormalMap();
            Texture2D stripeTex = SubstationArtAssets.GetOrCreateSafetyStripeTexture();
            Texture2D floorTex = SubstationArtAssets.GetOrCreateControlFloorTexture();

            return new MaterialSet
            {
                Gravel = CreateOrUpdateMaterial("M_Gravel", new Color(0.45f, 0.44f, 0.42f, 1f), 0f, 0.18f, null, gravelTex, new Vector2(24f, 24f), gravelNorm, 1.15f),
                Concrete = CreateOrUpdateMaterial("M_Concrete", new Color(0.68f, 0.69f, 0.70f, 1f), 0f, 0.28f, null, concreteTex, new Vector2(2f, 2f), concreteNorm, 0.90f),
                Steel = CreateOrUpdateMaterial("M_Steel", new Color(0.58f, 0.62f, 0.66f, 1f), 0.78f, 0.58f, null, steelTex, new Vector2(2f, 2f), steelNorm, 0.65f),
                Porcelain = CreateOrUpdateMaterial("M_Porcelain", new Color(0.52f, 0.30f, 0.22f, 1f), 0.08f, 0.84f),
                Copper = CreateOrUpdateMaterial("M_Copper", new Color(0.84f, 0.48f, 0.24f, 1f), 0.94f, 0.76f),
                Aluminum = CreateOrUpdateMaterial("M_Aluminum", new Color(0.78f, 0.81f, 0.84f, 1f), 0.92f, 0.78f),
                TransformerTank = CreateOrUpdateMaterial("M_TransformerTank", new Color(0.24f, 0.36f, 0.30f, 1f), 0.38f, 0.54f, null, xfmrTex, new Vector2(2f, 2f), xfmrNorm, 0.75f),
                CabinetDark = CreateOrUpdateMaterial("M_CabinetDark", new Color(0.18f, 0.21f, 0.25f, 1f), 0.40f, 0.48f),
                ControlHouseWall = CreateOrUpdateMaterial("M_ControlHouseWall", new Color(0.78f, 0.77f, 0.74f, 1f), 0f, 0.22f, null, concreteTex, new Vector2(3f, 2f), concreteNorm, 0.65f),
                Glass = CreateGlassMaterial("M_Glass"),
                GroundGreen = CreateOrUpdateMaterial("M_GroundGreen", new Color(0.14f, 0.62f, 0.24f, 1f), 0.25f, 0.55f),
                CapacitorCan = CreateOrUpdateMaterial("M_CapacitorCan", new Color(0.32f, 0.44f, 0.56f, 1f), 0.65f, 0.68f),
                BatteryCell = CreateOrUpdateMaterial("M_BatteryCell", new Color(0.16f, 0.38f, 0.62f, 1f), 0.2f, 0.55f),
                XRay69kV = CreateOrUpdateMaterial("M_XRay_69kV", new Color(0.95f, 0.18f, 0.14f, 1f), 0f, 0.5f, new Color(0.55f, 0.08f, 0.06f, 1f)),
                XRay13kV = CreateOrUpdateMaterial("M_XRay_13kV", new Color(0.98f, 0.65f, 0.10f, 1f), 0f, 0.5f, new Color(0.55f, 0.32f, 0.04f, 1f)),
                XRayDeEnergized = CreateOrUpdateMaterial("M_XRay_DeEnergized", new Color(0.16f, 0.46f, 0.92f, 1f), 0f, 0.5f, new Color(0.05f, 0.18f, 0.45f, 1f)),
                XRayGrounded = CreateOrUpdateMaterial("M_XRay_Grounded", new Color(0.14f, 0.82f, 0.30f, 1f), 0f, 0.5f, new Color(0.05f, 0.42f, 0.12f, 1f)),
                LampInitial = CreateOrUpdateMaterial("M_StatusLamp", Color.red, 0f, 0.8f, Color.red),
                LotoYellow = CreateOrUpdateMaterial("M_LotoYellow", new Color(0.96f, 0.84f, 0.08f, 1f), 0.1f, 0.6f, new Color(0.35f, 0.28f, 0.02f, 1f)),
                ModeLamp = CreateOrUpdateMaterial("M_ModeLamp", new Color(0.15f, 0.78f, 0.95f, 1f), 0f, 0.8f, new Color(0.15f, 0.78f, 0.95f, 1f)),
                DroneChassis = CreateOrUpdateMaterial("M_DroneChassis", new Color(0.84f, 0.88f, 0.92f, 1f), 0.35f, 0.72f),
                DroneVisor = CreateOrUpdateMaterial("M_DroneVisor", new Color(0.10f, 0.88f, 1.0f, 1f), 0f, 0.85f, new Color(0.10f, 0.88f, 1.0f, 1f) * 1.4f),
                DroneBeam = CreateOrUpdateMaterial("M_DroneBeam", new Color(0.15f, 0.92f, 1.0f, 1f), 0f, 0.8f, new Color(0.15f, 0.92f, 1.0f, 1f) * 1.6f),
                SafetyStripe = CreateOrUpdateMaterial("M_SafetyStripe", Color.white, 0f, 0.35f, null, stripeTex, new Vector2(8f, 1f)),
                ControlFloor = CreateOrUpdateMaterial("M_ControlFloor", Color.white, 0.28f, 0.60f, null, floorTex, new Vector2(8f, 4f)),
                LedStrip = CreateOrUpdateMaterial("M_LedStrip", new Color(0.95f, 0.98f, 1f, 1f), 0f, 0.8f, new Color(0.95f, 0.98f, 1f, 1f) * 1.8f),
                OilPitGravel = CreateOrUpdateMaterial("M_OilPitGravel", new Color(0.24f, 0.24f, 0.26f, 1f), 0f, 0.14f, null, gravelTex, new Vector2(4f, 4f), gravelNorm, 1.15f)
            };
        }

        private static Material CreateOrUpdateMaterial(
            string assetName, Color baseColor, float metallic, float smoothness,
            Color? emission = null, Texture2D albedoTex = null, Vector2? tiling = null,
            Texture2D normalMap = null, float bumpScale = 1.0f)
        {
            string path = $"{MaterialsFolder}/{assetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTexture("_BaseMap", albedoTex);
            mat.mainTexture = albedoTex;
            Vector2 scale = tiling ?? Vector2.one;
            mat.SetTextureScale("_BaseMap", scale);
            mat.mainTextureScale = scale;

            if (normalMap != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", scale);
                mat.SetFloat("_BumpScale", bumpScale);
            }
            else
            {
                mat.DisableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", null);
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateGlassMaterial(string assetName)
        {
            string path = $"{MaterialsFolder}/{assetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            Color glassColor = new Color(0.60f, 0.82f, 0.92f, 0.28f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", glassColor);
            mat.color = glassColor;
            mat.SetFloat("_Smoothness", 0.9f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
