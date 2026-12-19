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
        private const float EquipPadHeight = 0.14f;
        private const float ControlHouseFloorTopY = 0.10f;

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
            public Material ConcreteLight;
            public Material OuterEarth;
            public Material WarmBulkheadLight;
            public Material PortalGalvSteel;
            public Material ScadaScreen;
            public Material FireRed;
            public Material ExitGreen;
            public Material HotStickYellow;
            public Material LogbookPaper;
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

            CreateEquipmentPad(yardRoot.transform, "Pad_89-L1", new Vector3(-9.5f, 0f, 15.5f), 4.9f, 2.5f, mats.Concrete);
            BuildDisconnector(yardRoot.transform, "89-L1", "69 kV LINE 1 DISC", "NODE_HV_LINE_1", new Vector3(-9.5f, EquipPadHeight, 15.5f), substationController, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_89-L2", new Vector3(9.5f, 0f, 15.5f), 4.9f, 2.5f, mats.Concrete);
            BuildDisconnector(yardRoot.transform, "89-L2", "69 kV LINE 2 DISC", "NODE_HV_LINE_2", new Vector3(9.5f, EquipPadHeight, 15.5f), substationController, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_89-S", new Vector3(0.0f, 0f, 12.5f), 2.7f, 4.7f, mats.Concrete);
            BuildSectionalizer89S(yardRoot.transform, substationController, mats, uiFont);

            CreateEquipmentPad(yardRoot.transform, "Pad_52-L1", new Vector3(-9.5f, 0f, 9.5f), 4.9f, 2.5f, mats.Concrete);
            BuildHvBreaker(yardRoot.transform, "52-L1", "69 kV BAY 1 BREAKER", "NODE_TR1_HV", new Vector3(-9.5f, EquipPadHeight, 9.5f), substationController, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_52-L2", new Vector3(9.5f, 0f, 9.5f), 4.9f, 2.5f, mats.Concrete);
            BuildHvBreaker(yardRoot.transform, "52-L2", "69 kV BAY 2 BREAKER", "NODE_TR2_HV", new Vector3(9.5f, EquipPadHeight, 9.5f), substationController, mats, uiFont);

            CreateEquipmentPad(yardRoot.transform, "Pad_89G-HV1", new Vector3(-9.5f, 0f, 6.2f), 4.7f, 1.8f, mats.Concrete);
            BuildEarthingSwitch(yardRoot.transform, "89G-HV1", "NODE_TR1_HV", new Vector3(-9.5f, EquipPadHeight, 6.2f), substationController, toolManager, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_89G-HV2", new Vector3(9.5f, 0f, 6.2f), 4.7f, 1.8f, mats.Concrete);
            BuildEarthingSwitch(yardRoot.transform, "89G-HV2", "NODE_TR2_HV", new Vector3(9.5f, EquipPadHeight, 6.2f), substationController, toolManager, mats, uiFont);

            // Transformation Zone (TR-1, Oil Bunds, Fire Wall, TR-2)
            CreateTransformerOilBund(yardRoot.transform, "Bund_TR-1", new Vector3(-6.0f, 0f, 2.5f), 5.3f, 4.5f, mats);
            BuildTransformer(yardRoot.transform, "TR-1", "NODE_TR1_HV", "NODE_TR1_LV", new Vector3(-6.0f, EquipPadHeight, 2.5f), substationController, toolManager, mats, uiFont);
            CreateTransformerOilBund(yardRoot.transform, "Bund_TR-2", new Vector3(6.0f, 0f, 2.5f), 5.3f, 4.5f, mats);
            BuildTransformer(yardRoot.transform, "TR-2", "NODE_TR2_HV", "NODE_TR2_LV", new Vector3(6.0f, EquipPadHeight, 2.5f), substationController, toolManager, mats, uiFont);
            BuildTransformerFireWall(yardRoot.transform, mats, uiFont);

            // MV 13.8 kV Zone (Bus A/B pads remain at Y = 0.20m)
            CreateEquipmentPad(yardRoot.transform, "Pad_52-T1", new Vector3(-6.0f, 0f, -2.0f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-T1", "13.8 kV TR-1 BREAKER", "BUS_A_13KV", new Vector3(-6.0f, EquipPadHeight, -2.0f), substationController, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_52-T2", new Vector3(6.0f, 0f, -2.0f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-T2", "13.8 kV TR-2 BREAKER", "BUS_B_13KV", new Vector3(6.0f, EquipPadHeight, -2.0f), substationController, mats, uiFont);

            BuildMvBusSection(yardRoot.transform, "BUS_A_13KV", "13.8 kV MAIN BUS A", new Vector3(-6.5f, 0f, -5.0f), 9.0f, substationController, toolManager, mats, uiFont);
            BuildMvBusSection(yardRoot.transform, "BUS_B_13KV", "13.8 kV MAIN BUS B", new Vector3(6.5f, 0f, -5.0f), 9.0f, substationController, toolManager, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_52-T", new Vector3(0f, 0f, -5.0f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-T", "13.8 kV BUS-TIE BREAKER", "BUS_A_13KV", new Vector3(0f, EquipPadHeight, -5.0f), substationController, mats, uiFont);

            // Four Outgoing MV Feeders (F1, F4 on Bus A West; F2, F3 on Bus B East)
            CreateEquipmentPad(yardRoot.transform, "Pad_52-F1", new Vector3(-14.0f, 0f, -3.5f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-F1", "URBAN FEEDER 1", "NODE_F1_LOAD", new Vector3(-14.0f, EquipPadHeight, -3.5f), substationController, mats, uiFont);
            BuildFeederGantry(yardRoot.transform, "NODE_F1_LOAD", "F1 URBAN LOAD (4.5 MW)", new Vector3(-19.0f, 0f, -3.5f), substationController, toolManager, mats, uiFont);

            CreateEquipmentPad(yardRoot.transform, "Pad_52-F4", new Vector3(-14.0f, 0f, -7.5f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-F4", "AUX SERVICES BREAKER", "NODE_F4_AUX", new Vector3(-14.0f, EquipPadHeight, -7.5f), substationController, mats, uiFont);
            BuildAuxiliaryMiniTransformer(yardRoot.transform, new Vector3(-18.5f, 0f, -7.5f), substationController, toolManager, mats, uiFont);

            CreateEquipmentPad(yardRoot.transform, "Pad_52-F2", new Vector3(14.0f, 0f, -3.5f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-F2", "INDUSTRIAL FEEDER 2", "NODE_F2_LOAD", new Vector3(14.0f, EquipPadHeight, -3.5f), substationController, mats, uiFont);
            BuildFeederGantry(yardRoot.transform, "NODE_F2_LOAD", "F2 INDUSTRIAL (5.5 MW)", new Vector3(19.0f, 0f, -3.5f), substationController, toolManager, mats, uiFont);

            CreateEquipmentPad(yardRoot.transform, "Pad_52-F3", new Vector3(14.0f, 0f, -7.5f), 3.1f, 2.3f, mats.Concrete);
            BuildLvBreaker(yardRoot.transform, "52-F3", "CAP BANK BREAKER", "NODE_F3_CAP", new Vector3(14.0f, EquipPadHeight, -7.5f), substationController, mats, uiFont);
            CreateEquipmentPad(yardRoot.transform, "Pad_CapBank", new Vector3(19.0f, 0f, -7.5f), 3.7f, 3.5f, mats.Concrete);
            BuildCapacitorBankRack(yardRoot.transform, new Vector3(19.0f, EquipPadHeight, -7.5f), substationController, toolManager, mats, uiFont);

            // Overhead X-Ray Conductor Runs
            BuildConductorRuns(yardRoot.transform, substationController, toolManager, mats);

            // Control House with 4 Panels + 125V DC Battery Rack + DC-MAIN
            BuildControlHouse(yardRoot.transform, substationController, focusCam, mainCamera, mats, uiFont);

            // Attach DroneExplainableEquipment metadata & colliders for Ask Drone ([Q])
            TagAllExplainableEquipment(yardRoot.transform);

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
            sun.shadowStrength = 0.68f;
            sunGo.transform.rotation = Quaternion.Euler(44f, -36f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.84f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.58f, 0.60f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.35f, 0.32f, 1f);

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
            RenderSettings.fogDensity = 0.0045f;
            RenderSettings.fogColor = new Color(0.75f, 0.81f, 0.88f, 1f);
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

            // Outer horizon ground apron (180m x 180m) + subtle perimeter terrain berms
            BuildOuterHorizon(env.transform, mats);

            CreateBox("GravelYardPad", env.transform, new Vector3(0f, -0.1f, 1.5f), new Vector3(54f, 0.2f, 48f), mats.Gravel);

            float halfW = 26.5f;
            float minZ = -22.0f;
            float maxZ = 25.0f;
            float centerZ = (minZ + maxZ) * 0.5f;
            float depth = maxZ - minZ;

            // Perimeter concrete curbs
            CreateBox("Curb_North", env.transform, new Vector3(0f, 0.10f, maxZ), new Vector3(53.4f, 0.20f, 0.35f), mats.Concrete);
            CreateBox("Curb_South", env.transform, new Vector3(0f, 0.10f, minZ), new Vector3(53.4f, 0.20f, 0.35f), mats.Concrete);
            CreateBox("Curb_West", env.transform, new Vector3(-halfW, 0.10f, centerZ), new Vector3(0.35f, 0.20f, depth + 0.3f), mats.Concrete);
            CreateBox("Curb_East", env.transform, new Vector3(halfW, 0.10f, centerZ), new Vector3(0.35f, 0.20f, depth + 0.3f), mats.Concrete);

            // Galvanized steel perimeter security fence with barbed-wire arms & West sliding gate
            BuildPerimeterSecurityFence(env.transform, -halfW, halfW, minZ, maxZ, mats);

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

        private static void BuildOuterHorizon(Transform parent, MaterialSet mats)
        {
            GameObject horizon = new GameObject("OuterHorizon");
            horizon.transform.SetParent(parent, false);

            GameObject apron = CreateBox("OuterGroundApron", horizon.transform, new Vector3(0f, -0.10f, 1.5f),
                new Vector3(180f, 0.10f, 180f), mats.OuterEarth);
            StripCollider(apron);

            Vector3[] bermPos =
            {
                new Vector3(0f, 1.0f, 64f),
                new Vector3(-46f, 1.4f, 54f),
                new Vector3(48f, 1.2f, 56f),
                new Vector3(-62f, 1.1f, 4f),
                new Vector3(64f, 1.5f, -4f),
                new Vector3(-44f, 1.2f, -54f),
                new Vector3(46f, 1.0f, -56f),
                new Vector3(2f, 1.3f, -66f)
            };
            Vector3[] bermScale =
            {
                new Vector3(95f, 4.2f, 28f),
                new Vector3(60f, 5.4f, 26f),
                new Vector3(64f, 4.8f, 26f),
                new Vector3(28f, 4.4f, 82f),
                new Vector3(30f, 5.6f, 86f),
                new Vector3(62f, 4.8f, 28f),
                new Vector3(64f, 4.2f, 26f),
                new Vector3(92f, 5.0f, 28f)
            };

            for (int i = 0; i < bermPos.Length; i++)
            {
                GameObject berm = CreateSphere($"PerimeterBerm_{i}", horizon.transform, bermPos[i], 1f, mats.OuterEarth);
                berm.transform.localScale = bermScale[i];
                StripCollider(berm);
            }
        }

        private static void CreateEquipmentPad(
            Transform parent, string name, Vector3 centerXZ, float widthX, float depthZ, Material concreteMat)
        {
            CreateBox(name, parent, new Vector3(centerXZ.x, EquipPadHeight * 0.5f, centerXZ.z),
                new Vector3(widthX, EquipPadHeight, depthZ), concreteMat);
        }

        private static void CreateTransformerOilBund(
            Transform parent, string name, Vector3 centerXZ, float widthX, float depthZ, MaterialSet mats)
        {
            GameObject bund = new GameObject(name);
            bund.transform.SetParent(parent, false);
            bund.transform.position = new Vector3(centerXZ.x, 0f, centerXZ.z);

            // Base concrete pad (top at Y = 0.14m)
            CreateBox("BasePad", bund.transform, new Vector3(0f, EquipPadHeight * 0.5f, 0f),
                new Vector3(widthX, EquipPadHeight, depthZ), mats.Concrete);

            // Dark crushed-gravel oil containment bed
            CreateBox("OilPitGravelBed", bund.transform, new Vector3(0f, EquipPadHeight + 0.015f, 0f),
                new Vector3(widthX - 0.44f, 0.03f, depthZ - 0.44f), mats.OilPitGravel);

            // Raised concrete perimeter bund curb (0.22m high above pad -> Y = 0.14 to 0.36)
            const float curbH = 0.22f;
            const float curbT = 0.20f;
            float curbY = EquipPadHeight + (curbH * 0.5f);
            float hz = (depthZ - curbT) * 0.5f;
            float hx = (widthX - curbT) * 0.5f;
            CreateBox("BundCurb_N", bund.transform, new Vector3(0f, curbY, hz), new Vector3(widthX, curbH, curbT), mats.Concrete);
            CreateBox("BundCurb_S", bund.transform, new Vector3(0f, curbY, -hz), new Vector3(widthX, curbH, curbT), mats.Concrete);
            CreateBox("BundCurb_W", bund.transform, new Vector3(-hx, curbY, 0f), new Vector3(curbT, curbH, depthZ - (curbT * 2f)), mats.Concrete);
            CreateBox("BundCurb_E", bund.transform, new Vector3(hx, curbY, 0f), new Vector3(curbT, curbH, depthZ - (curbT * 2f)), mats.Concrete);

            CreateSafetyPerimeterBorder(bund.transform, widthX + 0.18f, depthZ + 0.18f, mats.SafetyStripe);
        }

        private static void BuildPerimeterSecurityFence(
            Transform parent, float minX, float maxX, float minZ, float maxZ, MaterialSet mats)
        {
            GameObject fenceRoot = new GameObject("SecurityFence");
            fenceRoot.transform.SetParent(parent, false);

            // Solid invisible boundary colliders so the player cannot exit the yard
            float widthX = maxX - minX;
            float depthZ = maxZ - minZ;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;
            CreateBoundaryCollider(fenceRoot.transform, "FenceBoundary_N", new Vector3(midX, 1.6f, maxZ), new Vector3(widthX + 0.4f, 3.2f, 0.25f));
            CreateBoundaryCollider(fenceRoot.transform, "FenceBoundary_S", new Vector3(midX, 1.6f, minZ), new Vector3(widthX + 0.4f, 3.2f, 0.25f));
            CreateBoundaryCollider(fenceRoot.transform, "FenceBoundary_W", new Vector3(minX, 1.6f, midZ), new Vector3(0.25f, 3.2f, depthZ + 0.4f));
            CreateBoundaryCollider(fenceRoot.transform, "FenceBoundary_E", new Vector3(maxX, 1.6f, midZ), new Vector3(0.25f, 3.2f, depthZ + 0.4f));

            // North, South, East continuous galvanized fence runs
            BuildFenceRun(fenceRoot.transform, "Fence_North", new Vector3(minX, 0.20f, maxZ), new Vector3(maxX, 0.20f, maxZ), new Vector3(0f, 0f, 1f), mats);
            BuildFenceRun(fenceRoot.transform, "Fence_South", new Vector3(maxX, 0.20f, minZ), new Vector3(minX, 0.20f, minZ), new Vector3(0f, 0f, -1f), mats);
            BuildFenceRun(fenceRoot.transform, "Fence_East", new Vector3(maxX, 0.20f, maxZ), new Vector3(maxX, 0.20f, minZ), new Vector3(1f, 0f, 0f), mats);

            // West fence split around sliding vehicular/personnel gate (Z in [-13.5, -8.5])
            BuildFenceRun(fenceRoot.transform, "Fence_West_N", new Vector3(minX, 0.20f, maxZ), new Vector3(minX, 0.20f, -8.5f), new Vector3(-1f, 0f, 0f), mats);
            BuildFenceRun(fenceRoot.transform, "Fence_West_S", new Vector3(minX, 0.20f, -13.5f), new Vector3(minX, 0.20f, minZ), new Vector3(-1f, 0f, 0f), mats);
            BuildSlidingYardGate(fenceRoot.transform, new Vector3(minX, 0.20f, -11.0f), 5.0f, mats);
        }

        private static void BuildFenceRun(
            Transform parent, string name, Vector3 startPos, Vector3 endPos, Vector3 outwardDir, MaterialSet mats)
        {
            GameObject run = new GameObject(name);
            run.transform.SetParent(parent, false);

            Vector3 diff = endPos - startPos;
            float len = diff.magnitude;
            if (len < 0.2f) return;

            Vector3 dir = diff.normalized;
            const float fenceH = 2.40f;

            // Horizontal rails (bottom, mid, top)
            float[] railYs = { 0.35f, 1.32f, fenceH - 0.08f };
            for (int r = 0; r < railYs.Length; r++)
            {
                Vector3 a = startPos + new Vector3(0f, railYs[r], 0f);
                Vector3 b = endPos + new Vector3(0f, railYs[r], 0f);
                GameObject rail = CreateStrutNoCollider($"Rail_{r}", run.transform, a, b, 0.055f, mats.Steel);
                rail.name = $"Rail_{r}";
            }

            // 3 thin barbed-wire strands along angled 45-degree outward arms
            Vector3 armDir = (outwardDir.normalized + Vector3.up).normalized;
            float[] armDists = { 0.20f, 0.42f, 0.64f };
            for (int w = 0; w < armDists.Length; w++)
            {
                Vector3 offset = new Vector3(0f, fenceH, 0f) + (armDir * armDists[w]);
                CreateStrutNoCollider($"WireStrand_{w}", run.transform, startPos + offset, endPos + offset, 0.022f, mats.Steel);
            }

            // Tubular posts every ~3.0m with angled extension arms
            int postCount = Mathf.Max(2, Mathf.RoundToInt(len / 3.0f) + 1);
            for (int i = 0; i < postCount; i++)
            {
                float t = (float)i / (postCount - 1);
                Vector3 p = Vector3.Lerp(startPos, endPos, t);
                GameObject post = CreateCylinder($"Post_{i}", run.transform, p + new Vector3(0f, fenceH * 0.5f, 0f),
                    new Vector3(0.09f, fenceH * 0.5f, 0.09f), mats.Steel);
                StripCollider(post);

                Vector3 armBase = p + new Vector3(0f, fenceH, 0f);
                Vector3 armTip = armBase + (armDir * 0.68f);
                CreateStrutNoCollider($"Arm_{i}", run.transform, armBase, armTip, 0.045f, mats.Steel);
            }

            // Closely spaced galvanized vertical palisade pickets (~0.35m spacing)
            int picketCount = Mathf.Max(2, Mathf.RoundToInt(len / 0.35f));
            for (int i = 1; i < picketCount; i++)
            {
                float t = (float)i / picketCount;
                Vector3 p = Vector3.Lerp(startPos, endPos, t);
                GameObject picket = CreateBox($"Picket_{i}", run.transform, p + new Vector3(0f, (fenceH - 0.10f) * 0.5f, 0f),
                    new Vector3(0.030f, fenceH - 0.10f, 0.030f), mats.Steel);
                StripCollider(picket);
            }
        }

        private static void BuildSlidingYardGate(Transform parent, Vector3 centerPos, float gateLengthZ, MaterialSet mats)
        {
            GameObject gate = new GameObject("WestEntrance_SlidingGate");
            gate.transform.SetParent(parent, false);
            gate.transform.position = centerPos;

            float hz = gateLengthZ * 0.5f;
            const float gateH = 2.45f;

            // Heavy gate posts with caps
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject post = CreateBox($"GatePost_{s}", gate.transform, new Vector3(0f, gateH * 0.5f, s * hz),
                    new Vector3(0.20f, gateH, 0.20f), mats.CabinetDark);
                StripCollider(post);
                GameObject cap = CreateBox($"GatePostCap_{s}", gate.transform, new Vector3(0f, gateH + 0.04f, s * hz),
                    new Vector3(0.26f, 0.08f, 0.26f), mats.ConcreteLight);
                StripCollider(cap);
            }

            // Sliding gate leaf frame & safety kickplate
            GameObject topTrack = CreateBox("TopTrack", gate.transform, new Vector3(0f, gateH - 0.06f, 0f),
                new Vector3(0.10f, 0.12f, gateLengthZ + 0.25f), mats.CabinetDark);
            StripCollider(topTrack);
            GameObject botRail = CreateBox("BottomRail", gate.transform, new Vector3(0f, 0.20f, 0f),
                new Vector3(0.08f, 0.10f, gateLengthZ - 0.2f), mats.CabinetDark);
            StripCollider(botRail);
            GameObject kick = CreateBox("SafetyKickplate", gate.transform, new Vector3(-0.05f, 0.34f, 0f),
                new Vector3(0.03f, 0.20f, gateLengthZ - 0.25f), mats.SafetyStripe);
            StripCollider(kick);

            // Diagonal X-bracing & pickets inside gate
            CreateStrutNoCollider("GateBrace_A", gate.transform, new Vector3(0f, 0.24f, -hz + 0.15f), new Vector3(0f, gateH - 0.14f, hz - 0.15f), 0.05f, mats.Steel);
            CreateStrutNoCollider("GateBrace_B", gate.transform, new Vector3(0f, 0.24f, hz - 0.15f), new Vector3(0f, gateH - 0.14f, -hz + 0.15f), 0.05f, mats.Steel);

            int pickets = 14;
            for (int i = 1; i < pickets; i++)
            {
                float z = -hz + ((gateLengthZ * i) / pickets);
                GameObject p = CreateBox($"GatePicket_{i}", gate.transform, new Vector3(0f, gateH * 0.5f, z),
                    new Vector3(0.032f, gateH - 0.24f, 0.032f), mats.Steel);
                StripCollider(p);
            }
        }

        private static GameObject CreateStrutNoCollider(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 diff = b - a;
            float len = diff.magnitude;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * 0.5f;
            if (len > 0.001f)
            {
                go.transform.localRotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
            }
            go.transform.localScale = new Vector3(thickness, thickness, Mathf.Max(0.01f, len));
            go.GetComponent<Renderer>().sharedMaterial = mat;
            StripCollider(go);
            return go;
        }

        private static void CreateBoundaryCollider(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        private static void BuildTransformerFireWall(Transform parent, MaterialSet mats, Font font)
        {
            GameObject wall = new GameObject("Transformer_FireWall");
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(0f, 0f, 2.5f);

            // Core blast wall
            CreateBox("WallCore", wall.transform, new Vector3(0f, 2.40f, 0f), new Vector3(0.45f, 4.80f, 6.20f), mats.Concrete);
            // Wider concrete footing curb
            CreateBox("FootingCurb", wall.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.95f, 0.28f, 6.65f), mats.Concrete);
            // Precast overhanging top coping cap
            CreateBox("TopCopingCap", wall.transform, new Vector3(0f, 4.90f, 0f), new Vector3(0.68f, 0.20f, 6.55f), mats.ConcreteLight);

            // Vertical structural pilasters evenly spaced on West & East faces
            float[] pilasterZs = { -2.6f, -0.87f, 0.87f, 2.6f };
            for (int i = 0; i < pilasterZs.Length; i++)
            {
                float z = pilasterZs[i];
                CreateBox($"Pilaster_W_{i}", wall.transform, new Vector3(-0.28f, 2.48f, z), new Vector3(0.18f, 4.65f, 0.30f), mats.Concrete);
                CreateBox($"Pilaster_E_{i}", wall.transform, new Vector3(0.28f, 2.48f, z), new Vector3(0.18f, 4.65f, 0.30f), mats.Concrete);
            }

            // World label lifted cleanly above the overhanging coping cap
            CreateWorldLabel(wall.transform, "FIRE WALL", new Vector3(0f, 5.65f, 0f), font, locKey: "world.fire_wall");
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

            CreateBox("Pad", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(5.8f, 0.2f, 1.8f), mats.Concrete);
            CreateBox("Leg_W", root.transform, new Vector3(-2.45f, 2.7f, 0f), new Vector3(0.32f, 5.4f, 0.32f), mats.PortalGalvSteel);
            CreateBox("Leg_E", root.transform, new Vector3(2.45f, 2.7f, 0f), new Vector3(0.32f, 5.4f, 0.32f), mats.PortalGalvSteel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 5.2f, 0f), new Vector3(5.6f, 0.34f, 0.40f), mats.PortalGalvSteel);
            AddPortalBaseplateCollar(root.transform, "BaseCollar_W", new Vector3(-2.45f, 0.24f, 0f), 0.58f, 0.08f, mats.PortalGalvSteel);
            AddPortalBaseplateCollar(root.transform, "BaseCollar_E", new Vector3(2.45f, 0.24f, 0f), 0.58f, 0.08f, mats.PortalGalvSteel);
            AddGantryLatticeBracingX(root.transform, -2.30f, 2.30f, 1.4f, 4.95f, 0f, mats.PortalGalvSteel);

            // 1.65 m phase spacing matches DS_69kV / CB_69kV / ES_69kV hero assets
            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float x = p * 1.65f;
                CreateStackedPorcelainInsulator($"Insulator_{p}", root.transform, new Vector3(x, 4.48f, 0f), 0.14f, 0.92f, 5, mats.Porcelain);
                busRenderers.Add(CreateBox($"SuspensionClamp_{p}", root.transform, new Vector3(x, 3.92f, 0f), new Vector3(0.14f, 0.14f, 0.18f), mats.Aluminum).GetComponent<Renderer>());
            }

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, $"{nodeId}\n{subtitle}", new Vector3(0f, 6.0f, 0f), font);
        }

        private static void AddPortalBaseplateCollar(
            Transform parent, string name, Vector3 centerPos, float sizeXZ, float height, Material mat)
        {
            GameObject collar = CreateBox(name, parent, centerPos, new Vector3(sizeXZ, height, sizeXZ), mat);
            StripCollider(collar);
            float bo = (sizeXZ * 0.5f) - 0.07f;
            float by = centerPos.y + (height * 0.5f) + 0.025f;
            for (int ix = -1; ix <= 1; ix += 2)
            for (int iz = -1; iz <= 1; iz += 2)
            {
                GameObject bolt = CreateCylinder($"{name}_Bolt_{ix}_{iz}", parent,
                    new Vector3(centerPos.x + (ix * bo), by, centerPos.z + (iz * bo)),
                    new Vector3(0.05f, 0.025f, 0.05f), mat);
                StripCollider(bolt);
            }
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
            Vector3 worldPos = new Vector3(0f, EquipPadHeight, 12.5f);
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
            root.transform.position = worldPos;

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
            // Shared oil bund & base pad are built via CreateTransformerOilBund around this transformer.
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

            float supportOffsetX = busLengthX * 0.32f;
            GameObject supportL = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.BusSupport13kVPrefab,
                root.transform,
                worldPos + new Vector3(-supportOffsetX, 0.20f, 0f),
                Quaternion.identity,
                alignBottomToGround: true);
            GameObject supportR = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.BusSupport13kVPrefab,
                root.transform,
                worldPos + new Vector3(supportOffsetX, 0.20f, 0f),
                Quaternion.identity,
                alignBottomToGround: true);

            if (supportL != null && supportR != null)
            {
                supportL.name = "BusSupport_L";
                supportR.name = "BusSupport_R";
            }
            else
            {
                if (supportL != null)
                {
                    UnityEngine.Object.DestroyImmediate(supportL);
                }

                if (supportR != null)
                {
                    UnityEngine.Object.DestroyImmediate(supportR);
                }

                CreateBox("Frame", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(busLengthX - 0.6f, 2.0f, 0.85f), mats.Steel);
                for (int p = -1; p <= 1; p++)
                {
                    float z = p * 0.75f;
                    CreateStackedPorcelainInsulator($"PostL_{p}", root.transform, new Vector3(-supportOffsetX, 2.45f, z), 0.10f, 0.56f, 3, mats.Porcelain);
                    CreateStackedPorcelainInsulator($"PostR_{p}", root.transform, new Vector3(supportOffsetX, 2.45f, z), 0.10f, 0.56f, 3, mats.Porcelain);
                }
            }

            List<Renderer> busRenderers = new List<Renderer>();
            const float busY = 2.80f;
            const float tubeDia = 0.09f;
            Quaternion tubeRot = Quaternion.Euler(0f, 0f, 90f);

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 0.75f;
                busRenderers.Add(CreateCylinder($"Busbar_{p}", root.transform, new Vector3(0f, busY, z),
                    new Vector3(tubeDia, busLengthX * 0.5f, tubeDia), mats.Aluminum, tubeRot).GetComponent<Renderer>());
                busRenderers.Add(CreateCylinder($"BusEndCap_{p}_L", root.transform, new Vector3(-busLengthX * 0.5f, busY, z),
                    new Vector3(tubeDia * 1.25f, 0.025f, tubeDia * 1.25f), mats.Aluminum, tubeRot).GetComponent<Renderer>());
                busRenderers.Add(CreateCylinder($"BusEndCap_{p}_R", root.transform, new Vector3(busLengthX * 0.5f, busY, z),
                    new Vector3(tubeDia * 1.25f, 0.025f, tubeDia * 1.25f), mats.Aluminum, tubeRot).GetComponent<Renderer>());
            }

            busRenderers.Add(CreateCylinder("TestStub", root.transform, new Vector3(0f, 1.95f, -0.95f), new Vector3(0.07f, 0.85f, 0.07f), mats.Aluminum).GetComponent<Renderer>());
            busRenderers.Add(CreateBox("TestStubBridge", root.transform, new Vector3(0f, busY, -0.85f), new Vector3(0.06f, 0.06f, 0.24f), mats.Aluminum).GetComponent<Renderer>());
            busRenderers.Add(CreateBox("TestStubClamp", root.transform, new Vector3(0f, busY, -0.75f), new Vector3(0.14f, 0.13f, 0.13f), mats.Aluminum).GetComponent<Renderer>());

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
            CreateBox("Leg_S", root.transform, new Vector3(0f, 2.1f, -1.4f), new Vector3(0.26f, 4.2f, 0.26f), mats.PortalGalvSteel);
            CreateBox("Leg_N", root.transform, new Vector3(0f, 2.1f, 1.4f), new Vector3(0.26f, 4.2f, 0.26f), mats.PortalGalvSteel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 4.0f, 0f), new Vector3(0.32f, 0.28f, 3.3f), mats.PortalGalvSteel);
            AddPortalBaseplateCollar(root.transform, "BaseCollar_S", new Vector3(0f, 0.235f, -1.4f), 0.48f, 0.07f, mats.PortalGalvSteel);
            AddPortalBaseplateCollar(root.transform, "BaseCollar_N", new Vector3(0f, 0.235f, 1.4f), 0.48f, 0.07f, mats.PortalGalvSteel);
            AddGantryLatticeBracingZ(root.transform, -1.28f, 1.28f, 1.1f, 3.8f, 0f, mats.PortalGalvSteel);

            // 0.75 m phase spacing matches Bus A/B & CB_13kV
            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 0.75f;
                CreateStackedPorcelainInsulator($"Insulator_{p}", root.transform, new Vector3(0f, 3.56f, z), 0.11f, 0.60f, 3, mats.Porcelain);
                busRenderers.Add(CreateBox($"SuspensionClamp_{p}", root.transform, new Vector3(0f, 3.22f, z), new Vector3(0.14f, 0.10f, 0.14f), mats.Aluminum).GetComponent<Renderer>());
            }

            // TestStub attached strictly downward beneath Phase A clamp (Z = -0.75) to Y = 1.75m
            CreateAttachedTestStub(root.transform, "TestStub_PhaseA", worldPos + new Vector3(0f, 3.22f, -0.75f), mats.Aluminum, busRenderers);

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

            CreateWorldLabel(root.transform, "NODE_F3_CAP\n2.4 MVAR CAPACITOR BANK", new Vector3(0f, 3.6f, 0f), font, locKey: "world.cap_bank");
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

            CreateBox("Foundation", root.transform, new Vector3(0f, EquipPadHeight * 0.5f, 0f), new Vector3(2.4f, EquipPadHeight, 2.4f), mats.Concrete);

            GameObject prefabInstance = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.AuxTx13kVPrefab,
                root.transform,
                worldPos + new Vector3(0f, EquipPadHeight, 0f),
                Quaternion.Euler(0f, -90f, 0f),
                alignBottomToGround: true);

            if (prefabInstance != null)
            {
                prefabInstance.name = "AuxTx_13kV";
                List<Renderer> hvTerminalRenderers = new List<Renderer>(3);
                for (int i = 0; i < 3; i++)
                {
                    Transform termTx = EquipmentPrefabRegistry.FindAnchorRecursive(prefabInstance.transform, $"HV_Terminal_{i}");
                    if (termTx != null)
                    {
                        hvTerminalRenderers.AddRange(termTx.GetComponentsInChildren<Renderer>(true));
                    }
                }

                ConductorBus3D prefabBus = root.AddComponent<ConductorBus3D>();
                prefabBus.Configure(controller, toolManager, "NODE_F4_AUX", hvTerminalRenderers.ToArray(),
                    mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

                CreateWorldLabel(root.transform, "NODE_F4_AUX\nSTATION AUX (AC/DC CHARGER)", new Vector3(0f, 3.3f, 0f), font, locKey: "world.aux_tx");
                return;
            }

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

            CreateWorldLabel(root.transform, "NODE_F4_AUX\nSTATION AUX (AC/DC CHARGER)", new Vector3(0f, 3.3f, 0f), font, locKey: "world.aux_tx");
        }

        private static Vector3[] ResolveAuxTxHvTerminals(Transform yardRoot, Vector3 fallbackCenter)
        {
            Transform auxRoot = yardRoot.Find("AuxService_NODE_F4_AUX");
            if (auxRoot != null)
            {
                Transform t0 = EquipmentPrefabRegistry.FindAnchorRecursive(auxRoot, "HV_Terminal_0");
                Transform t1 = EquipmentPrefabRegistry.FindAnchorRecursive(auxRoot, "HV_Terminal_1");
                Transform t2 = EquipmentPrefabRegistry.FindAnchorRecursive(auxRoot, "HV_Terminal_2");
                if (t0 != null && t1 != null && t2 != null)
                {
                    Vector3[] found = { t0.position, t1.position, t2.position };
                    System.Array.Sort(found, (a, b) => a.z.CompareTo(b.z));
                    return found;
                }
            }

            return new[]
            {
                new Vector3(fallbackCenter.x + 0.45f, 2.38f, fallbackCenter.z - 0.45f),
                new Vector3(fallbackCenter.x + 0.45f, 2.38f, fallbackCenter.z),
                new Vector3(fallbackCenter.x + 0.45f, 2.38f, fallbackCenter.z + 0.45f)
            };
        }

        private static Vector3[] OrderTargetsByNearest(Vector3[] sources, Vector3[] targets)
        {
            if (sources == null || targets == null || sources.Length != 3 || targets.Length != 3)
            {
                return targets;
            }

            int[,] perms =
            {
                { 0, 1, 2 },
                { 0, 2, 1 },
                { 1, 0, 2 },
                { 1, 2, 0 },
                { 2, 0, 1 },
                { 2, 1, 0 }
            };

            float bestCost = float.MaxValue;
            int bestPerm = 0;
            for (int r = 0; r < 6; r++)
            {
                float cost =
                    (sources[0] - targets[perms[r, 0]]).sqrMagnitude +
                    (sources[1] - targets[perms[r, 1]]).sqrMagnitude +
                    (sources[2] - targets[perms[r, 2]]).sqrMagnitude;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestPerm = r;
                }
            }

            return new[]
            {
                targets[perms[bestPerm, 0]],
                targets[perms[bestPerm, 1]],
                targets[perms[bestPerm, 2]]
            };
        }

        private static void BuildConductorRuns(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats)
        {
            GameObject runsRoot = new GameObject("Conductors");
            runsRoot.transform.SetParent(parent, false);

            const float hvPhaseSpacing = 1.65f;
            const float mvPhaseSpacing = 0.75f;
            const float hvRadius = 0.022f;
            const float mvRadius = 0.018f;
            const int hvSegments = 12;
            const int mvSegments = 12;

            // --- Resolve exact terminal world positions from instantiated hero equipment ---
            Vector3[] src1Clamps = { new Vector3(-9.5f - hvPhaseSpacing, 3.92f, 20.0f), new Vector3(-9.5f, 3.92f, 20.0f), new Vector3(-9.5f + hvPhaseSpacing, 3.92f, 20.0f) };
            Vector3[] src2Clamps = { new Vector3(9.5f - hvPhaseSpacing, 3.92f, 20.0f), new Vector3(9.5f, 3.92f, 20.0f), new Vector3(9.5f + hvPhaseSpacing, 3.92f, 20.0f) };

            Vector3[] tr1Hv = ResolveTransformerBushingTips(parent, "TR-1", true, new Vector3(-6.0f, EquipPadHeight, 2.5f));
            Vector3[] tr1Lv = ResolveTransformerBushingTips(parent, "TR-1", false, new Vector3(-6.0f, EquipPadHeight, 2.5f));
            Vector3[] tr2Hv = ResolveTransformerBushingTips(parent, "TR-2", true, new Vector3(6.0f, EquipPadHeight, 2.5f));
            Vector3[] tr2Lv = ResolveTransformerBushingTips(parent, "TR-2", false, new Vector3(6.0f, EquipPadHeight, 2.5f));

            Vector3[] cb1Approx = { new Vector3(-9.5f - hvPhaseSpacing, 3.49f, 9.5f), new Vector3(-9.5f, 3.49f, 9.5f), new Vector3(-9.5f + hvPhaseSpacing, 3.49f, 9.5f) };
            Vector3[] cb2Approx = { new Vector3(9.5f - hvPhaseSpacing, 3.49f, 9.5f), new Vector3(9.5f, 3.49f, 9.5f), new Vector3(9.5f + hvPhaseSpacing, 3.49f, 9.5f) };

            GameObject ds1Go = parent.Find("Switch_89-L1")?.gameObject;
            GameObject ds2Go = parent.Find("Switch_89-L2")?.gameObject;
            GameObject dsSGo = parent.Find("Switch_89-S")?.gameObject;
            GetDs69kVTerminals(ds1Go, new Vector3(-9.5f, EquipPadHeight, 15.5f), false, out Vector3[] ds1Hinge, out Vector3[] ds1Jaw);
            GetDs69kVTerminals(ds2Go, new Vector3(9.5f, EquipPadHeight, 15.5f), false, out Vector3[] ds2Hinge, out Vector3[] ds2Jaw);
            GetDs69kVTerminals(dsSGo, new Vector3(0.0f, EquipPadHeight, 12.5f), true, out Vector3[] dsSA, out Vector3[] dsSB);

            AssignIncomingOutgoingRows(ds1Hinge, ds1Jaw, src1Clamps, cb1Approx, out Vector3[] ds1In, out Vector3[] ds1Out);
            AssignIncomingOutgoingRows(ds2Hinge, ds2Jaw, src2Clamps, cb2Approx, out Vector3[] ds2In, out Vector3[] ds2Out);

            // For 89-S (rotated 90 deg), keep pole index paired across West (Bay 1) and East (Bay 2) spades.
            Vector3[] dsSWest = dsSA;
            Vector3[] dsSEast = dsSB;
            if ((dsSA[0].x + dsSA[1].x + dsSA[2].x) > (dsSB[0].x + dsSB[1].x + dsSB[2].x))
            {
                dsSWest = dsSB;
                dsSEast = dsSA;
            }
            if (dsSWest[0].z > dsSWest[2].z)
            {
                System.Array.Reverse(dsSWest);
                System.Array.Reverse(dsSEast);
            }

            GameObject cb1Go = parent.Find("Breaker_52-L1")?.gameObject;
            GameObject cb2Go = parent.Find("Breaker_52-L2")?.gameObject;
            GetCb69kVTerminals(cb1Go, new Vector3(-9.5f, EquipPadHeight, 9.5f), out Vector3[] cb1A, out Vector3[] cb1B);
            GetCb69kVTerminals(cb2Go, new Vector3(9.5f, EquipPadHeight, 9.5f), out Vector3[] cb2A, out Vector3[] cb2B);
            AssignIncomingOutgoingRows(cb1A, cb1B, ds1Out, tr1Hv, out Vector3[] cb1In, out Vector3[] cb1Out);
            AssignIncomingOutgoingRows(cb2A, cb2B, ds2Out, tr2Hv, out Vector3[] cb2In, out Vector3[] cb2Out);

            GameObject es1Go = parent.Find("EarthingSwitch_89G-HV1")?.gameObject;
            GameObject es2Go = parent.Find("EarthingSwitch_89G-HV2")?.gameObject;
            Vector3[] es1Pads = GetEs69kVLiveTerminals(es1Go, new Vector3(-9.5f, EquipPadHeight, 6.2f));
            Vector3[] es2Pads = GetEs69kVLiveTerminals(es2Go, new Vector3(9.5f, EquipPadHeight, 6.2f));

            // --- 13.8 kV Bus & Feeder Endpoints ---
            Vector3[] busATapsFromT1 = { new Vector3(-6.0f - mvPhaseSpacing, 2.80f, -5.75f), new Vector3(-6.0f, 2.80f, -5.00f), new Vector3(-6.0f + mvPhaseSpacing, 2.80f, -4.25f) };
            Vector3[] busBTapsFromT2 = { new Vector3(6.0f - mvPhaseSpacing, 2.80f, -5.75f), new Vector3(6.0f, 2.80f, -5.00f), new Vector3(6.0f + mvPhaseSpacing, 2.80f, -4.25f) };
            Vector3[] busAEast = { new Vector3(-2.15f, 2.80f, -5.75f), new Vector3(-2.15f, 2.80f, -5.00f), new Vector3(-2.15f, 2.80f, -4.25f) };
            Vector3[] busBWest = { new Vector3(2.15f, 2.80f, -5.75f), new Vector3(2.15f, 2.80f, -5.00f), new Vector3(2.15f, 2.80f, -4.25f) };
            Vector3[] busAWest = { new Vector3(-10.85f, 2.80f, -5.75f), new Vector3(-10.85f, 2.80f, -5.00f), new Vector3(-10.85f, 2.80f, -4.25f) };
            Vector3[] busBEast = { new Vector3(10.85f, 2.80f, -5.75f), new Vector3(10.85f, 2.80f, -5.00f), new Vector3(10.85f, 2.80f, -4.25f) };

            Vector3[] capSpades = ResolveCapBankIncomingSpades(parent, new Vector3(19.0f, EquipPadHeight, -7.5f));
            Vector3[] f1Gantry = { new Vector3(-19.0f, 3.22f, -3.5f - mvPhaseSpacing), new Vector3(-19.0f, 3.22f, -3.5f), new Vector3(-19.0f, 3.22f, -3.5f + mvPhaseSpacing) };
            Vector3[] f2Gantry = { new Vector3(19.0f, 3.22f, -3.5f - mvPhaseSpacing), new Vector3(19.0f, 3.22f, -3.5f), new Vector3(19.0f, 3.22f, -3.5f + mvPhaseSpacing) };
            Vector3[] auxTerms = ResolveAuxTxHvTerminals(parent, new Vector3(-18.5f, EquipPadHeight, -7.5f));

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-T1")?.gameObject, new Vector3(-6.0f, EquipPadHeight, -2.0f), out Vector3[] cbT1A, out Vector3[] cbT1B);
            AssignIncomingOutgoingRows(cbT1A, cbT1B, tr1Lv, busATapsFromT1, out Vector3[] cbT1In, out Vector3[] cbT1Out);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-T2")?.gameObject, new Vector3(6.0f, EquipPadHeight, -2.0f), out Vector3[] cbT2A, out Vector3[] cbT2B);
            AssignIncomingOutgoingRows(cbT2A, cbT2B, tr2Lv, busBTapsFromT2, out Vector3[] cbT2In, out Vector3[] cbT2Out);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-T")?.gameObject, new Vector3(0.0f, EquipPadHeight, -5.0f), out Vector3[] cbTA, out Vector3[] cbTB);
            AssignIncomingOutgoingRows(cbTA, cbTB, busAEast, busBWest, out Vector3[] cbTIn, out Vector3[] cbTOut);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-F1")?.gameObject, new Vector3(-14.0f, EquipPadHeight, -3.5f), out Vector3[] cbF1A, out Vector3[] cbF1B);
            AssignIncomingOutgoingRows(cbF1A, cbF1B, busAWest, f1Gantry, out Vector3[] cbF1In, out Vector3[] cbF1Out);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-F4")?.gameObject, new Vector3(-14.0f, EquipPadHeight, -7.5f), out Vector3[] cbF4A, out Vector3[] cbF4B);
            AssignIncomingOutgoingRows(cbF4A, cbF4B, busAWest, auxTerms, out Vector3[] cbF4In, out Vector3[] cbF4Out);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-F2")?.gameObject, new Vector3(14.0f, EquipPadHeight, -3.5f), out Vector3[] cbF2A, out Vector3[] cbF2B);
            AssignIncomingOutgoingRows(cbF2A, cbF2B, busBEast, f2Gantry, out Vector3[] cbF2In, out Vector3[] cbF2Out);

            GetCb13kVRoofBushingTips(parent.Find("Breaker_52-F3")?.gameObject, new Vector3(14.0f, EquipPadHeight, -7.5f), out Vector3[] cbF3A, out Vector3[] cbF3B);
            AssignIncomingOutgoingRows(cbF3A, cbF3B, busBEast, capSpades, out Vector3[] cbF3In, out Vector3[] cbF3Out);

            // --- 1. SRC_69KV_1 & SRC_69KV_2: Portal insulator tips -> 89-L1/L2 incoming spades ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_SRC_69KV_1", "SRC_69KV_1", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "SRC1", src1Clamps, ds1In, 0.22f, hvRadius, hvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(src1Clamps[0], ds1In[0], 0.22f, 0.50f);
                CreateAttachedTestStub(grp, "SRC1_TestStub", testPt, mats.Aluminum, list);
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_SRC_69KV_2", "SRC_69KV_2", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "SRC2", src2Clamps, ds2In, 0.22f, hvRadius, hvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(src2Clamps[0], ds2In[0], 0.22f, 0.50f);
                CreateAttachedTestStub(grp, "SRC2_TestStub", testPt, mats.Aluminum, list);
            });

            // --- 2. NODE_HV_LINE_1 & NODE_HV_LINE_2: 89-L1/L2 outgoing spades -> 52-L1/L2 incoming + closest-point T-taps to 89-S ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_HV_LINE_1", "NODE_HV_LINE_1", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "HVL1_Main", ds1Out, cb1In, 0.14f, hvRadius, hvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(ds1Out[0], cb1In[0], 0.14f, 0.50f);
                CreateAttachedTestStub(grp, "HVL1_TestStub", testPt, mats.Aluminum, list);

                for (int p = 0; p < 3; p++)
                {
                    Vector3 tapPt = SampleClosestPointOnCatenary(ds1Out[p], cb1In[p], 0.14f, dsSWest[p], 0.12f, 0.88f);
                    CreateBoltedClamp(grp, $"HVL1_TieClamp_{p}", tapPt, new Vector3(0.11f, 0.09f, 0.11f), mats.Aluminum, list);
                    CreateCatenaryCable($"HVL1_To_89S_P{p}", grp, tapPt, dsSWest[p], 0.20f, hvRadius, hvSegments, mats.Aluminum, list, addEndClamps: true);
                }
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_HV_LINE_2", "NODE_HV_LINE_2", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "HVL2_Main", ds2Out, cb2In, 0.14f, hvRadius, hvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(ds2Out[0], cb2In[0], 0.14f, 0.50f);
                CreateAttachedTestStub(grp, "HVL2_TestStub", testPt, mats.Aluminum, list);

                for (int p = 0; p < 3; p++)
                {
                    Vector3 tapPt = SampleClosestPointOnCatenary(ds2Out[p], cb2In[p], 0.14f, dsSEast[p], 0.12f, 0.88f);
                    CreateBoltedClamp(grp, $"HVL2_TieClamp_{p}", tapPt, new Vector3(0.11f, 0.09f, 0.11f), mats.Aluminum, list);
                    CreateCatenaryCable($"HVL2_To_89S_P{p}", grp, dsSEast[p], tapPt, 0.20f, hvRadius, hvSegments, mats.Aluminum, list, addEndClamps: true);
                }
            });

            // --- 3. NODE_TR1_HV & NODE_TR2_HV: 52-L1/L2 outgoing -> TR-1/2 HV tips + closest-point T-tap jumper to 89G-HV1/2 live jaw ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_TR1_HV", "NODE_TR1_HV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "TR1HV_Main", cb1Out, tr1Hv, 0.20f, hvRadius, hvSegments, mats.Aluminum, list);
                for (int p = 0; p < 3; p++)
                {
                    Vector3 tapPt = SampleClosestPointOnCatenary(cb1Out[p], tr1Hv[p], 0.20f, es1Pads[p], 0.10f, 0.90f);
                    CreateBoltedClamp(grp, $"TR1HV_GndTapClamp_{p}", tapPt, new Vector3(0.11f, 0.09f, 0.11f), mats.Aluminum, list);
                    CreateCatenaryCable($"TR1HV_To89G_P{p}", grp, tapPt, es1Pads[p], 0.06f, hvRadius, 8, mats.Aluminum, list, addEndClamps: true);
                }
                Vector3 testPt = EvaluateCatenaryPoint(cb1Out[0], tr1Hv[0], 0.20f, 0.28f);
                CreateAttachedTestStub(grp, "TR1HV_TestStub", testPt, mats.Aluminum, list);
            });

            Vector3 es2TapPt0 = Vector3.zero;
            BuildNodeSpanGroup(runsRoot.transform, "Run_TR2_HV", "NODE_TR2_HV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "TR2HV_Main", cb2Out, tr2Hv, 0.20f, hvRadius, hvSegments, mats.Aluminum, list);
                for (int p = 0; p < 3; p++)
                {
                    Vector3 tapPt = SampleClosestPointOnCatenary(cb2Out[p], tr2Hv[p], 0.20f, es2Pads[p], 0.10f, 0.90f);
                    if (p == 0) es2TapPt0 = tapPt;
                    CreateBoltedClamp(grp, $"TR2HV_GndTapClamp_{p}", tapPt, new Vector3(0.11f, 0.09f, 0.11f), mats.Aluminum, list);
                    CreateCatenaryCable($"TR2HV_To89G_P{p}", grp, tapPt, es2Pads[p], 0.06f, hvRadius, 8, mats.Aluminum, list, addEndClamps: true);
                }
                Vector3 testPt = EvaluateCatenaryPoint(cb2Out[0], tr2Hv[0], 0.20f, 0.28f);
                CreateAttachedTestStub(grp, "TR2HV_TestStub", testPt, mats.Aluminum, list);
            });

            // --- 4. NODE_TR1_LV & NODE_TR2_LV ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_TR1_LV", "NODE_TR1_LV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "TR1LV", tr1Lv, cbT1In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(tr1Lv[0], cbT1In[0], 0.12f, 0.50f);
                CreateAttachedTestStub(grp, "TR1LV_TestStub", testPt, mats.Aluminum, list);
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_TR2_LV", "NODE_TR2_LV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "TR2LV", tr2Lv, cbT2In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
                Vector3 testPt = EvaluateCatenaryPoint(tr2Lv[0], cbT2In[0], 0.12f, 0.50f);
                CreateAttachedTestStub(grp, "TR2LV_TestStub", testPt, mats.Aluminum, list);
            });

            // --- 5. BUS_A_13KV & BUS_B_13KV (tubular busbars at Y = 2.80m, Z = -5.75, -5.00, -4.25) ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_BUS_A_13KV", "BUS_A_13KV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "BusA_From52T1", cbT1Out, busATapsFromT1, 0.10f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusA_To52T", busAEast, cbTIn, 0.08f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusA_To52F1", busAWest, cbF1In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusA_To52F4", busAWest, cbF4In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_BUS_B_13KV", "BUS_B_13KV", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "BusB_From52T2", cbT2Out, busBTapsFromT2, 0.10f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusB_To52T", busBWest, cbTOut, 0.08f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusB_To52F2", busBEast, cbF2In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
                WireThreePhaseCables(grp, "BusB_To52F3", busBEast, cbF3In, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            // --- 6. Outgoing Feeders F1..F4 ---
            BuildNodeSpanGroup(runsRoot.transform, "Run_F1_Load", "NODE_F1_LOAD", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "F1_ToGantry", cbF1Out, f1Gantry, 0.14f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_F2_Load", "NODE_F2_LOAD", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "F2_ToGantry", cbF2Out, f2Gantry, 0.14f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            Vector3[] auxMatched = OrderTargetsByNearest(cbF4Out, auxTerms);
            BuildNodeSpanGroup(runsRoot.transform, "Run_F4_Aux", "NODE_F4_AUX", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "F4_ToAux", cbF4Out, auxMatched, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            BuildNodeSpanGroup(runsRoot.transform, "Run_F3_Cap", "NODE_F3_CAP", controller, toolManager, mats, (grp, list) =>
            {
                WireThreePhaseCables(grp, "F3_ToCap", cbF3Out, capSpades, 0.12f, mvRadius, mvSegments, mats.Aluminum, list);
            });

            Debug.Log(
                "[SE-Lab] Measured World Terminals (Phase 0):\n" +
                $"  52-L2    In  = ({cb2In[0].x:F2}, {cb2In[0].y:F2}, {cb2In[0].z:F2}) | Out = ({cb2Out[0].x:F2}, {cb2Out[0].y:F2}, {cb2Out[0].z:F2})\n" +
                $"  89G-HV2  Jaw = ({es2Pads[0].x:F2}, {es2Pads[0].y:F2}, {es2Pads[0].z:F2}) | Tap = ({es2TapPt0.x:F2}, {es2TapPt0.y:F2}, {es2TapPt0.z:F2})\n" +
                $"  89-S     W   = ({dsSWest[0].x:F2}, {dsSWest[0].y:F2}, {dsSWest[0].z:F2}) | E   = ({dsSEast[0].x:F2}, {dsSEast[0].y:F2}, {dsSEast[0].z:F2})\n" +
                $"  52-F4    In  = ({cbF4In[0].x:F2}, {cbF4In[0].y:F2}, {cbF4In[0].z:F2}) | Out = ({cbF4Out[0].x:F2}, {cbF4Out[0].y:F2}, {cbF4Out[0].z:F2})\n" +
                $"  AuxTx    In  = ({auxMatched[0].x:F2}, {auxMatched[0].y:F2}, {auxMatched[0].z:F2})\n" +
                $"  CapBank  In  = ({capSpades[0].x:F2}, {capSpades[0].y:F2}, {capSpades[0].z:F2})");
        }

        private static void BuildNodeSpanGroup(
            Transform parent,
            string groupName,
            string nodeId,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            System.Action<Transform, List<Renderer>> buildAction)
        {
            GameObject go = new GameObject(groupName);
            go.transform.SetParent(parent, false);
            List<Renderer> renderers = new List<Renderer>();
            buildAction?.Invoke(go.transform, renderers);

            ConductorBus3D bus = go.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, nodeId, renderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);
        }

        private static void WireThreePhaseCables(
            Transform parent,
            string prefix,
            Vector3[] starts,
            Vector3[] ends,
            float sagMeters,
            float radius,
            int segments,
            Material mat,
            List<Renderer> registerRenderers)
        {
            int count = Mathf.Min(starts.Length, ends.Length);
            for (int p = 0; p < count; p++)
            {
                CreateCatenaryCable($"{prefix}_P{p}", parent, starts[p], ends[p], sagMeters, radius, segments, mat, registerRenderers, addEndClamps: true);
            }
        }

        private static Vector3 EvaluateCatenaryPoint(Vector3 start, Vector3 end, float sagMeters, float t)
        {
            return Vector3.Lerp(start, end, t) - (Vector3.up * (4f * sagMeters * t * (1f - t)));
        }

        /// <summary>
        /// Builds a smooth curved catenary cable using oriented primitive cylinders and joint spheres
        /// so every conductor serializes directly inside the .unity scene with zero missing mesh assets.
        /// </summary>
        private static GameObject CreateCatenaryCable(
            string name,
            Transform parent,
            Vector3 worldStart,
            Vector3 worldEnd,
            float sagMeters,
            float radius,
            int segments,
            Material mat,
            List<Renderer> registerRenderers,
            bool addEndClamps = true)
        {
            segments = Mathf.Max(2, segments);
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            Vector3[] pts = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                pts[i] = EvaluateCatenaryPoint(worldStart, worldEnd, sagMeters, t);
            }

            float diameter = radius * 2f;
            float jointDia = radius * 2.02f;

            for (int i = 0; i < segments; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 diff = b - a;
                float segLen = diff.magnitude;
                if (segLen < 0.001f) continue;

                Quaternion rot = Quaternion.FromToRotation(Vector3.up, diff.normalized);
                GameObject seg = CreateCylinder($"Seg_{i}", root.transform, (a + b) * 0.5f,
                    new Vector3(diameter, segLen * 0.5f, diameter), mat, rot);
                seg.transform.position = (a + b) * 0.5f;
                seg.transform.rotation = rot;
                if (registerRenderers != null)
                {
                    registerRenderers.Add(seg.GetComponent<Renderer>());
                }

                if (i > 0)
                {
                    GameObject joint = CreateSphere($"Joint_{i}", root.transform, a, jointDia, mat);
                    joint.transform.position = a;
                    StripCollider(joint);
                    if (registerRenderers != null)
                    {
                        registerRenderers.Add(joint.GetComponent<Renderer>());
                    }
                }
            }

            if (addEndClamps)
            {
                CreateBoltedClamp(root.transform, "Clamp_Start", worldStart, new Vector3(0.09f, 0.07f, 0.09f), mat, registerRenderers);
                CreateBoltedClamp(root.transform, "Clamp_End", worldEnd, new Vector3(0.09f, 0.07f, 0.09f), mat, registerRenderers);
            }

            return root;
        }

        private static void CreateBoltedClamp(
            Transform parent, string name, Vector3 worldPos, Vector3 size, Material mat, List<Renderer> renderers)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = size;
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (renderers != null)
            {
                renderers.Add(r);
            }
        }

        /// <summary>
        /// Places a compact T-clamp on the overhead wire and hangs a vertical test rod strictly
        /// downward to Y = 1.75m so it never protrudes above the conductor.
        /// </summary>
        private static void CreateAttachedTestStub(
            Transform parent, string name, Vector3 wireWorldPos, Material mat, List<Renderer> renderers)
        {
            CreateBoltedClamp(parent, $"{name}_Clamp", wireWorldPos, new Vector3(0.09f, 0.07f, 0.09f), mat, renderers);
            const float bottomY = 1.75f;
            float stubLen = Mathf.Max(0.40f, wireWorldPos.y - bottomY);
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = name;
            rod.transform.SetParent(parent, false);
            rod.transform.position = new Vector3(wireWorldPos.x, wireWorldPos.y - (stubLen * 0.5f), wireWorldPos.z);
            rod.transform.localScale = new Vector3(0.055f, stubLen * 0.5f, 0.055f);
            Renderer r = rod.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (renderers != null)
            {
                renderers.Add(r);
            }
        }

        private static Vector3[] ResolveTransformerBushingTips(Transform yardRoot, string xfmrId, bool isHv, Vector3 fallbackCenter)
        {
            Transform xfmr = yardRoot.Find($"Transformer_{xfmrId}");
            List<Vector3> found = new List<Vector3>(3);
            if (xfmr != null)
            {
                string[] names = isHv
                    ? new[] { "HV_Bushing_A", "HV_Bushing_B", "HV_Bushing_C" }
                    : new[] { "LV_Bushing_A", "LV_Bushing_B", "LV_Bushing_C" };
                for (int i = 0; i < names.Length; i++)
                {
                    Transform t = EquipmentPrefabRegistry.FindAnchorRecursive(xfmr, names[i]);
                    if (t != null && TryGetCombinedBounds(t, out Bounds b))
                    {
                        found.Add(new Vector3(b.center.x, b.max.y - 0.03f, b.center.z));
                    }
                }
            }

            if (found.Count == 3)
            {
                found.Sort((a, b) => a.x.CompareTo(b.x));
                return found.ToArray();
            }

            float zOff = isHv ? 0.90f : -0.90f;
            float yTip = fallbackCenter.y + (isHv ? 3.85f : 3.45f);
            float spacing = isHv ? 1.05f : 0.95f;
            return new[]
            {
                new Vector3(fallbackCenter.x - spacing, yTip, fallbackCenter.z + zOff),
                new Vector3(fallbackCenter.x, yTip, fallbackCenter.z + zOff),
                new Vector3(fallbackCenter.x + spacing, yTip, fallbackCenter.z + zOff)
            };
        }

        private static bool IsIgnoredTerminalTransform(Transform t, Transform root, bool ignoreBlades)
        {
            Transform cur = t;
            while (cur != null && cur != root)
            {
                string n = cur.name;
                if (n.IndexOf("StatusLamp", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ModeLamp", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ModeLed", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("MechFlag", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("OverloadBeacon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Loto", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("WorldLabel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("AutoBodyCollider", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (ignoreBlades && (n.IndexOf("BladePivot", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      n.IndexOf("Blade_", System.StringComparison.OrdinalIgnoreCase) >= 0)))
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static List<Vector3> CollectLocalVertices(Transform root, string[] materialKeywords, bool ignoreBlades)
        {
            List<Vector3> results = new List<Vector3>();
            if (root == null) return results;

            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            bool filterByMaterial = materialKeywords != null && materialKeywords.Length > 0;

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                if (IsIgnoredTerminalTransform(mf.transform, root, ignoreBlades)) continue;

                Mesh mesh = mf.sharedMesh;
                Vector3[] verts;
                try
                {
                    verts = mesh.vertices;
                }
                catch (System.Exception)
                {
                    continue;
                }
                if (verts == null || verts.Length == 0) continue;

                Transform mfTx = mf.transform;
                if (!filterByMaterial)
                {
                    for (int v = 0; v < verts.Length; v++)
                    {
                        results.Add(root.InverseTransformPoint(mfTx.TransformPoint(verts[v])));
                    }
                    continue;
                }

                MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                Material[] mats = mr.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                int subCount = Mathf.Min(mesh.subMeshCount, mats.Length);
                HashSet<int> indices = null;
                for (int s = 0; s < subCount; s++)
                {
                    Material m = mats[s];
                    if (m == null || string.IsNullOrEmpty(m.name)) continue;

                    bool matched = false;
                    for (int k = 0; k < materialKeywords.Length; k++)
                    {
                        if (m.name.IndexOf(materialKeywords[k], System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            matched = true;
                            break;
                        }
                    }
                    if (!matched) continue;

                    int[] tris;
                    try
                    {
                        tris = mesh.GetTriangles(s);
                    }
                    catch (System.Exception)
                    {
                        continue;
                    }
                    if (tris == null || tris.Length == 0) continue;

                    if (indices == null) indices = new HashSet<int>();
                    for (int ti = 0; ti < tris.Length; ti++)
                    {
                        indices.Add(tris[ti]);
                    }
                }

                if (indices != null)
                {
                    foreach (int idx in indices)
                    {
                        if (idx >= 0 && idx < verts.Length)
                        {
                            results.Add(root.InverseTransformPoint(mfTx.TransformPoint(verts[idx])));
                        }
                    }
                }
            }

            return results;
        }

        private static void BucketIntoThreeSorted(List<Vector3> pts, bool alongX, out List<Vector3>[] buckets)
        {
            buckets = new List<Vector3>[3] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            if (pts == null || pts.Count == 0) return;

            float minA = float.MaxValue;
            float maxA = float.MinValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float a = alongX ? pts[i].x : pts[i].z;
                if (a < minA) minA = a;
                if (a > maxA) maxA = a;
            }

            float span = maxA - minA;
            if (span <= 0.25f)
            {
                buckets[1].AddRange(pts);
                return;
            }

            float cut1 = minA + (span / 3f);
            float cut2 = minA + (span * 2f / 3f);
            for (int i = 0; i < pts.Count; i++)
            {
                float a = alongX ? pts[i].x : pts[i].z;
                if (a < cut1) buckets[0].Add(pts[i]);
                else if (a < cut2) buckets[1].Add(pts[i]);
                else buckets[2].Add(pts[i]);
            }
        }

        private static Vector3 SampleClosestPointOnCatenary(
            Vector3 start, Vector3 end, float sagMeters, Vector3 target, float tMin = 0.08f, float tMax = 0.92f)
        {
            const int coarseSteps = 48;
            float bestT = 0.5f;
            float bestDistSq = float.MaxValue;
            float coarseStep = (tMax - tMin) / coarseSteps;

            for (int i = 0; i <= coarseSteps; i++)
            {
                float t = tMin + (i * coarseStep);
                float dSq = (EvaluateCatenaryPoint(start, end, sagMeters, t) - target).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestT = t;
                }
            }

            float fineMin = Mathf.Max(tMin, bestT - coarseStep);
            float fineMax = Mathf.Min(tMax, bestT + coarseStep);
            const int fineSteps = 12;
            float fineStep = (fineMax - fineMin) / fineSteps;
            for (int i = 0; i <= fineSteps; i++)
            {
                float t = fineMin + (i * fineStep);
                float dSq = (EvaluateCatenaryPoint(start, end, sagMeters, t) - target).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestT = t;
                }
            }

            return EvaluateCatenaryPoint(start, end, sagMeters, bestT);
        }

        private static void AssignIncomingOutgoingRows(
            Vector3[] rowA, Vector3[] rowB, Vector3[] sourcePts, Vector3[] destPts,
            out Vector3[] inTips, out Vector3[] outTips)
        {
            float bestCost = float.MaxValue;
            bool bestFlip = false;
            bool bestRev = false;

            for (int flip = 0; flip < 2; flip++)
            {
                Vector3[] candIn = flip == 0 ? rowA : rowB;
                Vector3[] candOut = flip == 0 ? rowB : rowA;

                for (int rev = 0; rev < 2; rev++)
                {
                    float cost = 0f;
                    for (int p = 0; p < 3; p++)
                    {
                        int idx = rev == 0 ? p : (2 - p);
                        cost += (candIn[idx] - sourcePts[p]).sqrMagnitude;
                        cost += (candOut[idx] - destPts[p]).sqrMagnitude;
                    }

                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestFlip = flip == 1;
                        bestRev = rev == 1;
                    }
                }
            }

            Vector3[] chosenIn = bestFlip ? rowB : rowA;
            Vector3[] chosenOut = bestFlip ? rowA : rowB;
            inTips = new Vector3[3];
            outTips = new Vector3[3];
            for (int p = 0; p < 3; p++)
            {
                int idx = bestRev ? (2 - p) : p;
                inTips[p] = chosenIn[idx];
                outTips[p] = chosenOut[idx];
            }
        }

        private static Vector3 AverageCluster(List<Vector3> pts)
        {
            if (pts == null || pts.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < pts.Count; i++) sum += pts[i];
            return sum / pts.Count;
        }

        private static void GetDs69kVTerminals(
            GameObject dsInstance, Vector3 fallbackCenter, bool rotated90,
            out Vector3[] hingeSpades, out Vector3[] jawSpades)
        {
            const float spacing = 1.65f;
            const float localPadY = 2.84f;
            const float bladeHalfAxis = 0.90f;

            hingeSpades = new Vector3[3];
            jawSpades = new Vector3[3];

            if (dsInstance != null)
            {
                Transform root = dsInstance.transform;
                float hingeSign = 1f;
                Transform pivot = EquipmentPrefabRegistry.FindAnchorRecursive(root, "BladePivot_B")
                    ?? EquipmentPrefabRegistry.FindAnchorRecursive(root, "BladePivot_A");
                if (pivot != null)
                {
                    Vector3 lp = root.InverseTransformPoint(pivot.position);
                    if (Mathf.Abs(lp.z) > 0.05f) hingeSign = Mathf.Sign(lp.z);
                }

                List<Vector3> verts = CollectLocalVertices(root, new[] { "Conductor", "Copper" }, ignoreBlades: true);
                if (verts.Count < 18)
                {
                    verts = CollectLocalVertices(root, new[] { "Porcelain" }, ignoreBlades: true);
                }

                if (verts.Count >= 6)
                {
                    float maxY = float.MinValue;
                    for (int i = 0; i < verts.Count; i++)
                    {
                        if (verts[i].y > maxY) maxY = verts[i].y;
                    }

                    List<Vector3> upper = new List<Vector3>();
                    for (int i = 0; i < verts.Count; i++)
                    {
                        if (verts[i].y >= maxY - 0.28f) upper.Add(verts[i]);
                    }

                    BucketIntoThreeSorted(upper, alongX: true, out List<Vector3>[] cols);
                    for (int p = 0; p < 3; p++)
                    {
                        float fallbackX = (p - 1) * spacing;
                        Vector3 localHinge = FindExtremeZSpade(cols[p], hingeSign, new Vector3(fallbackX, localPadY, hingeSign * bladeHalfAxis));
                        Vector3 localJaw = FindExtremeZSpade(cols[p], -hingeSign, new Vector3(fallbackX, localPadY, -hingeSign * bladeHalfAxis));
                        hingeSpades[p] = root.TransformPoint(localHinge);
                        jawSpades[p] = root.TransformPoint(localJaw);
                    }
                    return;
                }

                for (int p = -1; p <= 1; p++)
                {
                    hingeSpades[p + 1] = root.TransformPoint(new Vector3(p * spacing, localPadY, hingeSign * bladeHalfAxis));
                    jawSpades[p + 1] = root.TransformPoint(new Vector3(p * spacing, localPadY, -hingeSign * bladeHalfAxis));
                }
                return;
            }

            float padY = fallbackCenter.y + localPadY;
            for (int p = -1; p <= 1; p++)
            {
                if (rotated90)
                {
                    hingeSpades[p + 1] = new Vector3(fallbackCenter.x - bladeHalfAxis, padY, fallbackCenter.z + (p * spacing));
                    jawSpades[p + 1] = new Vector3(fallbackCenter.x + bladeHalfAxis, padY, fallbackCenter.z + (p * spacing));
                }
                else
                {
                    hingeSpades[p + 1] = new Vector3(fallbackCenter.x + (p * spacing), padY, fallbackCenter.z + bladeHalfAxis);
                    jawSpades[p + 1] = new Vector3(fallbackCenter.x + (p * spacing), padY, fallbackCenter.z - bladeHalfAxis);
                }
            }
        }

        private static Vector3 FindExtremeZSpade(List<Vector3> colVerts, float dirSign, Vector3 fallback)
        {
            float maxExtent = float.MinValue;
            List<Vector3> half = new List<Vector3>();
            for (int i = 0; i < colVerts.Count; i++)
            {
                float d = colVerts[i].z * dirSign;
                if (d > 0.05f)
                {
                    half.Add(colVerts[i]);
                    if (d > maxExtent) maxExtent = d;
                }
            }
            if (half.Count == 0) return fallback;

            List<Vector3> tipCluster = new List<Vector3>();
            for (int i = 0; i < half.Count; i++)
            {
                if (half[i].z * dirSign >= maxExtent - 0.18f)
                {
                    tipCluster.Add(half[i]);
                }
            }
            return tipCluster.Count > 0 ? AverageCluster(tipCluster) : fallback;
        }

        private static void GetCb69kVTerminals(
            GameObject cbInstance, Vector3 fallbackCenter,
            out Vector3[] sideA, out Vector3[] sideB)
        {
            const float spacing = 1.65f;
            sideA = new Vector3[3];
            sideB = new Vector3[3];

            if (cbInstance != null)
            {
                Transform root = cbInstance.transform;
                List<Vector3> verts = CollectLocalVertices(root, new[] { "Conductor", "Copper" }, ignoreBlades: true);
                if (verts.Count < 18)
                {
                    verts = CollectLocalVertices(root, null, ignoreBlades: true);
                }

                if (verts.Count >= 6)
                {
                    BucketIntoThreeSorted(verts, alongX: true, out List<Vector3>[] cols);
                    for (int p = 0; p < 3; p++)
                    {
                        float fallbackX = (p - 1) * spacing;
                        List<Vector3> col = cols[p];
                        if (col.Count == 0)
                        {
                            sideA[p] = root.TransformPoint(new Vector3(fallbackX, 3.35f, 0.55f));
                            sideB[p] = root.TransformPoint(new Vector3(fallbackX, 3.35f, -0.55f));
                            continue;
                        }

                        float colMaxY = float.MinValue;
                        for (int i = 0; i < col.Count; i++)
                        {
                            if (col[i].y > colMaxY) colMaxY = col[i].y;
                        }

                        // Upper terminal cap/spade at very top of porcelain interrupter column
                        List<Vector3> topCluster = new List<Vector3>();
                        for (int i = 0; i < col.Count; i++)
                        {
                            if (col[i].y >= colMaxY - 0.14f) topCluster.Add(col[i]);
                        }
                        Vector3 localA = AverageCluster(topCluster);
                        localA.y = colMaxY - 0.02f;

                        // Lower/opposite mid-column aluminum spade protruding farthest along local Z
                        Vector3 localB;
                        List<Vector3> midBand = new List<Vector3>();
                        float minMidY = colMaxY * 0.40f;
                        float maxMidY = colMaxY - 0.30f;
                        for (int i = 0; i < col.Count; i++)
                        {
                            if (col[i].y >= minMidY && col[i].y <= maxMidY) midBand.Add(col[i]);
                        }

                        if (midBand.Count > 0)
                        {
                            float bestAbsDZ = -1f;
                            float extZ = 0f;
                            float extY = 0f;
                            for (int i = 0; i < midBand.Count; i++)
                            {
                                float dz = Mathf.Abs(midBand[i].z - localA.z);
                                if (dz > bestAbsDZ)
                                {
                                    bestAbsDZ = dz;
                                    extZ = midBand[i].z;
                                    extY = midBand[i].y;
                                }
                            }

                            List<Vector3> lowerCluster = new List<Vector3>();
                            for (int i = 0; i < midBand.Count; i++)
                            {
                                if (Mathf.Abs(midBand[i].z - extZ) <= 0.18f && Mathf.Abs(midBand[i].y - extY) <= 0.25f)
                                {
                                    lowerCluster.Add(midBand[i]);
                                }
                            }
                            localB = lowerCluster.Count > 0 ? AverageCluster(lowerCluster) : new Vector3(localA.x, extY, extZ);
                        }
                        else
                        {
                            // Fallback for symmetric dual-bushing greybox
                            List<Vector3> posZ = new List<Vector3>();
                            List<Vector3> negZ = new List<Vector3>();
                            for (int i = 0; i < col.Count; i++)
                            {
                                if (col[i].y < colMaxY - 0.25f) continue;
                                if (col[i].z >= 0f) posZ.Add(col[i]);
                                else negZ.Add(col[i]);
                            }
                            localA = posZ.Count > 0 ? AverageCluster(posZ) : new Vector3(fallbackX, colMaxY - 0.03f, 0.55f);
                            localB = negZ.Count > 0 ? AverageCluster(negZ) : new Vector3(fallbackX, colMaxY - 0.03f, -0.55f);
                        }

                        sideA[p] = root.TransformPoint(localA);
                        sideB[p] = root.TransformPoint(localB);
                    }
                    return;
                }
            }

            float topY = fallbackCenter.y + 3.35f;
            float halfZ = 0.55f;
            for (int p = -1; p <= 1; p++)
            {
                sideA[p + 1] = new Vector3(fallbackCenter.x + (p * spacing), topY, fallbackCenter.z + halfZ);
                sideB[p + 1] = new Vector3(fallbackCenter.x + (p * spacing), topY, fallbackCenter.z - halfZ);
            }
        }

        private static Vector3[] GetEs69kVLiveTerminals(GameObject esInstance, Vector3 fallbackCenter)
        {
            const float spacing = 1.65f;
            const float localPadY = 2.84f;
            const float liveOffset = 0.90f;

            if (esInstance != null)
            {
                Transform root = esInstance.transform;
                List<Vector3> porcVerts = CollectLocalVertices(root, new[] { "Porcelain" }, ignoreBlades: true);
                List<Vector3> earthVerts = CollectLocalVertices(root, new[] { "EarthGreen" }, ignoreBlades: true);

                float liveSign = 1f;
                bool determinedSign = false;
                if (porcVerts.Count > 0 && earthVerts.Count > 0)
                {
                    float porcAvgZ = AverageCluster(porcVerts).z;
                    float earthAvgZ = AverageCluster(earthVerts).z;
                    if (Mathf.Abs(porcAvgZ - earthAvgZ) > 0.05f)
                    {
                        liveSign = porcAvgZ >= earthAvgZ ? 1f : -1f;
                        determinedSign = true;
                    }
                }
                if (!determinedSign && porcVerts.Count > 0)
                {
                    float porcAvgZ = AverageCluster(porcVerts).z;
                    if (Mathf.Abs(porcAvgZ) > 0.05f)
                    {
                        liveSign = Mathf.Sign(porcAvgZ);
                        determinedSign = true;
                    }
                }
                if (!determinedSign)
                {
                    Transform pivotB = EquipmentPrefabRegistry.FindAnchorRecursive(root, "BladePivot_B");
                    if (pivotB != null)
                    {
                        Vector3 lp = root.InverseTransformPoint(pivotB.position);
                        if (Mathf.Abs(lp.z) > 0.05f) liveSign = -Mathf.Sign(lp.z);
                    }
                }

                List<Vector3> condVerts = CollectLocalVertices(root, new[] { "Conductor", "Copper" }, ignoreBlades: true);
                List<Vector3> liveVerts = new List<Vector3>();
                for (int i = 0; i < condVerts.Count; i++)
                {
                    if (condVerts[i].z * liveSign > 0.05f) liveVerts.Add(condVerts[i]);
                }
                if (liveVerts.Count < 9)
                {
                    liveVerts.Clear();
                    for (int i = 0; i < porcVerts.Count; i++)
                    {
                        if (porcVerts[i].z * liveSign > 0.05f) liveVerts.Add(porcVerts[i]);
                    }
                }

                Vector3[] pads = new Vector3[3];
                if (liveVerts.Count >= 6)
                {
                    float liveMaxY = float.MinValue;
                    for (int i = 0; i < liveVerts.Count; i++)
                    {
                        if (liveVerts[i].y > liveMaxY) liveMaxY = liveVerts[i].y;
                    }

                    List<Vector3> upperLive = new List<Vector3>();
                    for (int i = 0; i < liveVerts.Count; i++)
                    {
                        if (liveVerts[i].y >= liveMaxY - 0.24f) upperLive.Add(liveVerts[i]);
                    }

                    BucketIntoThreeSorted(upperLive, alongX: true, out List<Vector3>[] cols);
                    for (int p = 0; p < 3; p++)
                    {
                        Vector3 fb = new Vector3((p - 1) * spacing, localPadY, liveSign * liveOffset);
                        Vector3 localTip = FindExtremeZSpade(cols[p], liveSign, fb);
                        pads[p] = root.TransformPoint(localTip);
                    }
                }
                else
                {
                    for (int p = -1; p <= 1; p++)
                    {
                        pads[p + 1] = root.TransformPoint(new Vector3(p * spacing, localPadY, liveSign * liveOffset));
                    }
                }

                System.Array.Sort(pads, (a, b) => a.x.CompareTo(b.x));
                return pads;
            }

            float padY = fallbackCenter.y + localPadY;
            return new[]
            {
                new Vector3(fallbackCenter.x - spacing, padY, fallbackCenter.z + liveOffset),
                new Vector3(fallbackCenter.x, padY, fallbackCenter.z + liveOffset),
                new Vector3(fallbackCenter.x + spacing, padY, fallbackCenter.z + liveOffset)
            };
        }

        private static void GetCb13kVRoofBushingTips(
            GameObject cbInstance, Vector3 fallbackCenter,
            out Vector3[] rowA, out Vector3[] rowB)
        {
            const float phaseSpan = 0.72f;
            rowA = new Vector3[3];
            rowB = new Vector3[3];

            if (cbInstance != null)
            {
                Transform root = cbInstance.transform;
                List<Vector3> verts = CollectLocalVertices(root, null, ignoreBlades: true);
                if (verts.Count >= 18)
                {
                    float minX = float.MaxValue, maxX = float.MinValue;
                    float minY = float.MaxValue, maxY = float.MinValue;
                    float minZ = float.MaxValue, maxZ = float.MinValue;
                    for (int i = 0; i < verts.Count; i++)
                    {
                        Vector3 v = verts[i];
                        if (v.x < minX) minX = v.x;
                        if (v.x > maxX) maxX = v.x;
                        if (v.y < minY) minY = v.y;
                        if (v.y > maxY) maxY = v.y;
                        if (v.z < minZ) minZ = v.z;
                        if (v.z > maxZ) maxZ = v.z;
                    }

                    float totalH = maxY - minY;
                    float fullW = maxX - minX;
                    float fullD = maxZ - minZ;

                    // Scan down from roof top to detect the broad cabinet roof plateau
                    float cabinetRoofY = minY + (totalH * 0.72f);
                    for (float y = maxY; y >= minY + (totalH * 0.45f); y -= 0.04f)
                    {
                        float sMinX = float.MaxValue, sMaxX = float.MinValue;
                        float sMinZ = float.MaxValue, sMaxZ = float.MinValue;
                        int count = 0;
                        for (int i = 0; i < verts.Count; i++)
                        {
                            if (Mathf.Abs(verts[i].y - y) <= 0.03f)
                            {
                                count++;
                                if (verts[i].x < sMinX) sMinX = verts[i].x;
                                if (verts[i].x > sMaxX) sMaxX = verts[i].x;
                                if (verts[i].z < sMinZ) sMinZ = verts[i].z;
                                if (verts[i].z > sMaxZ) sMaxZ = verts[i].z;
                            }
                        }

                        if (count > 0 && (sMaxX - sMinX) >= fullW * 0.85f && (sMaxZ - sMinZ) >= fullD * 0.78f)
                        {
                            cabinetRoofY = y;
                            break;
                        }
                    }
                    cabinetRoofY = Mathf.Clamp(cabinetRoofY, minY + (totalH * 0.50f), maxY - 0.18f);

                    List<Vector3> bushingVerts = new List<Vector3>();
                    float bMinX = float.MaxValue, bMaxX = float.MinValue;
                    float bMinZ = float.MaxValue, bMaxZ = float.MinValue;
                    for (int i = 0; i < verts.Count; i++)
                    {
                        Vector3 v = verts[i];
                        if (v.y > cabinetRoofY + 0.04f)
                        {
                            bushingVerts.Add(v);
                            if (v.x < bMinX) bMinX = v.x;
                            if (v.x > bMaxX) bMaxX = v.x;
                            if (v.z < bMinZ) bMinZ = v.z;
                            if (v.z > bMaxZ) bMaxZ = v.z;
                        }
                    }

                    if (bushingVerts.Count >= 6)
                    {
                        bool phasesAlongX = (bMaxX - bMinX) >= (bMaxZ - bMinZ);
                        float midRow = phasesAlongX ? ((bMinZ + bMaxZ) * 0.5f) : ((bMinX + bMaxX) * 0.5f);

                        List<Vector3> rA = new List<Vector3>();
                        List<Vector3> rB = new List<Vector3>();
                        for (int i = 0; i < bushingVerts.Count; i++)
                        {
                            float rowCoord = phasesAlongX ? bushingVerts[i].z : bushingVerts[i].x;
                            if (rowCoord >= midRow) rA.Add(bushingVerts[i]);
                            else rB.Add(bushingVerts[i]);
                        }

                        if (rA.Count < 3) rA = new List<Vector3>(rB);
                        if (rB.Count < 3) rB = new List<Vector3>(rA);

                        rowA = ComputeThreeBushingTipsWorld(root, rA, phasesAlongX, maxY);
                        rowB = ComputeThreeBushingTipsWorld(root, rB, phasesAlongX, maxY);
                        return;
                    }
                }
            }

            float topY = fallbackCenter.y + 2.74f;
            float halfZ = 0.38f;
            for (int p = -1; p <= 1; p++)
            {
                rowA[p + 1] = new Vector3(fallbackCenter.x + (p * phaseSpan), topY, fallbackCenter.z + halfZ);
                rowB[p + 1] = new Vector3(fallbackCenter.x + (p * phaseSpan), topY, fallbackCenter.z - halfZ);
            }
        }

        private static Vector3[] ComputeThreeBushingTipsWorld(
            Transform root, List<Vector3> rowVerts, bool phasesAlongX, float fallbackMaxY)
        {
            BucketIntoThreeSorted(rowVerts, phasesAlongX, out List<Vector3>[] cols);
            Vector3[] tips = new Vector3[3];
            for (int p = 0; p < 3; p++)
            {
                List<Vector3> col = cols[p];
                if (col.Count == 0)
                {
                    Vector3 avg = AverageCluster(rowVerts);
                    tips[p] = root.TransformPoint(new Vector3(avg.x, fallbackMaxY - 0.02f, avg.z));
                    continue;
                }

                float tipMaxY = float.MinValue;
                for (int i = 0; i < col.Count; i++)
                {
                    if (col[i].y > tipMaxY) tipMaxY = col[i].y;
                }

                List<Vector3> topPts = new List<Vector3>();
                for (int i = 0; i < col.Count; i++)
                {
                    if (col[i].y >= tipMaxY - 0.10f) topPts.Add(col[i]);
                }

                Vector3 tipLocal = AverageCluster(topPts);
                tipLocal.y = tipMaxY - 0.015f;
                tips[p] = root.TransformPoint(tipLocal);
            }
            return tips;
        }

        private static Vector3[] ResolveCapBankIncomingSpades(Transform yardRoot, Vector3 fallbackCenter)
        {
            Transform cap = yardRoot.Find("CapBank_NODE_F3_CAP");
            if (cap != null)
            {
                Transform busRoot = EquipmentPrefabRegistry.FindAnchorRecursive(cap, "CapBus_Root") ?? cap;
                List<Vector3> localVerts = CollectLocalVertices(busRoot, new[] { "Conductor", "Copper" }, ignoreBlades: true);
                if (localVerts.Count < 6)
                {
                    localVerts = CollectLocalVertices(busRoot, null, ignoreBlades: true);
                }

                if (localVerts.Count >= 6)
                {
                    List<Vector3> worldVerts = new List<Vector3>(localVerts.Count);
                    float minX = float.MaxValue;
                    for (int i = 0; i < localVerts.Count; i++)
                    {
                        Vector3 w = busRoot.TransformPoint(localVerts[i]);
                        worldVerts.Add(w);
                        if (w.x < minX) minX = w.x;
                    }

                    List<Vector3> westEdge = new List<Vector3>();
                    for (int i = 0; i < worldVerts.Count; i++)
                    {
                        if (worldVerts[i].x <= minX + 0.35f) westEdge.Add(worldVerts[i]);
                    }

                    BucketIntoThreeSorted(westEdge, alongX: false, out List<Vector3>[] cols);
                    Vector3[] spades = new Vector3[3];
                    bool allFound = true;
                    for (int p = 0; p < 3; p++)
                    {
                        if (cols[p].Count == 0)
                        {
                            allFound = false;
                            break;
                        }

                        float bMinX = float.MaxValue;
                        for (int i = 0; i < cols[p].Count; i++)
                        {
                            if (cols[p][i].x < bMinX) bMinX = cols[p][i].x;
                        }

                        Vector3 avg = AverageCluster(cols[p]);
                        spades[p] = new Vector3(bMinX + 0.04f, avg.y, avg.z);
                    }

                    if (allFound)
                    {
                        System.Array.Sort(spades, (a, b) => a.z.CompareTo(b.z));
                        return spades;
                    }
                }

                if (TryGetCombinedBounds(busRoot, out Bounds b))
                {
                    float bx = b.min.x + 0.06f;
                    float by = fallbackCenter.y + 2.52f;
                    return new[]
                    {
                        new Vector3(bx, by, b.center.z - 0.75f),
                        new Vector3(bx, by, b.center.z),
                        new Vector3(bx, by, b.center.z + 0.75f)
                    };
                }
            }

            float spadeY = fallbackCenter.y + 2.52f;
            float spadeX = fallbackCenter.x - 1.25f;
            return new[]
            {
                new Vector3(spadeX, spadeY, fallbackCenter.z - 0.75f),
                new Vector3(spadeX, spadeY, fallbackCenter.z),
                new Vector3(spadeX, spadeY, fallbackCenter.z + 0.75f)
            };
        }

        private static bool TryGetCombinedBounds(Transform root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return true;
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

            // Roof parapet walls & dark metal coping trim
            CreateBox("Parapet_N", house.transform, new Vector3(0f, 4.08f, -11.35f), new Vector3(17.6f, 0.26f, 0.22f), mats.ControlHouseWall);
            CreateBox("Parapet_S", house.transform, new Vector3(0f, 4.08f, -18.65f), new Vector3(17.6f, 0.26f, 0.22f), mats.ControlHouseWall);
            CreateBox("Parapet_W", house.transform, new Vector3(-8.69f, 4.08f, -15.0f), new Vector3(0.22f, 0.26f, 7.52f), mats.ControlHouseWall);
            CreateBox("Parapet_E", house.transform, new Vector3(8.69f, 4.08f, -15.0f), new Vector3(0.22f, 0.26f, 7.52f), mats.ControlHouseWall);
            CreateBox("Coping_N", house.transform, new Vector3(0f, 4.24f, -11.35f), new Vector3(17.82f, 0.08f, 0.34f), mats.CabinetDark);
            CreateBox("Coping_S", house.transform, new Vector3(0f, 4.24f, -18.65f), new Vector3(17.82f, 0.08f, 0.34f), mats.CabinetDark);
            CreateBox("Coping_W", house.transform, new Vector3(-8.69f, 4.24f, -15.0f), new Vector3(0.34f, 0.08f, 7.72f), mats.CabinetDark);
            CreateBox("Coping_E", house.transform, new Vector3(8.69f, 4.24f, -15.0f), new Vector3(0.34f, 0.08f, 7.72f), mats.CabinetDark);

            CreateBox("Wall_South", house.transform, new Vector3(0f, 1.95f, -18.5f), new Vector3(17.2f, 3.7f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_West", house.transform, new Vector3(-8.6f, 1.95f, -15.0f), new Vector3(0.2f, 3.7f, 7.0f), mats.ControlHouseWall);
            CreateBox("Wall_East", house.transform, new Vector3(8.6f, 1.95f, -15.0f), new Vector3(0.2f, 3.7f, 7.0f), mats.ControlHouseWall);

            // North wall (Z = -11.5): open doorway at X = [-8.2, -6.2], wide observation window X = [-5.6, +7.8]
            CreateBox("Wall_North_DoorLintel", house.transform, new Vector3(-7.2f, 3.20f, -11.5f), new Vector3(2.8f, 1.2f, 0.2f), mats.ControlHouseWall);
            CreateBox("DoorFrame_W", house.transform, new Vector3(-8.45f, 1.32f, -11.5f), new Vector3(0.14f, 2.64f, 0.30f), mats.CabinetDark);
            CreateBox("DoorFrame_E", house.transform, new Vector3(-6.22f, 1.32f, -11.5f), new Vector3(0.14f, 2.64f, 0.30f), mats.CabinetDark);
            CreateBox("DoorFrame_Top", house.transform, new Vector3(-7.33f, 2.60f, -11.5f), new Vector3(2.38f, 0.14f, 0.30f), mats.CabinetDark);

            // Propped-open recessed steel door leaf with panic push-bar (swung inward against West wall so entry is clear)
            GameObject doorLeaf = CreateBox("EntryDoorLeaf_Open", house.transform, new Vector3(-8.32f, 1.28f, -12.35f),
                new Vector3(0.08f, 2.45f, 1.50f), mats.Steel);
            StripCollider(doorLeaf);
            GameObject pushBar = CreateBox("EntryDoor_PushBar", doorLeaf.transform, new Vector3(0.85f, -0.06f, 0.10f),
                new Vector3(0.45f, 0.04f, 0.62f), mats.Aluminum);
            StripCollider(pushBar);

            // Concrete entry step
            CreateBox("EntryStep_Concrete", house.transform, new Vector3(-7.33f, 0.05f, -10.85f), new Vector3(2.45f, 0.10f, 1.15f), mats.Concrete);

            // Cantilevered steel rain awning above door with tie-rods
            GameObject awning = CreateBox("DoorRainAwning", house.transform, new Vector3(-7.33f, 2.78f, -10.85f),
                new Vector3(2.70f, 0.08f, 1.25f), mats.CabinetDark);
            awning.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            StripCollider(awning);
            CreateStrutNoCollider("AwningRod_W", house.transform, new Vector3(-8.45f, 3.30f, -11.42f), new Vector3(-8.45f, 2.74f, -10.35f), 0.04f, mats.Steel);
            CreateStrutNoCollider("AwningRod_E", house.transform, new Vector3(-6.22f, 3.30f, -11.42f), new Vector3(-6.22f, 2.74f, -10.35f), 0.04f, mats.Steel);

            // Exterior wall bulkhead light beside doorway
            GameObject bulkhead = CreateBox("ExteriorBulkhead_Body", house.transform, new Vector3(-5.90f, 2.45f, -11.36f),
                new Vector3(0.28f, 0.36f, 0.14f), mats.CabinetDark);
            StripCollider(bulkhead);
            GameObject lens = CreateBox("ExteriorBulkhead_Lens", house.transform, new Vector3(-5.90f, 2.45f, -11.27f),
                new Vector3(0.20f, 0.26f, 0.05f), mats.WarmBulkheadLight);
            StripCollider(lens);
            GameObject bhLightGo = new GameObject("ExteriorBulkhead_Light");
            bhLightGo.transform.SetParent(house.transform, false);
            bhLightGo.transform.localPosition = new Vector3(-5.90f, 2.42f, -11.10f);
            Light bhLight = bhLightGo.AddComponent<Light>();
            bhLight.type = LightType.Point;
            bhLight.intensity = 1.6f;
            bhLight.range = 5.5f;
            bhLight.color = new Color(1.0f, 0.88f, 0.66f, 1f);

            // Exterior West-wall HVAC condenser unit with slatted grille & conduit
            GameObject hvac = new GameObject("Exterior_HVAC_Condenser");
            hvac.transform.SetParent(house.transform, false);
            hvac.transform.localPosition = new Vector3(-9.02f, 1.35f, -14.8f);
            CreateBox("MountBracket_N", hvac.transform, new Vector3(0.10f, -0.48f, 0.42f), new Vector3(0.68f, 0.08f, 0.08f), mats.CabinetDark);
            CreateBox("MountBracket_S", hvac.transform, new Vector3(0.10f, -0.48f, -0.42f), new Vector3(0.68f, 0.08f, 0.08f), mats.CabinetDark);
            CreateBox("CondenserBody", hvac.transform, Vector3.zero, new Vector3(0.62f, 0.85f, 1.15f), mats.Steel);
            GameObject intake = CreateBox("GrilleRecess", hvac.transform, new Vector3(-0.30f, 0f, 0f), new Vector3(0.04f, 0.65f, 0.90f), mats.CabinetDark);
            StripCollider(intake);
            for (int slat = 0; slat < 6; slat++)
            {
                float sy = -0.25f + (slat * 0.10f);
                GameObject s = CreateBox($"Louver_{slat}", hvac.transform, new Vector3(-0.32f, sy, 0f), new Vector3(0.04f, 0.03f, 0.88f), mats.Steel);
                s.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
                StripCollider(s);
            }
            GameObject conduit = CreateCylinder("RefrigerantConduit", hvac.transform, new Vector3(0.28f, -0.10f, 0.64f),
                new Vector3(0.08f, 0.22f, 0.08f), mats.CabinetDark, Quaternion.Euler(0f, 0f, 90f));
            StripCollider(conduit);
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

            // Exterior fascia sign mounted on the North outer face above the door awning (facing +Z into yard)
            CreateExteriorWallSign(house.transform, "ExteriorSign_ControlHouse", "CONTROL HOUSE (DUAL BAY)",
                new Vector3(-7.33f, 3.35f, -11.37f), Quaternion.Euler(0f, 180f, 0f), mats, font);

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

            // 125 V DC Battery Rack & physical DC-MAIN switch cabinet + Battery Charger on East wall
            BuildDcBatteryRackAndSwitch(house.transform, controller, mats, font);

            // West wall: 4 modular 19-inch Relay Racks with live status LEDs
            BuildControlHouseRelayRacks(house.transform, controller, mats, font);

            // Overhead galvanized ladder cable trays connecting West racks, North consoles, and East DC gear
            BuildOverheadCableTrays(house.transform, mats);

            // South-floor SCADA Operator Desk, safety corner, cove baseboards, and raised-floor grid
            BuildControlHouseInteriorProps(house.transform, mats, font);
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
            AttachLoc(header, "panel.3.title");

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
            AttachLoc(resetBtn.GetComponentInChildren<Text>(), "panel.btn.reset_station");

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
            AttachLoc(header, "panel.4.title");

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
            AttachLoc(ackBtn.GetComponentInChildren<Text>(), "panel.btn.ack");
            Button resetTargetsBtn = CreateUiButton("BtnResetTargets", canvas.transform, font, "RESET TARGETS",
                new Color(0.20f, 0.36f, 0.52f, 1f), new Vector2(0.51f, 0.23f), new Vector2(0.97f, 0.36f));
            AttachLoc(resetTargetsBtn.GetComponentInChildren<Text>(), "panel.btn.reset_targets");

            Button inj50Btn = CreateUiButton("BtnTest50F2", canvas.transform, font, "TEST 50/51 (52-F2)",
                new Color(0.58f, 0.18f, 0.16f, 1f), new Vector2(0.03f, 0.08f), new Vector2(0.34f, 0.20f));
            Button inj87Btn = CreateUiButton("BtnTest87TR1", canvas.transform, font, "TEST 87T (TR-1)",
                new Color(0.58f, 0.18f, 0.16f, 1f), new Vector2(0.36f, 0.08f), new Vector2(0.67f, 0.20f));
            Button clearBtn = CreateUiButton("BtnClearFaults", canvas.transform, font, "CLEAR FAULTS",
                new Color(0.16f, 0.50f, 0.28f, 1f), new Vector2(0.69f, 0.08f), new Vector2(0.97f, 0.20f));
            AttachLoc(clearBtn.GetComponentInChildren<Text>(), "panel.btn.clear_faults");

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

            // Architectural cabinet trim details (collider-stripped so Focus Mode & raycasts stay unchanged)
            StripCollider(CreateBox("ToeKickPlinth", panelGo.transform, new Vector3(0f, 0.14f, 0f), new Vector3(2.78f, 0.08f, 0.78f), mats.CabinetDark));
            StripCollider(CreateBox("SideCheekTrim_W", panelGo.transform, new Vector3(-1.38f, 1.50f, -0.04f), new Vector3(0.09f, 1.12f, 0.22f), mats.CabinetDark));
            StripCollider(CreateBox("SideCheekTrim_E", panelGo.transform, new Vector3(1.38f, 1.50f, -0.04f), new Vector3(0.09f, 1.12f, 0.22f), mats.CabinetDark));
            StripCollider(CreateBox("ConsoleTopCap", panelGo.transform, new Vector3(0f, 2.06f, -0.04f), new Vector3(2.86f, 0.07f, 0.24f), mats.CabinetDark));
            GameObject deskLip = CreateBox("DeskWritingLip", panelGo.transform, new Vector3(0f, 0.96f, -0.44f), new Vector3(2.86f, 0.05f, 0.14f), mats.Steel);
            deskLip.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            StripCollider(deskLip);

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

            // Open 2-tier galvanized steel battery rack facing -X into the room (Guide Drone waypoint stays at 7.7, 0, -15.8)
            BoxCollider rackCol = rackGo.AddComponent<BoxCollider>();
            rackCol.center = new Vector3(0f, 1.01f, 0f);
            rackCol.size = new Vector3(0.80f, 1.82f, 2.72f);

            float[] postXs = { -0.36f, 0.36f };
            float[] postZs = { -1.32f, 1.32f };
            for (int px = 0; px < postXs.Length; px++)
            {
                for (int pz = 0; pz < postZs.Length; pz++)
                {
                    StripCollider(CreateBox($"RackPost_{px}_{pz}", rackGo.transform,
                        new Vector3(postXs[px], ControlHouseFloorTopY + 0.91f, postZs[pz]),
                        new Vector3(0.07f, 1.82f, 0.07f), mats.Steel));
                }
            }
            StripCollider(CreateBox("RackPost_RearMid_S", rackGo.transform, new Vector3(0.36f, ControlHouseFloorTopY + 0.91f, -0.44f), new Vector3(0.06f, 1.82f, 0.06f), mats.Steel));
            StripCollider(CreateBox("RackPost_RearMid_N", rackGo.transform, new Vector3(0.36f, ControlHouseFloorTopY + 0.91f, 0.44f), new Vector3(0.06f, 1.82f, 0.06f), mats.Steel));

            // Two steel shelves + top perimeter tie-bars
            StripCollider(CreateBox("Shelf_Tier0", rackGo.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.78f, 0.05f, 2.72f), mats.Steel));
            StripCollider(CreateBox("Shelf_Tier1", rackGo.transform, new Vector3(0f, 1.10f, 0f), new Vector3(0.78f, 0.05f, 2.72f), mats.Steel));
            StripCollider(CreateBox("TopTie_Front", rackGo.transform, new Vector3(-0.36f, 1.92f, 0f), new Vector3(0.05f, 0.05f, 2.72f), mats.Steel));
            StripCollider(CreateBox("TopTie_Rear", rackGo.transform, new Vector3(0.36f, 1.92f, 0f), new Vector3(0.05f, 0.05f, 2.72f), mats.Steel));
            StripCollider(CreateBox("TopTie_S", rackGo.transform, new Vector3(0f, 1.92f, -1.32f), new Vector3(0.76f, 0.05f, 0.05f), mats.Steel));
            StripCollider(CreateBox("TopTie_N", rackGo.transform, new Vector3(0f, 1.92f, 1.32f), new Vector3(0.76f, 0.05f, 0.05f), mats.Steel));

            // Low seismic restraint rails on the open -X front
            StripCollider(CreateBox("RestraintRail_Tier0", rackGo.transform, new Vector3(-0.36f, 0.50f, 0f), new Vector3(0.03f, 0.04f, 2.68f), mats.CabinetDark));
            StripCollider(CreateBox("RestraintRail_Tier1", rackGo.transform, new Vector3(-0.36f, 1.26f, 0f), new Vector3(0.03f, 0.04f, 2.68f), mats.CabinetDark));

            for (int tier = 0; tier < 2; tier++)
            {
                float y = tier == 0 ? 0.60f : 1.36f;
                for (int c = 0; c < 6; c++)
                {
                    float z = -1.05f + (c * 0.42f);
                    StripCollider(CreateBox($"BatteryCell_{tier}_{c}", rackGo.transform, new Vector3(0f, y, z), new Vector3(0.50f, 0.46f, 0.32f), mats.BatteryCell));
                    StripCollider(CreateBox($"BatteryLid_{tier}_{c}", rackGo.transform, new Vector3(0f, y + 0.24f, z), new Vector3(0.51f, 0.05f, 0.33f), mats.CabinetDark));
                    StripCollider(CreateCylinder($"BatteryTermPos_{tier}_{c}", rackGo.transform, new Vector3(-0.14f, y + 0.275f, z), new Vector3(0.04f, 0.03f, 0.04f), mats.Copper));
                    StripCollider(CreateCylinder($"BatteryTermNeg_{tier}_{c}", rackGo.transform, new Vector3(0.14f, y + 0.275f, z), new Vector3(0.04f, 0.03f, 0.04f), mats.Copper));
                }
                // Copper inter-cell busbar strips along each tier
                StripCollider(CreateBox($"InterCellBusPos_{tier}", rackGo.transform, new Vector3(-0.14f, y + 0.295f, 0f), new Vector3(0.04f, 0.02f, 2.25f), mats.Copper));
                StripCollider(CreateBox($"InterCellBusNeg_{tier}", rackGo.transform, new Vector3(0.14f, y + 0.295f, 0f), new Vector3(0.04f, 0.02f, 2.25f), mats.Copper));
            }
            CreateWorldLabel(rackGo.transform, "125 V DC STATION BATTERY", new Vector3(-0.6f, 2.3f, 0f), font, locKey: "world.battery_rack");

            // Physical DC-MAIN Switch Cabinet
            GameObject dcSwGo = new GameObject("Switch_DC-MAIN");
            dcSwGo.transform.SetParent(parent, false);
            dcSwGo.transform.localPosition = new Vector3(7.8f, 0f, -13.5f);

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Cabinet", dcSwGo.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.55f, 1.9f, 0.9f), mats.CabinetDark).GetComponent<Renderer>());

            // Clean dark trim bezel on -X front face of DC-MAIN cabinet
            StripCollider(CreateBox("BezelTop", dcSwGo.transform, new Vector3(-0.29f, 2.02f, 0f), new Vector3(0.04f, 0.06f, 0.86f), mats.Steel));
            StripCollider(CreateBox("BezelBottom", dcSwGo.transform, new Vector3(-0.29f, 0.28f, 0f), new Vector3(0.04f, 0.06f, 0.86f), mats.Steel));
            StripCollider(CreateBox("BezelSide_N", dcSwGo.transform, new Vector3(-0.29f, 1.15f, 0.40f), new Vector3(0.04f, 1.80f, 0.06f), mats.Steel));
            StripCollider(CreateBox("BezelSide_S", dcSwGo.transform, new Vector3(-0.29f, 1.15f, -0.40f), new Vector3(0.04f, 1.80f, 0.06f), mats.Steel));

            Renderer lamp = CreateSphere("StatusLamp", dcSwGo.transform, new Vector3(-0.32f, 1.85f, 0f), 0.14f, mats.LampInitial).GetComponent<Renderer>();
            GameObject padlock = CreateLotoPadlock(dcSwGo.transform, new Vector3(-0.35f, 1.1f, 0.22f), mats);
            Transform handle = CreateBox("BreakerHandle", dcSwGo.transform, new Vector3(-0.34f, 1.25f, 0f), new Vector3(0.12f, 0.25f, 0.10f), mats.Copper).transform;

            SwitchEquipment3D sw = dcSwGo.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "DC-MAIN", "BUS_DC_125V", new Transform[0],
                Vector3.zero, Vector3.zero,
                handle, new Vector3(-0.34f, 1.38f, 0f), new Vector3(-0.34f, 1.05f, 0f),
                lamp, highlights.ToArray(), padlock);

            CreateWorldLabel(dcSwGo.transform, "DC-MAIN\n125 V DC BREAKER", new Vector3(-0.4f, 2.45f, 0f), font, locKey: "world.dc_main");

            // 125 V DC Battery Charger Cabinet beside BatteryRack_125VDC (facing -X into the room)
            Vector3 chargerPos = new Vector3(7.75f, ControlHouseFloorTopY, -17.75f);
            GameObject chargerGo = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                EquipmentPrefabRegistry.BatteryCharger125VPrefab,
                parent,
                chargerPos,
                Quaternion.Euler(0f, 90f, 0f),
                alignBottomToGround: true);

            if (chargerGo != null)
            {
                chargerGo.name = "BatteryCharger_125V";
                Transform floatTx = EquipmentPrefabRegistry.FindAnchorRecursive(chargerGo.transform, "ChargerLed_Float");
                Transform alarmTx = EquipmentPrefabRegistry.FindAnchorRecursive(chargerGo.transform, "ChargerLed_Alarm");
                Renderer floatLed = floatTx != null ? floatTx.GetComponentInChildren<Renderer>(true) : null;
                Renderer alarmLed = alarmTx != null ? alarmTx.GetComponentInChildren<Renderer>(true) : null;

                ControlHouseLiveIndicators chgInd = chargerGo.AddComponent<ControlHouseLiveIndicators>();
                chgInd.ConfigureBatteryCharger(controller, floatLed, alarmLed);

                if (floatTx != null)
                {
                    Debug.Log($"[SE-Lab] BatteryCharger_125V facing check: ChargerLed_Float dX = {(floatTx.position.x - chargerGo.transform.position.x):F3}m (expected < 0 for -X room facing)");
                }
            }
            else
            {
                chargerGo = new GameObject("BatteryCharger_125V");
                chargerGo.transform.SetParent(parent, false);
                chargerGo.transform.localPosition = chargerPos;
                CreateBox("Cabinet", chargerGo.transform, new Vector3(0f, 0.945f, 0f), new Vector3(0.72f, 1.89f, 0.88f), mats.Steel);
                Renderer fbFloat = CreateSphere("ChargerLed_Float", chargerGo.transform, new Vector3(-0.37f, 1.35f, 0.14f), 0.04f, mats.LampInitial).GetComponent<Renderer>();
                Renderer fbAlarm = CreateSphere("ChargerLed_Alarm", chargerGo.transform, new Vector3(-0.37f, 1.35f, -0.14f), 0.04f, mats.LampInitial).GetComponent<Renderer>();
                ControlHouseLiveIndicators chgInd = chargerGo.AddComponent<ControlHouseLiveIndicators>();
                chgInd.ConfigureBatteryCharger(controller, fbFloat, fbAlarm);
            }

            // Shift sign forward (-X) and North (+Z) away from rear drop chute (X=8.08) and South wall (Z=-18.40)
            CreateWorldLabel(parent, "125 V DC\nBATTERY CHARGER", new Vector3(7.32f, 2.26f, -17.55f), font, 185f, "world.battery_charger");
        }

        private static void BuildControlHouseRelayRacks(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject racksRoot = new GameObject("RelayRacks_WestWall");
            racksRoot.transform.SetParent(parent, false);

            float[] rackZs = { -13.60f, -14.48f, -15.36f, -16.24f };
            string[] names = { "RelayRack_Bay1", "RelayRack_Bay2", "RelayRack_Bay3", "RelayRack_Bay4" };
            string[] headers =
            {
                "BAY 1 — 69kV L1 / TR-1",
                "BAY 2 — 69kV L2 / TR-2",
                "BAY 3 — 13.8kV BUS / TIE",
                "BAY 4 — FEEDERS / RTU"
            };
            string[][] alarmGroups =
            {
                new[] { "ALM_87T_TR1", "ALM_63_TR1", "ALM_OVLD" },
                new[] { "ALM_87T_TR2", "ALM_63_TR2", "ALM_OVLD" },
                new[] { "ALM_27_UV", "ALM_59_OV", "ALM_25_SYNC" },
                new[] { "ALM_50_51", "ALM_DC_FAIL" }
            };
            string[][] breakerGroups =
            {
                new[] { "52-L1", "52-T1" },
                new[] { "52-L2", "52-T2" },
                new[] { "52-T" },
                new[] { "52-F1", "52-F2", "52-F3", "52-F4" }
            };

            for (int i = 0; i < 4; i++)
            {
                Vector3 rackPos = new Vector3(-7.95f, ControlHouseFloorTopY, rackZs[i]);
                GameObject rackGo = EquipmentPrefabRegistry.TryInstantiateEquipmentPrefab(
                    EquipmentPrefabRegistry.RelayRack19inPrefab,
                    racksRoot.transform,
                    rackPos,
                    Quaternion.Euler(0f, -90f, 0f),
                    alignBottomToGround: true);

                if (rackGo != null)
                {
                    rackGo.name = names[i];
                    Transform normTx = EquipmentPrefabRegistry.FindAnchorRecursive(rackGo.transform, "RelayLed_Norm");
                    Transform tripTx = EquipmentPrefabRegistry.FindAnchorRecursive(rackGo.transform, "RelayLed_Trip");
                    Renderer normLed = normTx != null ? normTx.GetComponentInChildren<Renderer>(true) : null;
                    Renderer tripLed = tripTx != null ? tripTx.GetComponentInChildren<Renderer>(true) : null;

                    ControlHouseLiveIndicators ind = rackGo.AddComponent<ControlHouseLiveIndicators>();
                    ind.ConfigureRelayRack(controller, normLed, tripLed, alarmGroups[i], breakerGroups[i]);

                    if (i == 0 && normTx != null)
                    {
                        Debug.Log($"[SE-Lab] RelayRack_19in facing check: RelayLed_Norm dX = {(normTx.position.x - rackGo.transform.position.x):F3}m (expected > 0 for +X room facing)");
                    }
                }
                else
                {
                    rackGo = new GameObject(names[i]);
                    rackGo.transform.SetParent(racksRoot.transform, false);
                    rackGo.transform.localPosition = rackPos;
                    CreateBox("Cabinet", rackGo.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.80f, 2.16f, 0.80f), mats.Steel);
                    Renderer fbNorm = CreateSphere("RelayLed_Norm", rackGo.transform, new Vector3(0.41f, 0.96f, 0.18f), 0.04f, mats.LampInitial).GetComponent<Renderer>();
                    Renderer fbTrip = CreateSphere("RelayLed_Trip", rackGo.transform, new Vector3(0.41f, 0.96f, 0.08f), 0.04f, mats.LampInitial).GetComponent<Renderer>();
                    ControlHouseLiveIndicators ind = rackGo.AddComponent<ControlHouseLiveIndicators>();
                    ind.ConfigureRelayRack(controller, fbNorm, fbTrip, alarmGroups[i], breakerGroups[i]);
                }

                // Compact anodized bay header plate mounted forward (+X) above front bezel, clear of rear drop chutes (X=-8.14)
                CreateRackHeaderPlate(racksRoot.transform, $"HeaderPlate_Bay{i + 1}", headers[i],
                    new Vector3(-7.53f, 2.38f, rackZs[i]), Quaternion.Euler(0f, -90f, 0f), mats, font, $"world.rack_{i + 1}");
            }
        }

        private static void CreateRackHeaderPlate(
            Transform parent, string name, string label, Vector3 localPos, Quaternion localRot, MaterialSet mats, Font font, string locKey = null)
        {
            GameObject plate = new GameObject(name);
            plate.transform.SetParent(parent, false);
            plate.transform.localPosition = localPos;
            plate.transform.localRotation = localRot;

            StripCollider(CreateBox("PlateBack", plate.transform, Vector3.zero, new Vector3(0.82f, 0.20f, 0.04f), mats.CabinetDark));

            GameObject canvasGo = new GameObject("HeaderCanvas");
            canvasGo.transform.SetParent(plate.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.0020f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(390f, 90f);

            Text txt = CreateUiText("HeaderText", canvasGo.transform, font, label,
                22, FontStyle.Bold, new Color(0.95f, 0.88f, 0.45f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            txt.raycastTarget = false;
            if (!string.IsNullOrEmpty(locKey))
            {
                AttachLoc(txt, locKey);
            }
        }

        private static void BuildOverheadCableTrays(Transform parent, MaterialSet mats)
        {
            GameObject traysRoot = new GameObject("OverheadCableTrays");
            traysRoot.transform.SetParent(parent, false);

            const float trayY = 2.85f;
            const float ceilY = 3.72f;
            const float trayWidth = 0.42f;

            // Main horizontal ladder runs aligned over rear rack/charger cable glands (West=-8.14, East=+8.08)
            CreateLadderTrayRun(traysRoot.transform, "TrayRun_West",
                new Vector3(-8.14f, trayY, -16.50f), new Vector3(-8.14f, trayY, -12.60f), trayWidth, ceilY, mats);
            CreateLadderTrayRun(traysRoot.transform, "TrayRun_North",
                new Vector3(-8.14f, trayY, -12.60f), new Vector3(8.08f, trayY, -12.60f), trayWidth, ceilY, mats);
            CreateLadderTrayRun(traysRoot.transform, "TrayRun_East",
                new Vector3(8.08f, trayY, -12.60f), new Vector3(8.08f, trayY, -17.85f), trayWidth, ceilY, mats);

            // Vertical drop-chutes into West relay racks (rear gland box side, clear of front header plates)
            float[] rackZs = { -13.60f, -14.48f, -15.36f, -16.24f };
            for (int i = 0; i < rackZs.Length; i++)
            {
                CreateVerticalTrayDrop(traysRoot.transform, $"Drop_RelayRack_{i + 1}",
                    new Vector3(-8.14f, trayY, rackZs[i]), 2.26f, mats);
            }

            // Vertical drop-chutes into East DC equipment (rear conduit hub side, clear of front labels)
            CreateVerticalTrayDrop(traysRoot.transform, "Drop_DC_MAIN", new Vector3(8.08f, trayY, -13.50f), 2.10f, mats);
            CreateVerticalTrayDrop(traysRoot.transform, "Drop_BatteryRack", new Vector3(8.08f, trayY, -15.80f), 1.90f, mats);
            CreateVerticalTrayDrop(traysRoot.transform, "Drop_BatteryCharger", new Vector3(8.08f, trayY, -17.75f), 1.99f, mats);
        }

        private static void CreateLadderTrayRun(
            Transform parent, string name, Vector3 start, Vector3 end, float width, float ceilingY, MaterialSet mats)
        {
            GameObject run = new GameObject(name);
            run.transform.SetParent(parent, false);

            Vector3 diff = end - start;
            float len = diff.magnitude;
            if (len < 0.1f) return;

            Vector3 dir = diff / len;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            float halfW = width * 0.5f;
            Vector3 mid = (start + end) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            // Side rails
            GameObject railL = CreateBox("Rail_L", run.transform, mid - (side * halfW), new Vector3(0.04f, 0.08f, len), mats.PortalGalvSteel);
            railL.transform.localRotation = rot;
            StripCollider(railL);

            GameObject railR = CreateBox("Rail_R", run.transform, mid + (side * halfW), new Vector3(0.04f, 0.08f, len), mats.PortalGalvSteel);
            railR.transform.localRotation = rot;
            StripCollider(railR);

            // Bundled dark cable run inside ladder tray
            GameObject cableBed = CreateBox("CableBundle", run.transform, mid - new Vector3(0f, 0.01f, 0f), new Vector3(width * 0.62f, 0.045f, len - 0.06f), mats.CabinetDark);
            cableBed.transform.localRotation = rot;
            StripCollider(cableBed);

            // Cross rungs spaced every 0.45 m
            int rungCount = Mathf.Max(2, Mathf.RoundToInt(len / 0.45f));
            for (int i = 0; i <= rungCount; i++)
            {
                Vector3 rp = Vector3.Lerp(start, end, (float)i / rungCount) - new Vector3(0f, 0.03f, 0f);
                GameObject rung = CreateBox($"Rung_{i}", run.transform, rp, new Vector3(width, 0.025f, 0.03f), mats.PortalGalvSteel);
                rung.transform.localRotation = rot;
                StripCollider(rung);
            }

            // Ceiling threaded-rod hangers spaced every ~2.4 m
            int hangerCount = Mathf.Max(2, Mathf.RoundToInt(len / 2.4f) + 1);
            float rodLen = Mathf.Max(0.2f, ceilingY - start.y);
            for (int i = 0; i < hangerCount; i++)
            {
                Vector3 hp = Vector3.Lerp(start, end, (float)i / (hangerCount - 1));
                Vector3 rodCenter = hp + new Vector3(0f, rodLen * 0.5f, 0f);
                StripCollider(CreateCylinder($"HangerL_{i}", run.transform, rodCenter - (side * (halfW - 0.02f)),
                    new Vector3(0.022f, rodLen * 0.5f, 0.022f), mats.Steel));
                StripCollider(CreateCylinder($"HangerR_{i}", run.transform, rodCenter + (side * (halfW - 0.02f)),
                    new Vector3(0.022f, rodLen * 0.5f, 0.022f), mats.Steel));
            }
        }

        private static void CreateVerticalTrayDrop(Transform parent, string name, Vector3 topPos, float bottomY, MaterialSet mats)
        {
            float h = topPos.y - bottomY;
            if (h <= 0.08f) return;
            Vector3 mid = new Vector3(topPos.x, bottomY + (h * 0.5f), topPos.z);
            StripCollider(CreateBox(name, parent, mid, new Vector3(0.18f, h, 0.14f), mats.CabinetDark));
            StripCollider(CreateBox($"{name}_Collar", parent, new Vector3(topPos.x, topPos.y - 0.04f, topPos.z), new Vector3(0.26f, 0.06f, 0.22f), mats.PortalGalvSteel));
        }

        private static void BuildControlHouseInteriorProps(Transform parent, MaterialSet mats, Font font)
        {
            GameObject props = new GameObject("InteriorProps");
            props.transform.SetParent(parent, false);

            // --- 1. Compact SCADA Operator Desk & Chair (open South floor, well behind ControlPanel_1..4) ---
            GameObject desk = new GameObject("SCADA_OperatorDesk");
            desk.transform.SetParent(props.transform, false);
            desk.transform.localPosition = new Vector3(0.0f, ControlHouseFloorTopY, -16.85f);

            // Desk top & legs
            CreateBox("DeskTop", desk.transform, new Vector3(0f, 0.76f, 0f), new Vector3(2.40f, 0.06f, 0.95f), mats.CabinetDark);
            CreateBox("Leg_NW", desk.transform, new Vector3(-1.12f, 0.37f, 0.40f), new Vector3(0.06f, 0.74f, 0.06f), mats.Steel);
            CreateBox("Leg_SW", desk.transform, new Vector3(-1.12f, 0.37f, -0.40f), new Vector3(0.06f, 0.74f, 0.06f), mats.Steel);
            CreateBox("DrawerPedestal", desk.transform, new Vector3(0.84f, 0.37f, 0f), new Vector3(0.54f, 0.72f, 0.80f), mats.Steel);

            // Dual angled widescreen SCADA monitors facing South (-Z toward seated operator)
            for (int m = -1; m <= 1; m += 2)
            {
                GameObject mon = new GameObject($"ScadaMonitor_{(m < 0 ? "L" : "R")}");
                mon.transform.SetParent(desk.transform, false);
                mon.transform.localPosition = new Vector3(m * 0.36f, 1.07f, 0.16f);
                mon.transform.localRotation = Quaternion.Euler(0f, m * 14f, 0f);
                StripCollider(CreateBox("StandBase", mon.transform, new Vector3(0f, -0.27f, 0.02f), new Vector3(0.18f, 0.02f, 0.16f), mats.CabinetDark));
                StripCollider(CreateBox("StandNeck", mon.transform, new Vector3(0f, -0.14f, 0.04f), new Vector3(0.05f, 0.24f, 0.04f), mats.CabinetDark));
                StripCollider(CreateBox("Bezel", mon.transform, Vector3.zero, new Vector3(0.62f, 0.36f, 0.035f), mats.CabinetDark));
                StripCollider(CreateBox("Display", mon.transform, new Vector3(0f, 0f, -0.020f), new Vector3(0.58f, 0.32f, 0.008f), mats.ScadaScreen));
            }

            // Keyboard, mouse & open Operations Logbook
            StripCollider(CreateBox("Keyboard", desk.transform, new Vector3(-0.08f, 0.80f, -0.18f), new Vector3(0.46f, 0.02f, 0.15f), mats.CabinetDark));
            StripCollider(CreateBox("Mouse", desk.transform, new Vector3(0.24f, 0.80f, -0.18f), new Vector3(0.06f, 0.025f, 0.10f), mats.CabinetDark));
            StripCollider(CreateBox("LogbookCover", desk.transform, new Vector3(-0.82f, 0.80f, -0.10f), new Vector3(0.42f, 0.02f, 0.30f), mats.CabinetDark));
            StripCollider(CreateBox("LogbookPages", desk.transform, new Vector3(-0.82f, 0.815f, -0.10f), new Vector3(0.38f, 0.015f, 0.26f), mats.LogbookPaper));

            // Ergonomic swivel chair on South side of desk
            GameObject chair = new GameObject("OperatorChair");
            chair.transform.SetParent(desk.transform, false);
            chair.transform.localPosition = new Vector3(0f, 0f, -0.72f);
            StripCollider(CreateCylinder("BasePost", chair.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.08f, 0.24f, 0.08f), mats.Steel));
            StripCollider(CreateBox("CasterArm_A", chair.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.56f, 0.04f, 0.06f), mats.CabinetDark));
            StripCollider(CreateBox("CasterArm_B", chair.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.06f, 0.04f, 0.56f), mats.CabinetDark));
            CreateBox("Seat", chair.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.50f, 0.07f, 0.48f), mats.CabinetDark);
            CreateBox("Backrest", chair.transform, new Vector3(0f, 0.78f, -0.22f), new Vector3(0.46f, 0.52f, 0.07f), mats.CabinetDark);

            // --- 2. Safety Corner near interior entry door ---
            // Glowing green EXIT sign above interior doorway facing South (-Z)
            GameObject exitSign = new GameObject("Interior_EXIT_Sign");
            exitSign.transform.SetParent(props.transform, false);
            exitSign.transform.localPosition = new Vector3(-7.33f, 2.82f, -11.63f);
            StripCollider(CreateBox("SignFrame", exitSign.transform, Vector3.zero, new Vector3(0.56f, 0.26f, 0.08f), mats.CabinetDark));
            StripCollider(CreateBox("SignFace", exitSign.transform, new Vector3(0f, 0f, -0.045f), new Vector3(0.48f, 0.20f, 0.01f), mats.ExitGreen));
            GameObject exitCanvasGo = new GameObject("ExitTextCanvas");
            exitCanvasGo.transform.SetParent(exitSign.transform, false);
            exitCanvasGo.transform.localPosition = new Vector3(0f, 0f, -0.055f);
            exitCanvasGo.transform.localRotation = Quaternion.identity;
            exitCanvasGo.transform.localScale = Vector3.one * 0.0025f;
            Canvas exitCanvas = exitCanvasGo.AddComponent<Canvas>();
            exitCanvas.renderMode = RenderMode.WorldSpace;
            exitCanvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 70f);
            Text exitTxt = CreateUiText("ExitText", exitCanvasGo.transform, font, "EXIT",
                36, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            exitTxt.raycastTarget = false;
            AttachLoc(exitTxt, "world.exit");

            // Wall-mounted red CO2 Fire Extinguisher on interior North pillar beside doorway
            GameObject ext = new GameObject("CO2_FireExtinguisher");
            ext.transform.SetParent(props.transform, false);
            ext.transform.localPosition = new Vector3(-5.95f, 1.05f, -11.72f);
            StripCollider(CreateBox("WallBracket", ext.transform, new Vector3(0f, 0.05f, 0.11f), new Vector3(0.16f, 0.42f, 0.04f), mats.CabinetDark));
            StripCollider(CreateCylinder("Cylinder", ext.transform, Vector3.zero, new Vector3(0.18f, 0.30f, 0.18f), mats.FireRed));
            StripCollider(CreateCylinder("ValveNeck", ext.transform, new Vector3(0f, 0.33f, 0f), new Vector3(0.06f, 0.05f, 0.06f), mats.CabinetDark));
            GameObject horn = CreateCylinder("DischargeHorn", ext.transform, new Vector3(0.09f, 0.18f, -0.06f),
                new Vector3(0.06f, 0.14f, 0.06f), mats.CabinetDark, Quaternion.Euler(20f, 0f, -25f));
            StripCollider(horn);

            // Wall-mounted Spare Hot Stick Rack on South-West interior wall
            GameObject stickRack = new GameObject("SpareHotStickRack");
            stickRack.transform.SetParent(props.transform, false);
            stickRack.transform.localPosition = new Vector3(-6.40f, 1.45f, -18.30f);
            StripCollider(CreateBox("Bracket_W", stickRack.transform, new Vector3(-0.75f, 0f, 0.05f), new Vector3(0.08f, 0.50f, 0.14f), mats.CabinetDark));
            StripCollider(CreateBox("Bracket_E", stickRack.transform, new Vector3(0.75f, 0f, 0.05f), new Vector3(0.08f, 0.50f, 0.14f), mats.CabinetDark));
            for (int s = 0; s < 2; s++)
            {
                float sy = s == 0 ? 0.12f : -0.12f;
                StripCollider(CreateCylinder($"HotStick_{s}", stickRack.transform, new Vector3(0f, sy, 0.10f),
                    new Vector3(0.038f, 1.15f, 0.038f), mats.HotStickYellow, Quaternion.Euler(0f, 0f, 90f)));
                StripCollider(CreateCylinder($"HotStickGrip_{s}", stickRack.transform, new Vector3(-0.85f, sy, 0.10f),
                    new Vector3(0.048f, 0.18f, 0.048f), mats.CabinetDark, Quaternion.Euler(0f, 0f, 90f)));
                StripCollider(CreateBox($"HotStickTip_{s}", stickRack.transform, new Vector3(1.18f, sy, 0.10f),
                    new Vector3(0.08f, 0.05f, 0.04f), mats.Aluminum));
            }

            // --- 3. Interior dark rubber cove baseboards (0.12 m high) ---
            float baseY = ControlHouseFloorTopY + 0.06f;
            StripCollider(CreateBox("Baseboard_South", props.transform, new Vector3(0f, baseY, -18.385f), new Vector3(17.0f, 0.12f, 0.03f), mats.CabinetDark));
            StripCollider(CreateBox("Baseboard_West", props.transform, new Vector3(-8.485f, baseY, -15.0f), new Vector3(0.03f, 0.12f, 6.8f), mats.CabinetDark));
            StripCollider(CreateBox("Baseboard_East", props.transform, new Vector3(8.485f, baseY, -15.0f), new Vector3(0.03f, 0.12f, 6.8f), mats.CabinetDark));
            StripCollider(CreateBox("Baseboard_NorthWindow", props.transform, new Vector3(1.44f, baseY, -11.615f), new Vector3(14.08f, 0.12f, 0.03f), mats.CabinetDark));

            // --- 4. Raised-floor tile grid accent (flush at Y = 0.105m, zero Z-fighting) ---
            GameObject gridRoot = new GameObject("RaisedFloorGrid");
            gridRoot.transform.SetParent(props.transform, false);
            float seamY = ControlHouseFloorTopY + 0.005f;
            for (float x = -7.2f; x <= 7.21f; x += 1.2f)
            {
                StripCollider(CreateBox($"Seam_X_{x:F1}", gridRoot.transform, new Vector3(x, seamY, -15.0f),
                    new Vector3(0.015f, 0.004f, 6.6f), mats.CabinetDark));
            }
            for (float z = -17.4f; z <= -12.59f; z += 1.2f)
            {
                StripCollider(CreateBox($"Seam_Z_{z:F1}", gridRoot.transform, new Vector3(0f, seamY, z),
                    new Vector3(16.8f, 0.004f, 0.015f), mats.CabinetDark));
            }
        }

        private static void TagAllExplainableEquipment(Transform yardRoot)
        {
            // --- 69 kV Switchyard ---
            TagExplainable(yardRoot, "Gantry_SRC_69KV_1", "SRC_69KV_1",
                "69 kV Grid Incomer 1 (SRC_69KV_1)", "69 kV Transmission",
                "Primary high-voltage transmission take-off portal supplying Bay 1 from the utility grid. Provides the 0 deg phase reference ahead of the Dyn1 step-down transformer.",
                "69 kV L-L | 3-Phase Overhead | Ref 0 deg", "SRC_69KV_1", "explain_line_portal", "eq.src1");
            TagExplainable(yardRoot, "Gantry_SRC_69KV_2", "SRC_69KV_2",
                "69 kV Grid Incomer 2 (SRC_69KV_2)", "69 kV Transmission",
                "Secondary high-voltage transmission take-off portal feeding Bay 2 and TR-2. Together with Line 1, enables N-1 utility supply redundancy.",
                "69 kV L-L | 3-Phase Overhead | Ref 0 deg", "SRC_69KV_2", "explain_line_portal", "eq.src2");
            TagExplainable(yardRoot, "Switch_89-L1", "89-L1",
                "89-L1 — 69 kV Line Disconnector", "69 kV Switchgear",
                "Motorized air-break isolating switch providing a visible open gap on Bay 1. Must ONLY be operated with zero load current after 52-L1 is open.",
                "ANSI 89 | 69 kV | 1250 A | No-Load Only", "89-L1", "explain_ds_69kv", "eq.89l1");
            TagExplainable(yardRoot, "Switch_89-L2", "89-L2",
                "89-L2 — 69 kV Line Disconnector", "69 kV Switchgear",
                "Bay 2 line isolating disconnector. Inspect its terminal clamps with the Thermal IR Camera [4] to detect high-resistance loose-clamp heating under load.",
                "ANSI 89 | 69 kV | 1250 A | Check Hotspot [4]", "89-L2", "explain_ds_69kv", "eq.89l2");
            TagExplainable(yardRoot, "Switch_89-S", "89-S",
                "89-S — 69 kV Bus Sectionalizer", "69 kV Switchgear",
                "Cross-bay air-break switch linking the 69 kV feeds of Bay 1 and Bay 2. Normally Open; interlocks block switching if significant transfer current would be broken.",
                "ANSI 89 | 69 kV | Normally Open | Cross-Bay Tie", "89-S", "explain_ds_89s", "eq.89s");
            TagExplainable(yardRoot, "Breaker_52-L1", "52-L1",
                "52-L1 — 69 kV SF6 Circuit Breaker", "69 kV Switchgear",
                "Primary Bay 1 fault-interrupting breaker using pressurized SF6 gas to quench high-energy arcs. Trip and close coils require healthy 125 V DC station power.",
                "ANSI 52 | 69 kV | 31.5 kA Interrupt | 125 V DC Coils", "52-L1", "explain_cb_69kv", "eq.52l1");
            TagExplainable(yardRoot, "Breaker_52-L2", "52-L2",
                "52-L2 — 69 kV SF6 Circuit Breaker", "69 kV Switchgear",
                "Bay 2 SF6 power circuit breaker protecting the TR-2 primary winding. Trips automatically under ANSI 50/51, 87T, or 63 Buchholz relay operations.",
                "ANSI 52 | 69 kV | 31.5 kA Interrupt | 125 V DC Coils", "52-L2", "explain_cb_69kv", "eq.52l2");
            TagExplainable(yardRoot, "EarthingSwitch_89G-HV1", "89G-HV1",
                "89G-HV1 — 69 kV Earthing Switch", "69 kV Safety Grounding",
                "Connects the isolated TR-1 HV bus directly to the substation ground grid for safe maintenance. NEVER close until 52-L1/89-L1 are open and Hot Stick [2] confirms 0 V.",
                "ANSI 89G | 69 kV | Grounded Safety Interlock", "89G-HV1", "explain_es_69kv", "eq.89g1");
            TagExplainable(yardRoot, "EarthingSwitch_89G-HV2", "89G-HV2",
                "89G-HV2 — 69 kV Earthing Switch", "69 kV Safety Grounding",
                "Connects the isolated TR-2 HV bus directly to station earth during Bay 2 maintenance. Mechanically and electrically interlocked against live closing.",
                "ANSI 89G | 69 kV | Grounded Safety Interlock", "89G-HV2", "explain_es_69kv", "eq.89g2");
            TagExplainable(yardRoot, "Transformer_TR-1", "TR-1",
                "TR-1 — 10 MVA Power Transformer", "Power Transformation",
                "Steps 69 kV down to 13.8 kV for Main Bus A with a -30 deg Dyn1 phase shift. Its on-load tap changer (OLTC) regulates Bus A voltage automatically or manually.",
                "10 MVA | 69/13.8 kV Dyn1 | Z=7.5% | OLTC +/-8 Taps", "TR-1", "explain_tr_main", "eq.tr1");
            TagExplainable(yardRoot, "Transformer_TR-2", "TR-2",
                "TR-2 — 10 MVA Power Transformer", "Power Transformation",
                "Supplies Main Bus B and the heavy 5.5 MW industrial feeder. Parallel with TR-1 only when OLTC taps match closely to avoid circulating reactive current.",
                "10 MVA | 69/13.8 kV Dyn1 | Z=7.5% | OLTC +/-8 Taps", "TR-2", "explain_tr_main", "eq.tr2");
            TagExplainable(yardRoot, "Transformer_FireWall", "FIRE_WALL",
                "Transformer Oil-Blast Fire Wall", "Substation Civil / Safety",
                "Reinforced concrete barrier isolating TR-1 and TR-2 so an oil fire or catastrophic bushing rupture on one transformer cannot damage the adjacent unit.",
                "4.8 m Reinforced Concrete | Oil Containment Bund", "", "explain_fire_wall", "eq.firewall");

            // --- 13.8 kV Switchyard ---
            TagExplainable(yardRoot, "Breaker_52-T1", "52-T1",
                "52-T1 — 13.8 kV TR-1 Secondary Breaker", "13.8 kV Switchgear",
                "Connects TR-1's 13.8 kV secondary winding to Main Bus A. Open both 52-T1 and 52-L1 to fully de-energize TR-1 and avoid backfeeding from Bus B through 52-T.",
                "ANSI 52 | 13.8 kV | 125 V DC Trip/Close", "52-T1", "explain_cb_13kv", "eq.52t1");
            TagExplainable(yardRoot, "Breaker_52-T2", "52-T2",
                "52-T2 — 13.8 kV TR-2 Secondary Breaker", "13.8 kV Switchgear",
                "Connects TR-2's 13.8 kV secondary winding to Main Bus B. Trips alongside 52-L2 during a TR-2 87T differential or 63 Buchholz protection trip.",
                "ANSI 52 | 13.8 kV | 125 V DC Trip/Close", "52-T2", "explain_cb_13kv", "eq.52t2");
            TagExplainable(yardRoot, "Breaker_52-T", "52-T",
                "52-T — 13.8 kV Bus-Tie Breaker", "13.8 kV Switchgear",
                "Couples Main Bus A and Main Bus B for N-1 load transfer or parallel transformer operation. Supervised by ANSI 25 Synchrocheck (<= 3.5% voltage mismatch).",
                "ANSI 52 / 25 | 13.8 kV | Normally Open Tie", "52-T", "explain_cb_13kv", "eq.52t");
            TagExplainable(yardRoot, "Bus_BUS_A_13KV", "BUS_A_13KV",
                "BUS_A_13KV — 13.8 kV Main Bus A", "13.8 kV Buswork",
                "Rigid tubular aluminum busbar collecting TR-1 power for Urban Feeder 52-F1 and Station Aux 52-F4. Use [X] X-Ray or [2] Hot Stick to verify energization state.",
                "13.8 kV L-L | Tubular Aluminum | -30 deg Dyn1", "BUS_A_13KV", "explain_bus_13kv", "eq.busa");
            TagExplainable(yardRoot, "Bus_BUS_B_13KV", "BUS_B_13KV",
                "BUS_B_13KV — 13.8 kV Main Bus B", "13.8 kV Buswork",
                "Rigid tubular aluminum busbar serving Industrial Feeder 52-F2 (0.78 PF lagging) and Switched Capacitor Bank 52-F3 for local reactive compensation.",
                "13.8 kV L-L | Tubular Aluminum | -30 deg Dyn1", "BUS_B_13KV", "explain_bus_13kv", "eq.busb");
            TagExplainable(yardRoot, "Breaker_52-F1", "52-F1",
                "52-F1 — Urban Feeder 1 Breaker", "13.8 kV Feeders",
                "Supplies the 4.5 MW, 0.90 PF lagging urban distribution load from Bus A. Protected by ANSI 50/51 overcurrent relaying.",
                "ANSI 52 / 50/51 | 4.5 MW Urban | 0.90 PF Lag", "52-F1", "explain_cb_13kv", "eq.52f1");
            TagExplainable(yardRoot, "Breaker_52-F2", "52-F2",
                "52-F2 — Industrial Feeder 2 Breaker", "13.8 kV Feeders",
                "Feeds the heavy 5.5 MW, 0.78 PF lagging industrial load from Bus B. Low power factor causes noticeable Bus B voltage sag without capacitor bank 52-F3.",
                "ANSI 52 / 50/51 | 5.5 MW Industrial | 0.78 PF Lag", "52-F2", "explain_cb_13kv", "eq.52f2");
            TagExplainable(yardRoot, "Breaker_52-F3", "52-F3",
                "52-F3 — Capacitor Bank Breaker", "13.8 kV Reactive Control",
                "Switches the 2.4 Mvar shunt capacitor bank onto Bus B to cancel inductive lag, boost voltage, and lower TR-2 current and heating.",
                "ANSI 52 | 13.8 kV | 2.4 Mvar Capacitive", "52-F3", "explain_cb_13kv", "eq.52f3");
            TagExplainable(yardRoot, "Breaker_52-F4", "52-F4",
                "52-F4 — Auxiliary Services Breaker", "13.8 kV Station Aux",
                "Feeds the station auxiliary transformer (AuxTx_13kV) powering Control House lighting, HVAC, and the 125 V DC battery charger. Opening it triggers AC FAIL.",
                "ANSI 52 | 0.15 MW Aux | Feeds 125 V DC Charger", "52-F4", "explain_cb_13kv", "eq.52f4");
            TagExplainable(yardRoot, "CapBank_NODE_F3_CAP", "CapBank_13kV",
                "2.4 Mvar Shunt Capacitor Bank", "13.8 kV Reactive Control",
                "Rack of switched MV capacitor cans supplying leading reactive power locally on Bus B. Check Phasor Probe [5] before and after closing 52-F3 to see phase shift.",
                "13.8 kV | 2.4 Mvar | Boosts PF & Voltage", "NODE_F3_CAP", "explain_capbank_13kv", "eq.capbank");
            TagExplainable(yardRoot, "AuxService_NODE_F4_AUX", "AuxTx_13kV",
                "AuxTx_13kV — Station Auxiliary Transformer", "13.8 kV Station Aux",
                "Steps 13.8 kV down to low-voltage AC station service supplying Control House lighting, HVAC, and the 125 V DC float battery charger.",
                "13.8 kV / 220-127 V AC | Feeds Control House & Charger", "NODE_F4_AUX", "explain_aux_tx", "eq.auxtx");
            TagExplainable(yardRoot, "Gantry_NODE_F1_LOAD", "NODE_F1_LOAD",
                "F1 Outgoing Feeder Portal (Urban)", "13.8 kV Feeders",
                "Outgoing 13.8 kV overhead feeder take-off carrying 4.5 MW residential/commercial load at 0.90 PF lagging.",
                "13.8 kV | 4.5 MW | 0.90 PF Lag", "NODE_F1_LOAD", "explain_bus_13kv", "eq.f1portal");
            TagExplainable(yardRoot, "Gantry_NODE_F2_LOAD", "NODE_F2_LOAD",
                "F2 Outgoing Feeder Portal (Industrial)", "13.8 kV Feeders",
                "Outgoing 13.8 kV overhead feeder carrying 5.5 MW industrial motor load at 0.78 PF lagging.",
                "13.8 kV | 5.5 MW | 0.78 PF Lag", "NODE_F2_LOAD", "explain_bus_13kv", "eq.f2portal");

            // --- Control House ---
            TagExplainable(yardRoot, "ControlHouse/ControlPanel_1_Bay1", "PANEL_1",
                "Panel 1 — Bay 1 & Bus A Control", "Control House Panels",
                "Remote SCADA console for Bay 1 breakers (52-L1, 52-T1, 52-F1, 52-F4), TR-1 OLTC tap stepping, and live Bus A telemetry. Press [E] to enter Focus Mode.",
                "Focus Mode [E] | TR-1 OLTC & Bus A Metering", "BUS_A_13KV", "explain_control_panel", "eq.panel1");
            TagExplainable(yardRoot, "ControlHouse/ControlPanel_2_Bay2", "PANEL_2",
                "Panel 2 — Bay 2 & Bus B Control", "Control House Panels",
                "Remote SCADA console for Bay 2 breakers (52-L2, 52-T2, 52-F2, 52-F3 Cap Bank), TR-2 OLTC tap stepping, and live Bus B telemetry.",
                "Focus Mode [E] | TR-2 OLTC & Bus B Metering", "BUS_B_13KV", "explain_control_panel", "eq.panel2");
            TagExplainable(yardRoot, "ControlHouse/ControlPanel_3_TieAndDc", "PANEL_3",
                "Panel 3 — Station Tie, 125 V DC & Safety", "Control House Panels",
                "Controls Bus-Tie 52-T, 125 V DC battery breaker DC-MAIN, safety Interlocks ON/OFF bypass, and Station Reset.",
                "Focus Mode [E] | 52-T, DC-MAIN, Interlocks", "BUS_DC_125V", "explain_control_panel", "eq.panel3");
            TagExplainable(yardRoot, "ControlHouse/ControlPanel_4_Protection", "PANEL_4",
                "Panel 4 — ANSI Protection & Annunciator", "Control House Panels",
                "Houses the 10-tile ISA-18.1 alarm annunciator, ANSI 25 Synchrocheck status, ACK/RESET buttons, and Sandbox fault-injection tests.",
                "ANSI 50/51, 87T, 27/59, 25, 63 | 10-Tile Grid", "ControlPanel_4_Protection", "explain_control_panel", "eq.panel4");

            TagExplainable(yardRoot, "ControlHouse/RelayRacks_WestWall/RelayRack_Bay1", "RELAY_RACK_BAY1",
                "Relay Rack — Bay 1 (69 kV L1 / TR-1)", "Control House Protection",
                "19-inch rack hosting numerical IED relays for TR-1 differential (87T), Buchholz (63), and thermal overload (49). Green LED = DC OK; Red LED = Trip/Alarm.",
                "19-in Rack | ANSI 87T / 63 / 49 | 125 V DC Powered", "BUS_DC_125V", "explain_relay_rack", "eq.rack1");
            TagExplainable(yardRoot, "ControlHouse/RelayRacks_WestWall/RelayRack_Bay2", "RELAY_RACK_BAY2",
                "Relay Rack — Bay 2 (69 kV L2 / TR-2)", "Control House Protection",
                "Numerical protection rack for Bay 2 and TR-2. Monitors internal winding faults (87T), Buchholz gas (63), and thermal overload (49).",
                "19-in Rack | ANSI 87T / 63 / 49 | 125 V DC Powered", "BUS_DC_125V", "explain_relay_rack", "eq.rack2");
            TagExplainable(yardRoot, "ControlHouse/RelayRacks_WestWall/RelayRack_Bay3", "RELAY_RACK_BAY3",
                "Relay Rack — Bay 3 (13.8 kV Bus / Tie)", "Control House Protection",
                "Monitors 13.8 kV bus voltage (27/59) and ANSI 25 Synchrocheck across Bus-Tie 52-T before paralleling Bus A and Bus B.",
                "19-in Rack | ANSI 27 / 59 / 25 | 125 V DC Powered", "BUS_DC_125V", "explain_relay_rack", "eq.rack3");
            TagExplainable(yardRoot, "ControlHouse/RelayRacks_WestWall/RelayRack_Bay4", "RELAY_RACK_BAY4",
                "Relay Rack — Bay 4 (Feeders / RTU)", "Control House Protection",
                "Houses feeder overcurrent relays (50/51), DC failure monitor (72), and the station SCADA RTU communicating with Panels 1-4.",
                "19-in Rack | ANSI 50/51 / 72 / SCADA RTU", "BUS_DC_125V", "explain_relay_rack", "eq.rack4");

            TagExplainable(yardRoot, "ControlHouse/BatteryCharger_125V", "CHARGER_125V",
                "125 V DC Float Battery Charger", "125 V DC System",
                "Rectifier powered by station aux AC (52-F4 / NODE_F4_AUX) keeping the station battery bank floated. If 52-F4 opens, amber AC FAIL pulses as the battery carries DC load.",
                "AC Input: 52-F4 Aux | DC Output: 125 V DC Float", "CHARGER_125V", "explain_battery_charger", "eq.charger");
            TagExplainable(yardRoot, "ControlHouse/BatteryRack_125VDC", "BATTERY_125VDC",
                "125 V DC Station Battery Bank", "125 V DC System",
                "Two-tier bank of industrial battery cells wired with copper inter-cell busbars. Supplies uninterrupted trip/close coil and relay power even during a total blackout.",
                "125 V DC | 2 Tiers x 6 Cell Modules | Copper Busbars", "BUS_DC_125V", "explain_battery_rack", "eq.battery");
            TagExplainable(yardRoot, "ControlHouse/Switch_DC-MAIN", "DC-MAIN",
                "DC-MAIN — 125 V DC Battery Breaker", "125 V DC System",
                "Main DC disconnect feeding all circuit breaker trip/close coils and protection relays. Opening DC-MAIN disables remote and electrical breaker switching.",
                "ANSI 72 | 125 V DC Main Feed | LOTO Capable [L]", "DC-MAIN", "explain_dc_main", "eq.dcmain");
            TagExplainable(yardRoot, "ControlHouse/InteriorProps/SCADA_OperatorDesk", "SCADA_DESK",
                "SCADA Operator Workstation", "Control House Operations",
                "Local operator desk with dual telemetry monitors and the station switching logbook used for switching orders, fault reviews, and shift handovers.",
                "Dual SCADA Monitors | Switching Logbook", "", "explain_scada_desk", "eq.scada");
        }

        private static void TagExplainable(
            Transform yardRoot,
            string childPath,
            string equipmentId,
            string displayName,
            string category,
            string description,
            string specsLine,
            string linkedId,
            string voiceClipId = "",
            string locKeyPrefix = "",
            Vector3 beamOffset = default)
        {
            Transform t = yardRoot.Find(childPath);
            if (t == null)
            {
                return;
            }

            DroneExplainableEquipment eq = t.GetComponent<DroneExplainableEquipment>()
                ?? t.gameObject.AddComponent<DroneExplainableEquipment>();
            eq.Configure(equipmentId, displayName, category, description, specsLine, linkedId, voiceClipId, beamOffset, locKeyPrefix);

            // Ensure at least one non-trigger collider exists so center-screen [Q] raycasts can hit it
            Collider[] cols = t.GetComponentsInChildren<Collider>(false);
            bool hasSolid = false;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && !cols[i].isTrigger)
                {
                    hasSolid = true;
                    break;
                }
            }

            if (!hasSolid)
            {
                EquipmentPrefabRegistry.EnsureSolidCollider(t.gameObject);
            }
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
                new KeyValuePair<string, Vector3>("BatteryRack_125VDC", new Vector3(7.7f, 1.4f, -15.8f)),
                // Safe Control House doorway transit gates & expanded tour/lab anchors
                new KeyValuePair<string, Vector3>("Door_Outside", new Vector3(-7.25f, 2.00f, -10.20f)),
                new KeyValuePair<string, Vector3>("Door_Inside", new Vector3(-7.25f, 1.90f, -13.10f)),
                new KeyValuePair<string, Vector3>("89-S", new Vector3(0.0f, 2.6f, 12.5f)),
                new KeyValuePair<string, Vector3>("89G-HV2", new Vector3(9.5f, 2.2f, 6.2f)),
                new KeyValuePair<string, Vector3>("BUS_B_13KV", new Vector3(6.5f, 2.8f, -5.0f)),
                new KeyValuePair<string, Vector3>("CapBank_13kV", new Vector3(19.0f, 2.2f, -7.5f)),
                new KeyValuePair<string, Vector3>("AuxTx_13kV", new Vector3(-18.5f, 2.0f, -7.5f)),
                new KeyValuePair<string, Vector3>("RelayRacks_West", new Vector3(-6.45f, 1.95f, -14.92f)),
                new KeyValuePair<string, Vector3>("BatteryCharger_125V", new Vector3(6.40f, 1.90f, -17.45f)),
                new KeyValuePair<string, Vector3>("ControlPanels_North", new Vector3(0.0f, 1.85f, -14.10f))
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
            AttachLoc(npClose.GetComponentInChildren<Text>(), "modal.np.close");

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
            AttachLoc(frReset.GetComponentInChildren<Text>(), "modal.fr.reset");
            Button frDismiss = CreateUiButton("DismissButton", frRoot.transform, font, "DISMISS (KEEP TRIPPED)",
                new Color(0.40f, 0.22f, 0.22f, 1f), new Vector2(0.54f, 0.04f), new Vector2(0.82f, 0.13f));
            AttachLoc(frDismiss.GetComponentInChildren<Text>(), "modal.fr.dismiss");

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
            AttachLoc(sldTitle, "sld.title");
            Button sldClose = CreateUiButton("CloseSldButton", sldRoot.transform, font, "CLOSE [Tab / Esc]",
                new Color(0.24f, 0.34f, 0.48f, 1f), new Vector2(0.85f, 0.92f), new Vector2(0.98f, 0.98f));
            AttachLoc(sldClose.GetComponentInChildren<Text>(), "sld.close");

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

            Text irBadge = CreateUiText("IrModeBadge", irRoot.transform, font, "THERMAL IR CAM [FLIR IRONBOW]",
                18, FontStyle.Bold, new Color(1f, 0.72f, 0.25f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.91f), new Vector2(0.65f, 0.96f));
            AttachLoc(irBadge, "thermal.badge");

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
            Text labModalTitle = CreateUiText("LabModalTitle", labModal.transform, font, "SELECT EE LABORATORY SCENARIO [F1]",
                22, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));
            AttachLoc(labModalTitle, "lab.modal.title");

            Button btnSandbox = CreateUiButton("BtnSandbox", labModal.transform, font, "SANDBOX MODE — Free Substation Operation",
                new Color(0.20f, 0.34f, 0.48f, 1f), new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.82f));
            AttachLoc(btnSandbox.GetComponentInChildren<Text>(), "lab.sandbox.btn");
            Button btnLab1 = CreateUiButton("BtnLab1", labModal.transform, font, "LAB 1 — Safe N-1 Isolation & Grounding (TR-1)",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.68f));
            AttachLoc(btnLab1.GetComponentInChildren<Text>(), "lab.1.title");
            Button btnLab2 = CreateUiButton("BtnLab2", labModal.transform, font, "LAB 2 — Peak Voltage & Power Factor Regulation",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.44f), new Vector2(0.92f, 0.54f));
            AttachLoc(btnLab2.GetComponentInChildren<Text>(), "lab.2.title");
            Button btnLab3 = CreateUiButton("BtnLab3", labModal.transform, font, "LAB 3 — Thermal & Protection Fault Hunting",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.40f));
            AttachLoc(btnLab3.GetComponentInChildren<Text>(), "lab.3.title");
            Button btnLab4 = CreateUiButton("BtnLab4", labModal.transform, font, "LAB 4 — Parallel Operation & Synchrocheck (ANSI 25)",
                new Color(0.18f, 0.44f, 0.28f, 1f), new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.26f));
            AttachLoc(btnLab4.GetComponentInChildren<Text>(), "lab.4.title");
            Button btnLabClose = CreateUiButton("BtnCloseLabModal", labModal.transform, font, "CLOSE [F1 / Esc]",
                new Color(0.36f, 0.22f, 0.22f, 1f), new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.12f));
            AttachLoc(btnLabClose.GetComponentInChildren<Text>(), "lab.modal.close");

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
                new Vector2(0.32f, 0.09f), new Vector2(0.68f, 0.91f));
            Text pauseTitle = CreateUiText("PauseTitle", pauseRoot.transform, font, "PAUSED — SETTINGS & SESSION",
                22, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f));
            AttachLoc(pauseTitle, "pause.title");

            Button pauseResume = CreateUiButton("BtnPauseResume", pauseRoot.transform, font, "RESUME [Esc]",
                new Color(0.16f, 0.50f, 0.28f, 1f), new Vector2(0.12f, 0.78f), new Vector2(0.88f, 0.86f));
            AttachLoc(pauseResume.GetComponentInChildren<Text>(), "pause.btn.resume");

            Text sensLbl = CreateUiText("SensLabel", pauseRoot.transform, font, "Mouse Sensitivity",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.70f), new Vector2(0.68f, 0.75f));
            AttachLoc(sensLbl, "pause.label.sens");
            Text sensValTxt = CreateUiText("SensValue", pauseRoot.transform, font, "0.15",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.70f), new Vector2(0.88f, 0.75f));
            Slider sensSlider = CreateUiSlider("SensSlider", pauseRoot.transform, new Vector2(0.12f, 0.655f), new Vector2(0.88f, 0.695f));

            Text volLbl = CreateUiText("VolLabel", pauseRoot.transform, font, "Master Volume",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.585f), new Vector2(0.68f, 0.635f));
            AttachLoc(volLbl, "pause.label.vol");
            Text volValTxt = CreateUiText("VolValue", pauseRoot.transform, font, "85%",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.585f), new Vector2(0.88f, 0.635f));
            Slider volSlider = CreateUiSlider("VolSlider", pauseRoot.transform, new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.58f));

            Text voiceLbl = CreateUiText("VoiceLabel", pauseRoot.transform, font, "Drone Voice",
                14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.12f, 0.47f), new Vector2(0.68f, 0.52f));
            AttachLoc(voiceLbl, "pause.label.voice");
            Text voiceValTxt = CreateUiText("VoiceValue", pauseRoot.transform, font, "90%",
                14, FontStyle.Bold, new Color(0.55f, 0.90f, 1f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.70f, 0.47f), new Vector2(0.88f, 0.52f));
            Slider voiceSlider = CreateUiSlider("DroneVoiceSlider", pauseRoot.transform, new Vector2(0.12f, 0.425f), new Vector2(0.88f, 0.465f));

            Button pauseLang = CreateUiButton("BtnPauseLanguage", pauseRoot.transform, font, "Language: English (Switch to PT-BR)",
                new Color(0.18f, 0.38f, 0.46f, 1f), new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.395f));
            Text pauseLangTxt = pauseLang.GetComponentInChildren<Text>();

            Button pauseReset = CreateUiButton("BtnPauseReset", pauseRoot.transform, font, "RESET STATION",
                new Color(0.22f, 0.36f, 0.52f, 1f), new Vector2(0.12f, 0.225f), new Vector2(0.88f, 0.30f));
            AttachLoc(pauseReset.GetComponentInChildren<Text>(), "pause.btn.reset");
            Button pauseMainMenu = CreateUiButton("BtnPauseMainMenu", pauseRoot.transform, font, "RETURN TO MAIN MENU",
                new Color(0.28f, 0.30f, 0.42f, 1f), new Vector2(0.12f, 0.13f), new Vector2(0.88f, 0.205f));
            AttachLoc(pauseMainMenu.GetComponentInChildren<Text>(), "pause.btn.menu");
            Button pauseQuit = CreateUiButton("BtnPauseQuit", pauseRoot.transform, font, "QUIT",
                new Color(0.50f, 0.18f, 0.18f, 1f), new Vector2(0.12f, 0.035f), new Vector2(0.88f, 0.11f));
            AttachLoc(pauseQuit.GetComponentInChildren<Text>(), "pause.btn.quit");

            PauseMenuUI pauseMenu = canvasGo.AddComponent<PauseMenuUI>();
            pauseMenu.Configure(controller, fps, focusCam, interactor, toolManager,
                tabletSld, npModal, labHud, frModal,
                pauseRoot, pauseResume, sensSlider, sensValTxt, volSlider, volValTxt,
                pauseReset, pauseMainMenu, pauseQuit,
                guideDrone != null ? guideDrone.GetComponent<GuideDroneVoicePlayer>() : null,
                voiceSlider, voiceValTxt, pauseLang, pauseLangTxt);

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

            // Post ends cleanly behind the sign plate so it never clips or Z-fights with lettering
            CreateCylinder("Post", signRoot.transform, new Vector3(0f, 0.875f, 0f), new Vector3(0.09f, 0.875f, 0.09f), steelMat);
            CreateBox("BackingPlate", signRoot.transform, new Vector3(0f, 1.75f, -0.075f), new Vector3(1.55f, 0.85f, 0.06f), steelMat);

            GameObject canvasGo = new GameObject("SignCanvas");
            canvasGo.transform.SetParent(signRoot.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.75f, -0.11f);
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

        private static void CreateExteriorWallSign(
            Transform parent, string name, string label, Vector3 localPos, Quaternion localRot, MaterialSet mats, Font font)
        {
            GameObject sign = new GameObject(name);
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = localPos;
            sign.transform.localRotation = localRot;

            StripCollider(CreateBox("SignBackplate", sign.transform, Vector3.zero, new Vector3(2.30f, 0.34f, 0.04f), mats.CabinetDark));

            GameObject canvasGo = new GameObject("SignCanvas");
            canvasGo.transform.SetParent(sign.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.025f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.0028f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(780f, 110f);

            Text txt = CreateUiText("SignText", canvasGo.transform, font, label,
                34, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));
            txt.raycastTarget = false;
            AttachLoc(txt, "world.control_house_ext");
        }

        private static void AttachLoc(Text text, string key)
        {
            if (text == null || string.IsNullOrEmpty(key)) return;
            LocalizedText loc = text.gameObject.AddComponent<LocalizedText>();
            loc.Configure(text, key, text.text);
        }

        private static void CreateWorldLabel(Transform parent, string text, Vector3 localPos, Font font, float boxWidth = 280f, string locKey = null)
        {
            GameObject labelGo = new GameObject("WorldLabel");
            labelGo.transform.SetParent(parent, false);
            labelGo.transform.localPosition = localPos;
            labelGo.transform.localScale = Vector3.one * 0.0072f;

            Canvas c = labelGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = labelGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(boxWidth, 75f);

            CanvasGroup cg = labelGo.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            Image bg = labelGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.85f);
            bg.raycastTarget = false;

            Text t = CreateUiText("LabelText", labelGo.transform, font, text,
                21, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            t.raycastTarget = false;

            SmartWorldLabel smart = labelGo.AddComponent<SmartWorldLabel>();
            smart.Configure(c, cg, t, locKey, text);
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
                BatteryCell = CreateOrUpdateMaterial("M_BatteryCell", new Color(0.68f, 0.78f, 0.84f, 1f), 0.08f, 0.78f),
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
                OilPitGravel = CreateOrUpdateMaterial("M_OilPitGravel", new Color(0.24f, 0.24f, 0.26f, 1f), 0f, 0.14f, null, gravelTex, new Vector2(4f, 4f), gravelNorm, 1.15f),
                ConcreteLight = CreateOrUpdateMaterial("M_ConcreteLight", new Color(0.80f, 0.81f, 0.80f, 1f), 0f, 0.24f, null, concreteTex, new Vector2(2f, 2f), concreteNorm, 0.65f),
                OuterEarth = CreateOrUpdateMaterial("M_OuterEarth", new Color(0.36f, 0.37f, 0.27f, 1f), 0f, 0.10f, null, gravelTex, new Vector2(36f, 36f), gravelNorm, 0.65f),
                WarmBulkheadLight = CreateOrUpdateMaterial("M_WarmBulkheadLight", new Color(1.0f, 0.90f, 0.68f, 1f), 0f, 0.7f, new Color(1.0f, 0.86f, 0.56f, 1f) * 1.9f),
                PortalGalvSteel = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Mat_BUS13_GalvSteel.mat")
                    ?? CreateOrUpdateMaterial("M_PortalGalvSteel", new Color(0.79f, 0.80f, 0.81f, 1f), 0.55f, 0.58f, null, steelTex, new Vector2(2f, 2f), steelNorm, 0.50f),
                ScadaScreen = CreateOrUpdateMaterial("M_ScadaScreen", new Color(0.05f, 0.14f, 0.22f, 1f), 0f, 0.85f, new Color(0.06f, 0.22f, 0.34f, 1f)),
                FireRed = CreateOrUpdateMaterial("M_FireRed", new Color(0.78f, 0.11f, 0.10f, 1f), 0.25f, 0.62f),
                ExitGreen = CreateOrUpdateMaterial("M_ExitGreen", new Color(0.08f, 0.78f, 0.24f, 1f), 0f, 0.70f, new Color(0.12f, 1.45f, 0.32f, 1f)),
                HotStickYellow = CreateOrUpdateMaterial("M_HotStickYellow", new Color(0.94f, 0.76f, 0.10f, 1f), 0.05f, 0.60f),
                LogbookPaper = CreateOrUpdateMaterial("M_LogbookPaper", new Color(0.90f, 0.87f, 0.78f, 1f), 0f, 0.15f)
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
