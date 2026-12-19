using SELab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SELab.Editor
{
    /// <summary>
    /// Builds Assets/Scenes/MainMenu.unity and registers MainMenu (0) + Substation_Slice2 (1)
    /// in EditorBuildSettings.scenes.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string SubstationScenePath = "Assets/Scenes/Substation_Slice2.unity";
        private const string MaterialsFolder = "Assets/Materials";

        [MenuItem("Tools/SE-Lab/Build All Scenes")]
        public static void BuildAllScenes()
        {
            GreyboxSubstationSlice2Builder.BuildSlice2Greybox();
            BuildMainMenuAndSetupBuild();
            Debug.Log("[SE-Lab] Built all scenes (MainMenu + Substation_Slice2) and configured EditorBuildSettings.");
        }

        [MenuItem("Tools/SE-Lab/Build Main Menu & Setup Build")]
        public static void BuildMainMenuAndSetupBuild()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                          ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            SetupLighting();

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 180f;
            cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-3.8f, 2.8f, -11.5f);
            camGo.transform.rotation = Quaternion.Euler(4f, 18f, 0f);

            BuildBackdropDiorama();
            BuildMenuUI(camGo.transform, uiFont);
            BuildEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            AssetDatabase.Refresh();

            RegisterBuildSettings();
            Debug.Log($"[SE-Lab] Main Menu saved to '{MainMenuScenePath}' and Build Settings updated.");
        }

        private static void RegisterBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(SubstationScenePath, true)
            };
        }

        private static void SetupLighting()
        {
            GameObject sunGo = new GameObject("Directional Light");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.94f, 0.85f, 1f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(35f, -42f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.60f, 0.74f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.45f, 0.48f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.25f, 0.23f, 1f);

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_DaylightSky.mat");
            if (skyMat != null)
            {
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.fogColor = new Color(0.70f, 0.78f, 0.86f, 1f);
        }

        private static void BuildBackdropDiorama()
        {
            Material gravel = LoadOrFallbackMat("M_Gravel", new Color(0.35f, 0.34f, 0.32f, 1f));
            Material concrete = LoadOrFallbackMat("M_Concrete", new Color(0.62f, 0.63f, 0.64f, 1f));
            Material steel = LoadOrFallbackMat("M_Steel", new Color(0.50f, 0.54f, 0.58f, 1f));
            Material tank = LoadOrFallbackMat("M_TransformerTank", new Color(0.24f, 0.34f, 0.28f, 1f));
            Material porcelain = LoadOrFallbackMat("M_Porcelain", new Color(0.52f, 0.32f, 0.24f, 1f));

            GameObject root = new GameObject("MenuBackdropDiorama");
            CreateBox("Ground", root.transform, new Vector3(4f, -0.1f, 4f), new Vector3(42f, 0.2f, 42f), gravel);
            CreateBox("Pad", root.transform, new Vector3(3.8f, 0.1f, 2.0f), new Vector3(5.0f, 0.2f, 4.0f), concrete);
            CreateBox("XfmrTank", root.transform, new Vector3(3.8f, 1.45f, 2.0f), new Vector3(3.2f, 2.4f, 2.4f), tank);
            CreateCylinder("Conservator", root.transform, new Vector3(3.8f, 3.15f, 2.5f), new Vector3(0.55f, 1.3f, 0.55f), tank, Quaternion.Euler(0f, 0f, 90f));

            for (int p = -1; p <= 1; p++)
            {
                float x = 3.8f + (p * 1.0f);
                CreateCylinder($"Bushing_{p}", root.transform, new Vector3(x, 3.15f, 1.2f), new Vector3(0.18f, 0.45f, 0.18f), porcelain);
            }

            CreateBox("GantryLegL", root.transform, new Vector3(1.6f, 2.6f, 7.5f), new Vector3(0.32f, 5.2f, 0.32f), steel);
            CreateBox("GantryLegR", root.transform, new Vector3(6.0f, 2.6f, 7.5f), new Vector3(0.32f, 5.2f, 0.32f), steel);
            CreateBox("GantryBeam", root.transform, new Vector3(3.8f, 5.0f, 7.5f), new Vector3(4.8f, 0.35f, 0.35f), steel);
        }

        private static void BuildMenuUI(Transform camTransform, Font font)
        {
            GameObject canvasGo = new GameObject("MainMenuCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject card = CreatePanel("MenuCard", canvasGo.transform, new Color(0.05f, 0.08f, 0.13f, 0.93f),
                new Vector2(0.05f, 0.10f), new Vector2(0.46f, 0.90f));
            CreatePanel("AccentBar", card.transform, new Color(0.95f, 0.78f, 0.16f, 1f),
                new Vector2(0.00f, 0.00f), new Vector2(0.018f, 1.00f));

            Text titleTxt = CreateUiText("Title", card.transform, font, "SE-Lab 69/13.8 kV",
                42, FontStyle.Bold, new Color(0.96f, 0.88f, 0.40f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.07f, 0.83f), new Vector2(0.95f, 0.94f));
            AttachLoc(titleTxt, "menu.title");
            Text subTxt = CreateUiText("Subtitle", card.transform, font, "Virtual Electrical Substation Laboratory\nDual-Transformer Switchyard • Protection • Diagnostics",
                17, FontStyle.Normal, new Color(0.76f, 0.88f, 0.96f, 1f), TextAnchor.UpperLeft,
                new Vector2(0.07f, 0.72f), new Vector2(0.95f, 0.83f));
            AttachLoc(subTxt, "menu.subtitle");

            // Main Buttons Panel
            GameObject mainRoot = CreatePanel("MainButtonsRoot", card.transform, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.07f, 0.05f), new Vector2(0.93f, 0.69f));
            mainRoot.GetComponent<Image>().raycastTarget = false;

            Button btnTour = CreateUiButton("BtnGuidedTour", mainRoot.transform, font, "START GUIDED TOUR (17-STOP DRONE)",
                new Color(0.14f, 0.46f, 0.62f, 1f), new Vector2(0f, 0.84f), new Vector2(1f, 0.97f));
            AttachLoc(btnTour.GetComponentInChildren<Text>(), "menu.btn.tour");
            Button btnLabs = CreateUiButton("BtnLabs", mainRoot.transform, font, "STRUCTURED EE LABS (1–4)",
                new Color(0.16f, 0.48f, 0.30f, 1f), new Vector2(0f, 0.68f), new Vector2(1f, 0.81f));
            AttachLoc(btnLabs.GetComponentInChildren<Text>(), "menu.btn.labs");
            Button btnSandbox = CreateUiButton("BtnSandbox", mainRoot.transform, font, "FREE SANDBOX MODE",
                new Color(0.22f, 0.34f, 0.48f, 1f), new Vector2(0f, 0.52f), new Vector2(1f, 0.65f));
            AttachLoc(btnSandbox.GetComponentInChildren<Text>(), "menu.btn.sandbox");
            Button btnControls = CreateUiButton("BtnControls", mainRoot.transform, font, "CONTROLS & SAFETY REFERENCE",
                new Color(0.28f, 0.30f, 0.40f, 1f), new Vector2(0f, 0.36f), new Vector2(1f, 0.49f));
            AttachLoc(btnControls.GetComponentInChildren<Text>(), "menu.btn.controls");
            Button btnLanguage = CreateUiButton("BtnLanguage", mainRoot.transform, font, "Language: English (Switch to PT-BR)",
                new Color(0.18f, 0.38f, 0.46f, 1f), new Vector2(0f, 0.20f), new Vector2(1f, 0.33f));
            Text btnLanguageText = btnLanguage.GetComponentInChildren<Text>();
            Button btnQuit = CreateUiButton("BtnQuit", mainRoot.transform, font, "QUIT",
                new Color(0.50f, 0.18f, 0.18f, 1f), new Vector2(0f, 0.04f), new Vector2(1f, 0.17f));
            AttachLoc(btnQuit.GetComponentInChildren<Text>(), "menu.btn.quit");

            // Labs Sub-Panel
            GameObject labsPanel = CreatePanel("LabsSubPanel", card.transform, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.07f, 0.05f), new Vector2(0.93f, 0.69f));
            labsPanel.GetComponent<Image>().raycastTarget = false;

            Button btnLab1 = CreateUiButton("BtnLab1", labsPanel.transform, font, "LAB 1 — Safe N-1 Isolation & Grounding (TR-1)",
                new Color(0.16f, 0.46f, 0.30f, 1f), new Vector2(0f, 0.81f), new Vector2(1f, 0.96f));
            AttachLoc(btnLab1.GetComponentInChildren<Text>(), "lab.1.title");
            Button btnLab2 = CreateUiButton("BtnLab2", labsPanel.transform, font, "LAB 2 — Peak Voltage & Power Factor Regulation",
                new Color(0.16f, 0.46f, 0.30f, 1f), new Vector2(0f, 0.62f), new Vector2(1f, 0.77f));
            AttachLoc(btnLab2.GetComponentInChildren<Text>(), "lab.2.title");
            Button btnLab3 = CreateUiButton("BtnLab3", labsPanel.transform, font, "LAB 3 — Thermal & Protection Fault Hunting",
                new Color(0.16f, 0.46f, 0.30f, 1f), new Vector2(0f, 0.43f), new Vector2(1f, 0.58f));
            AttachLoc(btnLab3.GetComponentInChildren<Text>(), "lab.3.title");
            Button btnLab4 = CreateUiButton("BtnLab4", labsPanel.transform, font, "LAB 4 — Parallel Operation & Synchrocheck (ANSI 25)",
                new Color(0.16f, 0.46f, 0.30f, 1f), new Vector2(0f, 0.24f), new Vector2(1f, 0.39f));
            AttachLoc(btnLab4.GetComponentInChildren<Text>(), "lab.4.title");
            Button btnLabsBack = CreateUiButton("BtnLabsBack", labsPanel.transform, font, "BACK [Esc]",
                new Color(0.34f, 0.26f, 0.26f, 1f), new Vector2(0f, 0.05f), new Vector2(1f, 0.20f));
            AttachLoc(btnLabsBack.GetComponentInChildren<Text>(), "menu.btn.back");
            labsPanel.SetActive(false);

            // Controls & Safety Reference Modal
            GameObject controlsModal = CreatePanel("ControlsModal", canvasGo.transform, new Color(0.05f, 0.08f, 0.13f, 0.97f),
                new Vector2(0.18f, 0.14f), new Vector2(0.82f, 0.86f));
            Text ctrlHdr = CreateUiText("CtrlHdr", controlsModal.transform, font, "CONTROLS & SUBSTATION SAFETY REFERENCE",
                24, FontStyle.Bold, new Color(0.96f, 0.88f, 0.40f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));
            AttachLoc(ctrlHdr, "menu.controls.title");
            Text ctrlBody = CreateUiText("CtrlBody", controlsModal.transform, font,
                "MOVEMENT & INSPECTION\n" +
                "  [WASD] Walk   [Shift] Sprint   [Mouse] Look   [E / LMB] Operate / Focus Panel   [I] Nameplate   [H] Labels\n\n" +
                "FIELD TOOLS & DIAGNOSTICS\n" +
                "  [1] Hands   [2] Voltage Detector (Hot Stick)   [Tab / 3] Live 2D Tablet SLD\n" +
                "  [4] Thermal IR Camera   [5] 3-Phase Phasor Probe   [X] Engineering X-Ray Overlay\n\n" +
                "LOCKOUT / TAGOUT & LABS\n" +
                "  [L] Apply / Remove LOTO Padlock   [M] Toggle Local / Remote Mode   [F1] EE Lab Selector\n\n" +
                "FLYING GUIDE DRONE\n" +
                "  [T] Summon / Dismiss   [G] Guided Tour / Proctor   [N] Next Stop   [R] Repeat / Hint   [Q] Ask Drone\n\n" +
                "SYSTEM\n" +
                "  [Esc] Exit Focus Mode / Close Modal / Open Pause & Settings Menu",
                16, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
                new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.84f));
            AttachLoc(ctrlBody, "menu.controls.body");
            Button btnControlsClose = CreateUiButton("BtnControlsClose", controlsModal.transform, font, "CLOSE [Esc]",
                new Color(0.24f, 0.36f, 0.52f, 1f), new Vector2(0.35f, 0.04f), new Vector2(0.65f, 0.13f));
            AttachLoc(btnControlsClose.GetComponentInChildren<Text>(), "menu.btn.close");
            controlsModal.SetActive(false);

            MainMenuUI menuUi = canvasGo.AddComponent<MainMenuUI>();
            menuUi.Configure(
                mainRoot, labsPanel, controlsModal,
                btnTour, btnLabs, btnSandbox, btnControls, btnQuit,
                btnLab1, btnLab2, btnLab3, btnLab4, btnLabsBack, btnControlsClose,
                camTransform, btnLanguage, btnLanguageText);
        }

        private static void AttachLoc(Text text, string key)
        {
            if (text == null || string.IsNullOrEmpty(key)) return;
            LocalizedText loc = text.gameObject.AddComponent<LocalizedText>();
            loc.Configure(text, key, text.text);
        }

        private static void BuildEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = esGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private static Material LoadOrFallbackMat(string assetName, Color fallbackColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{assetName}.mat");
            if (mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material fallback = new Material(shader);
            fallback.SetColor("_BaseColor", fallbackColor);
            fallback.color = fallbackColor;
            return fallback;
        }

        private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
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
                16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            txt.raycastTarget = false;
            return btn;
        }
    }
}
