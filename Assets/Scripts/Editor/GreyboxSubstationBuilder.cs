using System.Collections.Generic;
using SELab.Player;
using SELab.UI;
using SELab.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SELab.Editor
{
    public static class GreyboxSubstationBuilder
    {
        private const string ScenePath = "Assets/Scenes/Substation_Slice1.unity";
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
            public Material XRay69kV;
            public Material XRay13kV;
            public Material XRayDeEnergized;
            public Material XRayGrounded;
            public Material LampInitial;
        }

        [MenuItem("Tools/SE-Lab/Build Slice 1 Greybox")]
        public static void BuildSlice1Greybox()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Materials");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MaterialSet mats = CreateOrLoadMaterials();
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                          ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            SetupLighting();

            GameObject managersGo = new GameObject("SubstationManagers");
            SubstationController substationController = managersGo.AddComponent<SubstationController>();
            SubstationAudio substationAudio = managersGo.AddComponent<SubstationAudio>();
            ArcFlashEffect arcFlashEffect = managersGo.AddComponent<ArcFlashEffect>();

            GameObject playerGo = BuildPlayer(out Camera mainCamera, out FirstPersonController fps,
                out FocusCameraController focusCam, out ToolManager toolManager, out PlayerInteractor interactor);

            substationAudio.Configure(substationController, interactor);
            arcFlashEffect.Configure(substationController);

            GameObject yardRoot = new GameObject("SubstationYard");
            BuildEnvironment(yardRoot.transform, mats);

            BuildIncomingGantry(yardRoot.transform, substationController, toolManager, mats, uiFont);
            BuildDisconnector89L1(yardRoot.transform, substationController, mats, uiFont);
            BuildBreaker52L1(yardRoot.transform, substationController, mats, uiFont);
            BuildEarthingSwitch89GHV(yardRoot.transform, substationController, toolManager, mats, uiFont);
            BuildTransformerTR1(yardRoot.transform, substationController, toolManager, mats, uiFont);
            BuildBreaker52T1(yardRoot.transform, substationController, mats, uiFont);
            BuildBusA13kV(yardRoot.transform, substationController, toolManager, mats, uiFont);
            BuildBreaker52F1(yardRoot.transform, substationController, mats, uiFont);
            BuildOutgoingGantry(yardRoot.transform, substationController, toolManager, mats, uiFont);
            BuildConductorRuns(yardRoot.transform, substationController, toolManager, mats);

            BuildControlHouse(yardRoot.transform, substationController, focusCam, mainCamera, mats, uiFont);
            BuildScreenUI(substationController, fps, focusCam, toolManager, interactor, uiFont);
            BuildEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[SE-Lab] Slice 1 Greybox scene built and saved to '{ScenePath}'. Press Play to explore!");
        }

        private static void SetupLighting()
        {
            GameObject sunGo = new GameObject("Directional Light");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.90f, 1f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.42f, 1f);
        }

        private static GameObject BuildPlayer(
            out Camera mainCamera,
            out FirstPersonController fps,
            out FocusCameraController focusCam,
            out ToolManager toolManager,
            out PlayerInteractor interactor)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.05f, -4.5f);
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
            mainCamera.farClipPlane = 250f;
            mainCamera.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();

            fps = playerGo.AddComponent<FirstPersonController>();
            fps.Configure(pivotGo.transform);

            toolManager = playerGo.AddComponent<ToolManager>();
            focusCam = playerGo.AddComponent<FocusCameraController>();
            focusCam.Configure(mainCamera, pivotGo.transform, fps);

            interactor = playerGo.AddComponent<PlayerInteractor>();
            interactor.Configure(mainCamera, toolManager, focusCam);

            return playerGo;
        }

        private static void BuildEnvironment(Transform parent, MaterialSet mats)
        {
            GameObject env = new GameObject("Environment");
            env.transform.SetParent(parent, false);

            CreateBox("GravelYardPad", env.transform, new Vector3(0f, -0.1f, -2f), new Vector3(48f, 0.2f, 36f), mats.Gravel);

            // Concrete pathway from Control House door to yard
            CreateBox("Walkway_Concrete", env.transform, new Vector3(-3.8f, 0.01f, -4.5f), new Vector3(2.2f, 0.04f, 6.5f), mats.Concrete);

            // Perimeter fence
            float halfW = 23.5f;
            float minZ = -19.5f;
            float maxZ = 15.5f;
            float centerZ = (minZ + maxZ) * 0.5f;
            float depth = maxZ - minZ;

            CreateBox("Fence_North", env.transform, new Vector3(0f, 1.1f, maxZ), new Vector3(47f, 2.2f, 0.12f), mats.Steel);
            CreateBox("Fence_South", env.transform, new Vector3(0f, 1.1f, minZ), new Vector3(47f, 2.2f, 0.12f), mats.Steel);
            CreateBox("Fence_West", env.transform, new Vector3(-halfW, 1.1f, centerZ), new Vector3(0.12f, 2.2f, depth), mats.Steel);
            CreateBox("Fence_East", env.transform, new Vector3(halfW, 1.1f, centerZ), new Vector3(0.12f, 2.2f, depth), mats.Steel);
        }

        private static void BuildIncomingGantry(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Gantry_SRC_69KV");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-16f, 0f, 2f);

            CreateBox("Pad", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.6f, 0.2f, 5.2f), mats.Concrete);
            CreateBox("Leg_A", root.transform, new Vector3(0f, 2.6f, -2.1f), new Vector3(0.35f, 5.2f, 0.35f), mats.Steel);
            CreateBox("Leg_C", root.transform, new Vector3(0f, 2.6f, 2.1f), new Vector3(0.35f, 5.2f, 0.35f), mats.Steel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 5.0f, 0f), new Vector3(0.4f, 0.35f, 4.8f), mats.Steel);

            // Reachable voltage-test drop stub for SRC_69KV
            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.4f;
                busRenderers.Add(CreateCylinder($"Insulator_{p}", root.transform, new Vector3(0f, 4.4f, z), new Vector3(0.22f, 0.45f, 0.22f), mats.Porcelain).GetComponent<Renderer>());
            }

            Renderer dropStub = CreateCylinder("SRC_TestStub", root.transform, new Vector3(1.0f, 2.9f, -1.4f), new Vector3(0.08f, 1.0f, 0.08f), mats.Aluminum).GetComponent<Renderer>();
            busRenderers.Add(dropStub);

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, "SRC_69KV", busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, "SRC_69KV\n69 kV GRID INCOMER", new Vector3(0f, 5.8f, 0f), font);
        }

        private static void BuildDisconnector89L1(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Switch_89-L1");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-11f, 0f, 2f);

            List<Renderer> highlights = new List<Renderer>();
            List<Transform> blades = new List<Transform>();

            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 4.8f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("SupportFrame", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.6f, 2.2f, 4.2f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("MechBox", root.transform, new Vector3(0f, 1.1f, -2.25f), new Vector3(0.45f, 0.65f, 0.35f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 1.55f, -2.25f), 0.18f, mats.LampInitial).GetComponent<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.4f;
                CreateCylinder($"PostLeft_{p}", root.transform, new Vector3(-0.6f, 2.85f, z), new Vector3(0.18f, 0.45f, 0.18f), mats.Porcelain);
                CreateCylinder($"PostRight_{p}", root.transform, new Vector3(0.6f, 2.85f, z), new Vector3(0.18f, 0.45f, 0.18f), mats.Porcelain);

                GameObject pivot = new GameObject($"BladePivot_{p}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(-0.6f, 3.35f, z);

                Renderer bladeR = CreateBox($"Blade_{p}", pivot.transform, new Vector3(0.6f, 0f, 0f), new Vector3(1.25f, 0.08f, 0.1f), mats.Copper).GetComponent<Renderer>();
                highlights.Add(bladeR);
                blades.Add(pivot.transform);
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "89-L1", "NODE_HV_LINE", blades.ToArray(),
                Vector3.zero, new Vector3(0f, 0f, 65f),
                null, Vector3.zero, Vector3.zero, lamp, highlights.ToArray());

            CreateWorldLabel(root.transform, "89-L1\n69 kV DISCONNECTOR", new Vector3(0f, 4.4f, 0f), font);
        }

        private static void BuildBreaker52L1(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Breaker_52-L1");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-6f, 0f, 2f);

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 4.8f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("SF6Tank", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.4f, 1.6f, 4.2f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("ControlCabinet", root.transform, new Vector3(0f, 1.2f, -2.25f), new Vector3(0.65f, 1.1f, 0.45f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 1.95f, -2.25f), 0.20f, mats.LampInitial).GetComponent<Renderer>();
            Transform indicator = CreateBox("MechFlag", root.transform, new Vector3(0.22f, 1.2f, -2.5f), new Vector3(0.14f, 0.3f, 0.06f), mats.Copper).transform;

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.4f;
                highlights.Add(CreateCylinder($"PoleLeft_{p}", root.transform, new Vector3(-0.35f, 2.75f, z), new Vector3(0.22f, 0.7f, 0.22f), mats.Porcelain).GetComponent<Renderer>());
                highlights.Add(CreateCylinder($"PoleRight_{p}", root.transform, new Vector3(0.35f, 2.75f, z), new Vector3(0.22f, 0.7f, 0.22f), mats.Porcelain).GetComponent<Renderer>());
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "52-L1", "NODE_TR1_HV", new Transform[0],
                Vector3.zero, Vector3.zero,
                indicator, new Vector3(0.22f, 1.35f, -2.5f), new Vector3(0.22f, 0.95f, -2.5f),
                lamp, highlights.ToArray());

            CreateWorldLabel(root.transform, "52-L1\n69 kV SF6 BREAKER", new Vector3(0f, 4.3f, 0f), font);
        }

        private static void BuildEarthingSwitch89GHV(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("EarthingSwitch_89G-HV");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-2.5f, 0f, 2f);

            List<Renderer> highlights = new List<Renderer>();
            List<Transform> blades = new List<Transform>();
            List<Renderer> gndRenderers = new List<Renderer>();

            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 0.2f, 4.6f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("Frame", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.9f, 1.9f, 4.0f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("MechBox", root.transform, new Vector3(0f, 1.1f, -2.15f), new Vector3(0.45f, 0.6f, 0.35f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 1.55f, -2.15f), 0.18f, mats.LampInitial).GetComponent<Renderer>();

            // Earth ground riser bar (always GND)
            GameObject gndBarGo = new GameObject("GND_Riser");
            gndBarGo.transform.SetParent(root.transform, false);
            gndRenderers.Add(CreateBox("EarthBus", gndBarGo.transform, new Vector3(-0.35f, 2.2f, 0f), new Vector3(0.12f, 0.12f, 3.6f), mats.GroundGreen).GetComponent<Renderer>());
            gndRenderers.Add(CreateBox("EarthDowncomer", gndBarGo.transform, new Vector3(-0.35f, 1.1f, -1.7f), new Vector3(0.10f, 2.2f, 0.10f), mats.GroundGreen).GetComponent<Renderer>());

            ConductorBus3D gndBus = gndBarGo.AddComponent<ConductorBus3D>();
            gndBus.Configure(controller, toolManager, "GND", gndRenderers.ToArray(),
                mats.GroundGreen, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.4f;
                GameObject pivot = new GameObject($"EarthBladePivot_{p}");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(-0.35f, 2.25f, z);

                Renderer bladeR = CreateBox($"EarthBlade_{p}", pivot.transform, new Vector3(0.35f, 0.65f, 0f), new Vector3(0.10f, 1.3f, 0.10f), mats.GroundGreen).GetComponent<Renderer>();
                highlights.Add(bladeR);
                blades.Add(pivot.transform);
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, "89G-HV", "NODE_TR1_HV", blades.ToArray(),
                Vector3.zero, new Vector3(0f, 0f, 70f),
                null, Vector3.zero, Vector3.zero, lamp, highlights.ToArray());

            CreateWorldLabel(root.transform, "89G-HV\n69 kV EARTH SWITCH", new Vector3(0f, 4.2f, 0f), font);
        }

        private static void BuildTransformerTR1(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Transformer_TR-1");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(2.5f, 0f, 2f);

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(4.2f, 0.24f, 5.2f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("MainTank", root.transform, new Vector3(0f, 1.55f, 0f), new Vector3(2.6f, 2.6f, 3.8f), mats.TransformerTank).GetComponent<Renderer>());
            highlights.Add(CreateCylinder("Conservator", root.transform, new Vector3(-0.5f, 3.25f, 0f), new Vector3(0.55f, 1.5f, 0.55f), mats.TransformerTank, Quaternion.Euler(90f, 0f, 0f)).GetComponent<Renderer>());

            // Radiator fin banks
            highlights.Add(CreateBox("Radiator_Front", root.transform, new Vector3(0f, 1.5f, -2.15f), new Vector3(1.8f, 2.0f, 0.45f), mats.Steel).GetComponent<Renderer>());
            highlights.Add(CreateBox("Radiator_Back", root.transform, new Vector3(0f, 1.5f, 2.15f), new Vector3(1.8f, 2.0f, 0.45f), mats.Steel).GetComponent<Renderer>());

            // HV bushings (West side -> NODE_TR1_HV)
            GameObject hvBushingsGo = new GameObject("TR1_HV_Bushings");
            hvBushingsGo.transform.SetParent(root.transform, false);
            List<Renderer> hvRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.15f;
                CreateCylinder($"HV_Porcelain_{p}", hvBushingsGo.transform, new Vector3(-1.0f, 3.25f, z), new Vector3(0.24f, 0.55f, 0.24f), mats.Porcelain);
                hvRenderers.Add(CreateCylinder($"HV_Terminal_{p}", hvBushingsGo.transform, new Vector3(-1.0f, 3.85f, z), new Vector3(0.10f, 0.18f, 0.10f), mats.Aluminum).GetComponent<Renderer>());
            }
            ConductorBus3D hvBus = hvBushingsGo.AddComponent<ConductorBus3D>();
            hvBus.Configure(controller, toolManager, "NODE_TR1_HV", hvRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            // LV bushings (East side -> NODE_TR1_LV)
            GameObject lvBushingsGo = new GameObject("TR1_LV_Bushings");
            lvBushingsGo.transform.SetParent(root.transform, false);
            List<Renderer> lvRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.0f;
                CreateCylinder($"LV_Porcelain_{p}", lvBushingsGo.transform, new Vector3(1.0f, 3.05f, z), new Vector3(0.20f, 0.35f, 0.20f), mats.Porcelain);
                lvRenderers.Add(CreateCylinder($"LV_Terminal_{p}", lvBushingsGo.transform, new Vector3(1.0f, 3.45f, z), new Vector3(0.10f, 0.15f, 0.10f), mats.Aluminum).GetComponent<Renderer>());
            }
            ConductorBus3D lvBus = lvBushingsGo.AddComponent<ConductorBus3D>();
            lvBus.Configure(controller, toolManager, "NODE_TR1_LV", lvRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            AudioSource humSource = root.AddComponent<AudioSource>();
            Transformer3D xfmr3D = root.AddComponent<Transformer3D>();
            xfmr3D.Configure(controller, "TR-1", "NODE_TR1_HV", highlights.ToArray(), humSource);

            CreateWorldLabel(root.transform, "TR-1\n10 MVA  69 / 13.8 kV  OLTC", new Vector3(0f, 4.6f, 0f), font);
        }

        private static void BuildBreaker52T1(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            BuildLvBreakerBay(parent, controller, mats, font, "52-T1", "13.8 kV XFMR BREAKER", "BUS_A_13KV", new Vector3(7.5f, 0f, 2f));
        }

        private static void BuildBusA13kV(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Bus_BUS_A_13KV");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(11.0f, 0f, 2f);

            CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.8f, 0.2f, 5.0f), mats.Concrete);
            CreateBox("BusFrame", root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 2.2f, 4.2f), mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.15f;
                CreateCylinder($"PostInsulator_{p}", root.transform, new Vector3(0f, 2.55f, z), new Vector3(0.18f, 0.3f, 0.18f), mats.Porcelain);
                busRenderers.Add(CreateBox($"Busbar_{p}", root.transform, new Vector3(0f, 2.95f, z), new Vector3(1.6f, 0.10f, 0.10f), mats.Aluminum).GetComponent<Renderer>());
            }

            // Reachable test drop stub
            busRenderers.Add(CreateCylinder("BusA_TestStub", root.transform, new Vector3(0f, 2.0f, -1.9f), new Vector3(0.08f, 0.9f, 0.08f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, "BUS_A_13KV", busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, "BUS_A_13KV\n13.8 kV MAIN BUS A", new Vector3(0f, 4.1f, 0f), font);
        }

        private static void BuildBreaker52F1(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font)
        {
            BuildLvBreakerBay(parent, controller, mats, font, "52-F1", "13.8 kV FEEDER 1 BREAKER", "NODE_F1_LOAD", new Vector3(14.5f, 0f, 2f));
        }

        private static void BuildOutgoingGantry(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats,
            Font font)
        {
            GameObject root = new GameObject("Gantry_NODE_F1_LOAD");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(18.5f, 0f, 2f);

            CreateBox("Pad", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(1.6f, 0.2f, 4.8f), mats.Concrete);
            CreateBox("Leg_A", root.transform, new Vector3(0f, 2.3f, -1.9f), new Vector3(0.30f, 4.6f, 0.30f), mats.Steel);
            CreateBox("Leg_C", root.transform, new Vector3(0f, 2.3f, 1.9f), new Vector3(0.30f, 4.6f, 0.30f), mats.Steel);
            CreateBox("Crossbeam", root.transform, new Vector3(0f, 4.4f, 0f), new Vector3(0.35f, 0.30f, 4.4f), mats.Steel);

            List<Renderer> busRenderers = new List<Renderer>();
            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.15f;
                busRenderers.Add(CreateCylinder($"Insulator_{p}", root.transform, new Vector3(0f, 3.85f, z), new Vector3(0.18f, 0.35f, 0.18f), mats.Porcelain).GetComponent<Renderer>());
            }
            busRenderers.Add(CreateCylinder("F1_TestStub", root.transform, new Vector3(-0.8f, 2.4f, -1.15f), new Vector3(0.08f, 0.9f, 0.08f), mats.Aluminum).GetComponent<Renderer>());

            ConductorBus3D bus = root.AddComponent<ConductorBus3D>();
            bus.Configure(controller, toolManager, "NODE_F1_LOAD", busRenderers.ToArray(),
                mats.Aluminum, mats.XRay69kV, mats.XRay13kV, mats.XRayDeEnergized, mats.XRayGrounded);

            CreateWorldLabel(root.transform, "NODE_F1_LOAD\n4.5 MW URBAN FEEDER", new Vector3(0f, 5.2f, 0f), font);
        }

        private static void BuildLvBreakerBay(
            Transform parent,
            SubstationController controller,
            MaterialSet mats,
            Font font,
            string deviceId,
            string subtitle,
            string testNodeId,
            Vector3 worldPos)
        {
            GameObject root = new GameObject($"Breaker_{deviceId}");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            List<Renderer> highlights = new List<Renderer>();
            highlights.Add(CreateBox("Foundation", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(2.0f, 0.2f, 4.4f), mats.Concrete).GetComponent<Renderer>());
            highlights.Add(CreateBox("Cabinet", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.4f, 2.1f, 3.4f), mats.CabinetDark).GetComponent<Renderer>());

            Renderer lamp = CreateSphere("StatusLamp", root.transform, new Vector3(0f, 2.45f, -1.65f), 0.18f, mats.LampInitial).GetComponent<Renderer>();
            Transform indicator = CreateBox("MechFlag", root.transform, new Vector3(0.25f, 1.4f, -1.75f), new Vector3(0.14f, 0.28f, 0.06f), mats.Copper).transform;

            for (int p = -1; p <= 1; p++)
            {
                float z = p * 1.15f;
                highlights.Add(CreateCylinder($"Bushing_{p}", root.transform, new Vector3(0f, 2.55f, z), new Vector3(0.18f, 0.35f, 0.18f), mats.Porcelain).GetComponent<Renderer>());
            }

            SwitchEquipment3D sw = root.AddComponent<SwitchEquipment3D>();
            sw.Configure(controller, deviceId, testNodeId, new Transform[0],
                Vector3.zero, Vector3.zero,
                indicator, new Vector3(0.25f, 1.55f, -1.75f), new Vector3(0.25f, 1.15f, -1.75f),
                lamp, highlights.ToArray());

            CreateWorldLabel(root.transform, $"{deviceId}\n{subtitle}", new Vector3(0f, 3.8f, 0f), font);
        }

        private static void BuildConductorRuns(
            Transform parent,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats)
        {
            GameObject runsRoot = new GameObject("Conductors");
            runsRoot.transform.SetParent(parent, false);

            // SRC_69KV: Gantry (-16) -> 89-L1 (-11.6)
            CreateThreePhaseRun(runsRoot.transform, "Run_SRC_69KV", "SRC_69KV", -16f, -11.6f, 3.55f, 1.4f, 2f, true, controller, toolManager, mats);

            // NODE_HV_LINE: 89-L1 (-10.4) -> 52-L1 (-6.35)
            CreateThreePhaseRun(runsRoot.transform, "Run_NODE_HV_LINE", "NODE_HV_LINE", -10.4f, -6.35f, 3.45f, 1.4f, 2f, true, controller, toolManager, mats);

            // NODE_TR1_HV: 52-L1 (-5.65) -> 89G-HV (-2.5) -> TR-1 HV (+1.5)
            CreateThreePhaseRun(runsRoot.transform, "Run_NODE_TR1_HV", "NODE_TR1_HV", -5.65f, 1.5f, 3.65f, 1.25f, 2f, true, controller, toolManager, mats);

            // NODE_TR1_LV: TR-1 LV (+3.5) -> 52-T1 (+7.5)
            CreateThreePhaseRun(runsRoot.transform, "Run_NODE_TR1_LV", "NODE_TR1_LV", 3.5f, 7.5f, 3.20f, 1.15f, 2f, true, controller, toolManager, mats);

            // BUS_A_13KV: 52-T1 (+7.5) -> BUS_A (+11.0) -> 52-F1 (+14.5)
            CreateThreePhaseRun(runsRoot.transform, "Run_BUS_A_13KV", "BUS_A_13KV", 7.5f, 14.5f, 2.95f, 1.15f, 2f, false, controller, toolManager, mats);

            // NODE_F1_LOAD: 52-F1 (+14.5) -> Gantry (+18.5)
            CreateThreePhaseRun(runsRoot.transform, "Run_NODE_F1_LOAD", "NODE_F1_LOAD", 14.5f, 18.5f, 3.20f, 1.15f, 2f, false, controller, toolManager, mats);
        }

        private static void CreateThreePhaseRun(
            Transform parent,
            string name,
            string nodeId,
            float startX,
            float endX,
            float heightY,
            float phaseSpacing,
            float centerZ,
            bool addTestDropStub,
            SubstationController controller,
            ToolManager toolManager,
            MaterialSet mats)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            float midX = (startX + endX) * 0.5f;
            float length = Mathf.Abs(endX - startX);
            List<Renderer> renderers = new List<Renderer>();

            for (int p = -1; p <= 1; p++)
            {
                float z = centerZ + (p * phaseSpacing);
                Renderer r = CreateCylinder($"Phase_{p}", go.transform, new Vector3(midX, heightY, z),
                    new Vector3(0.08f, length * 0.5f, 0.08f), mats.Aluminum, Quaternion.Euler(0f, 0f, 90f)).GetComponent<Renderer>();
                renderers.Add(r);
            }

            if (addTestDropStub)
            {
                float stubZ = centerZ - phaseSpacing;
                Renderer stub = CreateCylinder("VoltageTestDrop", go.transform, new Vector3(midX, heightY - 0.85f, stubZ),
                    new Vector3(0.06f, 0.85f, 0.06f), mats.Aluminum).GetComponent<Renderer>();
                renderers.Add(stub);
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

            // Floor & roof: X in [-5, +5], Z in [-13.5, -7.5]
            CreateBox("Floor", house.transform, new Vector3(0f, 0.05f, -10.5f), new Vector3(10.2f, 0.1f, 6.2f), mats.Concrete);
            CreateBox("Roof", house.transform, new Vector3(0f, 3.65f, -10.5f), new Vector3(10.4f, 0.25f, 6.4f), mats.Concrete);

            // South, West, East walls
            CreateBox("Wall_South", house.transform, new Vector3(0f, 1.85f, -13.5f), new Vector3(10f, 3.5f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_West", house.transform, new Vector3(-5f, 1.85f, -10.5f), new Vector3(0.2f, 3.5f, 6f), mats.ControlHouseWall);
            CreateBox("Wall_East", house.transform, new Vector3(5f, 1.85f, -10.5f), new Vector3(0.2f, 3.5f, 6f), mats.ControlHouseWall);

            // North wall (yard-facing at Z = -7.5) with doorway on West [-4.8, -3.2] and glass window [-2.4, +4.2]
            CreateBox("Wall_North_DoorLintel", house.transform, new Vector3(-4.0f, 3.05f, -7.5f), new Vector3(2.0f, 1.1f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_Pillar", house.transform, new Vector3(-2.7f, 1.85f, -7.5f), new Vector3(0.6f, 3.5f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_WindowSill", house.transform, new Vector3(0.9f, 0.72f, -7.5f), new Vector3(6.6f, 1.45f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_WindowHeader", house.transform, new Vector3(0.9f, 3.30f, -7.5f), new Vector3(6.6f, 0.6f, 0.2f), mats.ControlHouseWall);
            CreateBox("Wall_North_EastPier", house.transform, new Vector3(4.6f, 1.85f, -7.5f), new Vector3(0.8f, 3.5f, 0.2f), mats.ControlHouseWall);
            CreateBox("ObservationWindow_Glass", house.transform, new Vector3(0.9f, 2.22f, -7.5f), new Vector3(6.6f, 1.55f, 0.05f), mats.Glass);

            // Interior ceiling light
            GameObject lightGo = new GameObject("ControlHouse_Light");
            lightGo.transform.SetParent(house.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.2f, -10.5f);
            Light interiorLight = lightGo.AddComponent<Light>();
            interiorLight.type = LightType.Point;
            interiorLight.intensity = 4.5f;
            interiorLight.range = 14f;
            interiorLight.color = new Color(1f, 0.98f, 0.92f, 1f);

            CreateWorldLabel(house.transform, "CONTROL HOUSE", new Vector3(-3.8f, 3.3f, -7.3f), font);

            BuildControlPanel(house.transform, controller, focusCam, mainCamera, mats, font);
        }

        private static void BuildControlPanel(
            Transform parent,
            SubstationController controller,
            FocusCameraController focusCam,
            Camera mainCamera,
            MaterialSet mats,
            Font font)
        {
            GameObject panelGo = new GameObject("ControlPanel_3D");
            panelGo.transform.SetParent(parent, false);
            panelGo.transform.position = new Vector3(0.8f, 0f, -8.5f);

            Renderer deskR = CreateBox("DeskBase", panelGo.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.8f, 0.96f, 0.85f), mats.CabinetDark).GetComponent<Renderer>();
            Renderer consoleR = CreateBox("ConsoleFace", panelGo.transform, new Vector3(0f, 1.45f, -0.05f), new Vector3(2.64f, 0.98f, 0.16f), mats.Steel).GetComponent<Renderer>();

            // Focus anchor looking North at the panel and out the observation window
            GameObject focusAnchorGo = new GameObject("FocusAnchor");
            focusAnchorGo.transform.SetParent(panelGo.transform, false);
            focusAnchorGo.transform.localPosition = new Vector3(0f, 1.48f, -1.75f);
            focusAnchorGo.transform.localRotation = Quaternion.Euler(1f, 0f, 0f);

            // World-Space Canvas facing South (-Z) toward the player
            GameObject canvasGo = new GameObject("ControlPanelCanvas");
            canvasGo.transform.SetParent(panelGo.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.45f, -0.14f);
            canvasGo.transform.localRotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * 0.0024f;

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = mainCamera;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(1040f, 380f);

            Image bg = canvasGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.15f, 0.98f);

            Text header = CreateUiText("Header", canvasGo.transform, font, "SE-LAB 69/13.8 kV — CONTROL & PROTECTION PANEL",
                21, FontStyle.Bold, new Color(0.95f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.87f), new Vector2(0.98f, 0.97f));
            header.raycastTarget = false;

            Text telemetry = CreateUiText("TelemetryText", canvasGo.transform, font, "Loading telemetry...",
                16, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.64f), new Vector2(0.97f, 0.85f));
            telemetry.lineSpacing = 1.15f;

            // 3 Breaker rows
            CreateBreakerRow(canvasGo.transform, font, "52-L1 (69 kV)",
                0.45f, 0.59f,
                out Image lampL1, out Text statL1, out Button closeL1, out Button tripL1);

            CreateBreakerRow(canvasGo.transform, font, "52-T1 (13.8 kV)",
                0.27f, 0.41f,
                out Image lampT1, out Text statT1, out Button closeT1, out Button tripT1);

            CreateBreakerRow(canvasGo.transform, font, "52-F1 (Feeder 1)",
                0.09f, 0.23f,
                out Image lampF1, out Text statF1, out Button closeF1, out Button tripF1);

            // Right-side OLTC + Interlocks column
            Text tapText = CreateUiText("OltcTapText", canvasGo.transform, font, "TAP: 0",
                18, FontStyle.Bold, new Color(0.60f, 0.90f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.62f, 0.45f), new Vector2(0.97f, 0.59f));

            Button tapDownBtn = CreateUiButton("BtnTapDown", canvasGo.transform, font, "OLTC TAP -",
                new Color(0.20f, 0.30f, 0.45f, 1f), new Vector2(0.62f, 0.27f), new Vector2(0.785f, 0.41f));

            Button tapUpBtn = CreateUiButton("BtnTapUp", canvasGo.transform, font, "OLTC TAP +",
                new Color(0.20f, 0.30f, 0.45f, 1f), new Vector2(0.805f, 0.27f), new Vector2(0.97f, 0.41f));

            Button interlocksBtn = CreateUiButton("BtnInterlocks", canvasGo.transform, font, "INTERLOCKS: ON (SAFE)",
                new Color(0.16f, 0.55f, 0.28f, 1f), new Vector2(0.62f, 0.09f), new Vector2(0.97f, 0.23f));
            Text interlocksTxt = interlocksBtn.GetComponentInChildren<Text>();
            Image interlocksImg = interlocksBtn.GetComponent<Image>();

            ControlPanel3D panel3D = panelGo.AddComponent<ControlPanel3D>();
            panel3D.Configure(
                controller, focusCam, focusAnchorGo.transform, canvas,
                new Renderer[] { deskR, consoleR },
                telemetry, tapText,
                lampL1, statL1, lampT1, statT1, lampF1, statF1,
                closeL1, tripL1, closeT1, tripT1, closeF1, tripF1,
                tapUpBtn, tapDownBtn, interlocksBtn, interlocksTxt, interlocksImg);
        }

        private static void CreateBreakerRow(
            Transform parent,
            Font font,
            string label,
            float yMin,
            float yMax,
            out Image lamp,
            out Text statusText,
            out Button closeBtn,
            out Button tripBtn)
        {
            Text nameTxt = CreateUiText($"Lbl_{label}", parent, font, label,
                16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.03f, yMin), new Vector2(0.22f, yMax));
            nameTxt.raycastTarget = false;

            GameObject lampGo = new GameObject($"Lamp_{label}");
            lampGo.transform.SetParent(parent, false);
            RectTransform lampRt = lampGo.AddComponent<RectTransform>();
            lampRt.anchorMin = new Vector2(0.23f, yMin + 0.03f);
            lampRt.anchorMax = new Vector2(0.26f, yMax - 0.03f);
            lampRt.offsetMin = Vector2.zero;
            lampRt.offsetMax = Vector2.zero;
            lamp = lampGo.AddComponent<Image>();
            lamp.color = Color.red;

            statusText = CreateUiText($"Stat_{label}", parent, font, "CLOSED",
                15, FontStyle.Bold, new Color(0.9f, 0.9f, 0.9f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.27f, yMin), new Vector2(0.37f, yMax));

            closeBtn = CreateUiButton($"Close_{label}", parent, font, "CLOSE",
                new Color(0.55f, 0.18f, 0.16f, 1f), new Vector2(0.38f, yMin), new Vector2(0.48f, yMax));

            tripBtn = CreateUiButton($"Trip_{label}", parent, font, "TRIP",
                new Color(0.16f, 0.45f, 0.24f, 1f), new Vector2(0.49f, yMin), new Vector2(0.59f, yMax));
        }

        private static void BuildScreenUI(
            SubstationController controller,
            FirstPersonController fps,
            FocusCameraController focusCam,
            ToolManager toolManager,
            PlayerInteractor interactor,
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

            // Crosshair
            GameObject crosshair = new GameObject("Crosshair");
            crosshair.transform.SetParent(canvasGo.transform, false);
            RectTransform chRt = crosshair.AddComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.5f, 0.5f);
            chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.sizeDelta = new Vector2(8f, 8f);
            Image chImg = crosshair.AddComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.raycastTarget = false;

            // Top-left status bar
            GameObject statusBgGo = CreatePanel("StatusBar", canvasGo.transform, new Color(0.06f, 0.08f, 0.11f, 0.78f),
                new Vector2(0.015f, 0.89f), new Vector2(0.56f, 0.985f));
            Text statusTxt = CreateUiText("StatusBarText", statusBgGo.transform, font, "SE-Lab 69/13.8 kV",
                16, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.92f));

            // Bottom-center prompt
            GameObject promptBox = CreatePanel("PromptBox", canvasGo.transform, new Color(0.06f, 0.08f, 0.11f, 0.82f),
                new Vector2(0.28f, 0.05f), new Vector2(0.72f, 0.11f));
            Text promptTxt = CreateUiText("PromptText", promptBox.transform, font, string.Empty,
                18, FontStyle.Bold, new Color(0.98f, 0.92f, 0.55f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));

            // Top-center toast banner
            GameObject toastBox = CreatePanel("ToastBanner", canvasGo.transform, new Color(0.65f, 0.25f, 0.08f, 0.92f),
                new Vector2(0.22f, 0.81f), new Vector2(0.78f, 0.88f));
            Image toastBg = toastBox.GetComponent<Image>();
            Text toastTxt = CreateUiText("ToastText", toastBox.transform, font, string.Empty,
                18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f));

            InteractionHUD hud = canvasGo.AddComponent<InteractionHUD>();
            hud.Configure(controller, interactor, toolManager, focusCam,
                crosshair, promptBox, promptTxt, statusTxt, toastBox, toastBg, toastTxt);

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
        }

        private static void BuildEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = esGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private static void CreateWorldLabel(Transform parent, string text, Vector3 localPos, Font font)
        {
            GameObject labelGo = new GameObject("WorldLabel");
            labelGo.transform.SetParent(parent, false);
            labelGo.transform.localPosition = localPos;
            labelGo.transform.localScale = Vector3.one * 0.012f;

            Canvas c = labelGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = labelGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 75f);

            Image bg = labelGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.85f);
            bg.raycastTarget = false;

            Text t = CreateUiText("LabelText", labelGo.transform, font, text,
                22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            t.raycastTarget = false;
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
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 scale,
            Material mat,
            Quaternion? localRot = null)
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
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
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
            string name,
            Transform parent,
            Font font,
            string label,
            Color bgColor,
            Vector2 anchorMin,
            Vector2 anchorMax)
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
                15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            txt.raycastTarget = false;

            return btn;
        }

        private static MaterialSet CreateOrLoadMaterials()
        {
            return new MaterialSet
            {
                Gravel = CreateOrUpdateMaterial("M_Gravel", new Color(0.32f, 0.31f, 0.29f, 1f), 0f, 0.15f),
                Concrete = CreateOrUpdateMaterial("M_Concrete", new Color(0.55f, 0.56f, 0.57f, 1f), 0f, 0.25f),
                Steel = CreateOrUpdateMaterial("M_Steel", new Color(0.45f, 0.49f, 0.53f, 1f), 0.7f, 0.5f),
                Porcelain = CreateOrUpdateMaterial("M_Porcelain", new Color(0.52f, 0.32f, 0.24f, 1f), 0.1f, 0.75f),
                Copper = CreateOrUpdateMaterial("M_Copper", new Color(0.82f, 0.48f, 0.25f, 1f), 0.85f, 0.65f),
                Aluminum = CreateOrUpdateMaterial("M_Aluminum", new Color(0.76f, 0.79f, 0.82f, 1f), 0.85f, 0.7f),
                TransformerTank = CreateOrUpdateMaterial("M_TransformerTank", new Color(0.24f, 0.34f, 0.28f, 1f), 0.3f, 0.45f),
                CabinetDark = CreateOrUpdateMaterial("M_CabinetDark", new Color(0.18f, 0.21f, 0.25f, 1f), 0.35f, 0.4f),
                ControlHouseWall = CreateOrUpdateMaterial("M_ControlHouseWall", new Color(0.74f, 0.73f, 0.70f, 1f), 0f, 0.2f),
                Glass = CreateGlassMaterial("M_Glass"),
                GroundGreen = CreateOrUpdateMaterial("M_GroundGreen", new Color(0.14f, 0.62f, 0.24f, 1f), 0.2f, 0.5f),
                XRay69kV = CreateOrUpdateMaterial("M_XRay_69kV", new Color(0.95f, 0.18f, 0.14f, 1f), 0f, 0.5f, new Color(0.55f, 0.08f, 0.06f, 1f)),
                XRay13kV = CreateOrUpdateMaterial("M_XRay_13kV", new Color(0.98f, 0.65f, 0.10f, 1f), 0f, 0.5f, new Color(0.55f, 0.32f, 0.04f, 1f)),
                XRayDeEnergized = CreateOrUpdateMaterial("M_XRay_DeEnergized", new Color(0.16f, 0.46f, 0.92f, 1f), 0f, 0.5f, new Color(0.05f, 0.18f, 0.45f, 1f)),
                XRayGrounded = CreateOrUpdateMaterial("M_XRay_Grounded", new Color(0.14f, 0.82f, 0.30f, 1f), 0f, 0.5f, new Color(0.05f, 0.42f, 0.12f, 1f)),
                LampInitial = CreateOrUpdateMaterial("M_StatusLamp", Color.red, 0f, 0.8f, Color.red)
            };
        }

        private static Material CreateOrUpdateMaterial(
            string assetName,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null)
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
