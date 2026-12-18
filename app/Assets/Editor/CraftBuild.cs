using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using MugshotMayhem;

public static class CraftBuild
{
    public static void Build()
    {
        Debug.Log("[CraftBuild] Starting Fight Your Anger procedural scene generation & build...");

        try
        {
            // Ensure directories exist
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists("Build")) Directory.CreateDirectory("Build");

            // 1. Create New Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Lighting & Environment
            SetupLightingAndEnvironment();

            // 3. Camera Setup
            Camera mainCam = SetupMainCamera();

            // 4. Core Game Systems
            GameObject managersObj = SetupCoreSystems();

            // 5. 2.5D Arenas & Parallax Backgrounds
            GameObject stage1Env, stage2Env, stage3Env;
            SetupArenas(out stage1Env, out stage2Env, out stage3Env);

            LevelManager levelMgr = managersObj.GetComponent<LevelManager>();
            levelMgr.stage1Env = stage1Env;
            levelMgr.stage2Env = stage2Env;
            levelMgr.stage3Env = stage3Env;

            // 6. Player Setup
            PlayerController player = SetupPlayer();
            mainCam.GetComponent<CameraFollow>().target = player.transform;

            // 7. Full UI Canvas & Menus
            UIManager uiMgr = SetupCanvasAndUI(managersObj, mainCam);

            // 8. EventSystem
            SetupEventSystem();

            // 9. Save Scene
            string scenePath = "Assets/Scenes/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log("[CraftBuild] Scene successfully saved to: " + scenePath);

            // 10. Configure Build Settings
            PlayerSettings.productName = "FIGHT YOUR ANGER";
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            // 11. Execute Build
            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = new string[] { scenePath },
                locationPathName = "Build/Game.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log("[CraftBuild] Building StandaloneWindows64 to: " + buildPlayerOptions.locationPathName);
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                try
                {
                    string srcDir = Path.Combine(Application.dataPath, "..", "SampleFaces");
                    string destDir = Path.Combine(Application.dataPath, "..", "Build", "SampleFaces");
                    if (Directory.Exists(srcDir))
                    {
                        if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir);
                        foreach (var f in Directory.GetFiles(srcDir))
                        {
                            File.Copy(f, Path.Combine(destDir, Path.GetFileName(f)), true);
                        }
                    }
                }
                catch { }

                Debug.Log($"[CraftBuild] SUCCESS! Output size: {summary.totalSize} bytes, time: {summary.totalTime.TotalSeconds:F1}s");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[CraftBuild] BUILD FAILED! Errors: {summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CraftBuild] Exception during build: " + e.ToString());
            EditorApplication.Exit(1);
        }
    }

    private static void SetupLightingAndEnvironment()
    {
        // Directional Sun Light
        GameObject sunObj = new GameObject("DirectionalLight");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.96f, 0.88f);
        sun.intensity = 1.15f;
        sunObj.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        // Ambient Light
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.60f);
    }

    private static Camera SetupMainCamera()
    {
        GameObject camObj = new GameObject("MainCamera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.55f, 0.88f); // Bright comic sky
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 100f;

        camObj.transform.position = new Vector3(0, 2.5f, -8.5f);
        camObj.transform.rotation = Quaternion.Euler(10f, 0f, 0f);

        camObj.AddComponent<AudioListener>();
        camObj.AddComponent<CameraFollow>();

        return cam;
    }

    private static GameObject SetupCoreSystems()
    {
        GameObject managers = new GameObject("GameSystems");
        managers.AddComponent<GameManager>();
        managers.AddComponent<FaceSystem>();
        managers.AddComponent<ProgressionSystem>();
        managers.AddComponent<SoundManager>();
        managers.AddComponent<CombatSystem>();
        managers.AddComponent<ComicPopups>();
        managers.AddComponent<LevelManager>();
        return managers;
    }

    private static void SetupArenas(out GameObject stage1, out GameObject stage2, out GameObject stage3)
    {
        Shader spriteShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
        Shader stdShader = Shader.Find("Standard") ?? spriteShader;

        // Shared Ground Lane Box
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "ArenaGround";
        ground.transform.position = new Vector3(0, -0.5f, 0);
        ground.transform.localScale = new Vector3(45f, 1f, 6.5f);
        Material groundMat = new Material(stdShader);
        groundMat.color = new Color(0.28f, 0.30f, 0.33f); // Asphalt
        ground.GetComponent<MeshRenderer>().material = groundMat;

        // ================= Stage 1: Back Alley =================
        stage1 = new GameObject("Stage1_BackAlley");

        // Brick Back Wall (Midground)
        GameObject brickWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        brickWall.name = "BrickWall";
        brickWall.transform.SetParent(stage1.transform);
        brickWall.transform.position = new Vector3(0, 4f, 3.2f);
        brickWall.transform.localScale = new Vector3(44f, 9f, 0.5f);
        Material brickMat = new Material(stdShader);
        brickMat.color = new Color(0.72f, 0.32f, 0.25f); // Cartoon brick
        brickWall.GetComponent<MeshRenderer>().material = brickMat;

        // Dumpsters
        for (int i = -2; i <= 2; i++)
        {
            if (i == 0) continue;
            GameObject dumpster = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dumpster.name = "Dumpster_" + i;
            dumpster.transform.SetParent(stage1.transform);
            dumpster.transform.position = new Vector3(i * 7f, 0.7f, 2.2f);
            dumpster.transform.localScale = new Vector3(1.8f, 1.4f, 1.2f);
            Material dumpMat = new Material(stdShader);
            dumpMat.color = new Color(0.18f, 0.45f, 0.25f); // Green dumpster
            dumpster.GetComponent<MeshRenderer>().material = dumpMat;
        }

        // Parallax Far City Skyline
        GameObject farSkyline1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        farSkyline1.name = "FarCitySkyline";
        farSkyline1.transform.SetParent(stage1.transform);
        farSkyline1.transform.position = new Vector3(0, 8f, 18f);
        farSkyline1.transform.localScale = new Vector3(70f, 20f, 1f);
        Material skylineMat = new Material(stdShader);
        skylineMat.color = new Color(0.15f, 0.22f, 0.38f);
        farSkyline1.GetComponent<MeshRenderer>().material = skylineMat;

        // ================= Stage 2: Neon Rooftop =================
        stage2 = new GameObject("Stage2_NeonRooftop");

        // Rooftop Parapet Fence
        GameObject parapet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parapet.name = "RooftopParapet";
        parapet.transform.SetParent(stage2.transform);
        parapet.transform.position = new Vector3(0, 0.7f, 3.0f);
        parapet.transform.localScale = new Vector3(44f, 1.4f, 0.4f);
        Material fenceMat = new Material(stdShader);
        fenceMat.color = new Color(0.2f, 0.2f, 0.25f);
        parapet.GetComponent<MeshRenderer>().material = fenceMat;

        // Giant Neon Billboard Signs
        GameObject neonSign = GameObject.CreatePrimitive(PrimitiveType.Quad);
        neonSign.name = "NeonSign";
        neonSign.transform.SetParent(stage2.transform);
        neonSign.transform.position = new Vector3(0, 5.5f, 4.0f);
        neonSign.transform.localScale = new Vector3(10f, 4f, 1f);
        Material neonMat = new Material(spriteShader);
        neonMat.color = new Color(0.1f, 0.95f, 0.85f, 1.0f); // Bright cyan glow
        neonSign.GetComponent<MeshRenderer>().material = neonMat;

        // Environmental Hazards (Steam vents & falling signs)
        for (int h = -1; h <= 1; h += 2)
        {
            GameObject hazardObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hazardObj.name = "SteamVentHazard_" + h;
            hazardObj.transform.SetParent(stage2.transform);
            hazardObj.transform.position = new Vector3(h * 6f, 0.15f, 0f);
            hazardObj.transform.localScale = new Vector3(1.2f, 0.3f, 1.2f);
            Material ventMat = new Material(stdShader);
            ventMat.color = new Color(0.9f, 0.4f, 0.1f);
            hazardObj.GetComponent<MeshRenderer>().material = ventMat;

            StageHazard hazard = hazardObj.AddComponent<StageHazard>();
            hazard.hazardType = HazardType.SteamVent;
        }

        // ================= Stage 3: Rival's Fortress =================
        stage3 = new GameObject("Stage3_RivalFortress");

        // Regal Throne Wall
        GameObject throneWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        throneWall.name = "ThroneWall";
        throneWall.transform.SetParent(stage3.transform);
        throneWall.transform.position = new Vector3(0, 4.5f, 3.2f);
        throneWall.transform.localScale = new Vector3(44f, 10f, 0.5f);
        Material throneMat = new Material(stdShader);
        throneMat.color = new Color(0.35f, 0.08f, 0.45f); // Regal purple
        throneWall.GetComponent<MeshRenderer>().material = throneMat;

        // Golden Pillars
        for (int p = -2; p <= 2; p++)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "GoldPillar_" + p;
            pillar.transform.SetParent(stage3.transform);
            pillar.transform.position = new Vector3(p * 6f, 3.5f, 2.5f);
            pillar.transform.localScale = new Vector3(1f, 4.5f, 1f);
            Material goldMat = new Material(stdShader);
            goldMat.color = new Color(1.0f, 0.82f, 0.15f); // Solid gold
            pillar.GetComponent<MeshRenderer>().material = goldMat;
        }

        stage2.SetActive(false);
        stage3.SetActive(false);
    }

    private static PlayerController SetupPlayer()
    {
        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = new Vector3(-6.0f, 0f, 0f);

        CharacterController cc = playerObj.AddComponent<CharacterController>();
        cc.center = new Vector3(0, 1.0f, 0);
        cc.radius = 0.45f;
        cc.height = 2.0f;

        VisualCharacter visual = playerObj.AddComponent<VisualCharacter>();
        PlayerController player = playerObj.AddComponent<PlayerController>();

        return player;
    }

    private static UIManager SetupCanvasAndUI(GameObject managers, Camera mainCam)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject canvasObj = new GameObject("MainCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        UIManager uiMgr = managers.AddComponent<UIManager>();

        // 1. HUD Panel (Non-blocking container)
        GameObject hud = new GameObject("HUD_Panel");
        hud.transform.SetParent(canvasObj.transform, false);
        RectTransform hudRt = hud.AddComponent<RectTransform>();
        hudRt.anchorMin = Vector2.zero;
        hudRt.anchorMax = Vector2.one;
        hudRt.offsetMin = Vector2.zero;
        hudRt.offsetMax = Vector2.zero;
        uiMgr.hudPanel = hud;

        Texture2D solidTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] fillColors = new Color[16];
        for (int i = 0; i < 16; i++) fillColors[i] = Color.white;
        solidTex.SetPixels(fillColors);
        solidTex.Apply();
        Sprite whiteSprite = Sprite.Create(solidTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);

        // Player Health Bar (Solid green, non-raycasting)
        GameObject hpBg = CreateImage(hud.transform, "PlayerHP_BG", new Color(0.12f, 0.14f, 0.18f, 0.92f), new Vector2(30, -30), new Vector2(400, 38), new Vector2(0, 1), new Vector2(0, 1));
        hpBg.GetComponent<Image>().raycastTarget = false;
        RectTransform hpBgRt = hpBg.GetComponent<RectTransform>();
        hpBgRt.pivot = new Vector2(0, 1);
        hpBgRt.anchoredPosition = new Vector2(30, -30);

        GameObject hpFill = CreateImage(hpBg.transform, "PlayerHP_Fill", new Color(0.2f, 0.88f, 0.28f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        Image hpFillImg = hpFill.GetComponent<Image>();
        hpFillImg.sprite = whiteSprite;
        hpFillImg.type = Image.Type.Filled;
        hpFillImg.fillMethod = Image.FillMethod.Horizontal;
        hpFillImg.raycastTarget = false;
        uiMgr.playerHealthBar = hpFillImg;

        // Player HP Numeric Text
        Text hpTxt = CreateText(hpBg.transform, "HPText", "100 / 100 HP", font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(400, 38), Vector2.zero, Vector2.one);
        hpTxt.raycastTarget = false;
        uiMgr.playerHPText = hpTxt;

        // Special Meter Bar (placed directly below health bar)
        GameObject spBg = CreateImage(hud.transform, "PlayerSP_BG", new Color(0.1f, 0.1f, 0.12f, 0.9f), new Vector2(30, -74), new Vector2(340, 22), new Vector2(0, 1), new Vector2(0, 1));
        spBg.GetComponent<Image>().raycastTarget = false;
        RectTransform spBgRt = spBg.GetComponent<RectTransform>();
        spBgRt.pivot = new Vector2(0, 1);
        spBgRt.anchoredPosition = new Vector2(30, -74);

        GameObject spFill = CreateImage(spBg.transform, "PlayerSP_Fill", new Color(0.2f, 0.6f, 1.0f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        Image spFillImg = spFill.GetComponent<Image>();
        spFillImg.sprite = whiteSprite;
        spFillImg.type = Image.Type.Filled;
        spFillImg.fillMethod = Image.FillMethod.Horizontal;
        spFillImg.raycastTarget = false;
        uiMgr.specialMeterBar = spFillImg;

        // Combo Counter Text
        Text comboText = CreateText(hud.transform, "ComboText", "3x COMBO!", font, 48, FontStyle.Bold, TextAnchor.MiddleLeft, Color.yellow, new Vector2(30, -180), new Vector2(350, 60), new Vector2(0, 1), new Vector2(0, 1));
        comboText.raycastTarget = false;
        uiMgr.comboCounterText = comboText;
        comboText.gameObject.SetActive(false);

        // Wave Complete & Progress Bar Container (Top Center, bright yellow bar, non-raycasting)
        GameObject waveBar = CreateImage(hud.transform, "WaveBar_BG", new Color(0.12f, 0.14f, 0.22f, 0.92f), new Vector2(0, -32), new Vector2(480, 38), new Vector2(0.5f, 1), new Vector2(0.5f, 1));
        waveBar.GetComponent<Image>().raycastTarget = false;
        RectTransform waveBarRt = waveBar.GetComponent<RectTransform>();
        waveBarRt.pivot = new Vector2(0.5f, 1);
        waveBarRt.anchoredPosition = new Vector2(0, -32);

        // Wave Fill Bar with vibrant color (Yellow)
        GameObject waveFill = CreateImage(waveBar.transform, "WaveBar_Fill", new Color(1.0f, 0.88f, 0.12f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        Image waveFillImg = waveFill.GetComponent<Image>();
        waveFillImg.sprite = whiteSprite;
        waveFillImg.type = Image.Type.Filled;
        waveFillImg.fillMethod = Image.FillMethod.Horizontal;
        waveFillImg.raycastTarget = false;
        uiMgr.waveProgressBar = waveFillImg;

        // Stage & Wave Banner Text inside the wave bar
        Text waveText = CreateText(waveBar.transform, "WaveText", "Stage 1: Back Alley - Wave 1 / 4", font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(480, 38), Vector2.zero, Vector2.one);
        waveText.raycastTarget = false;
        uiMgr.stageWaveText = waveText;

        // In-game Pause Button in HUD (top right)
        GameObject pauseBtnObj = new GameObject("Btn_PauseHUD");
        pauseBtnObj.transform.SetParent(hud.transform, false);
        RectTransform pbrt = pauseBtnObj.AddComponent<RectTransform>();
        pbrt.anchorMin = new Vector2(1, 1);
        pbrt.anchorMax = new Vector2(1, 1);
        pbrt.pivot = new Vector2(1, 1);
        pbrt.anchoredPosition = new Vector2(-30, -30);
        pbrt.sizeDelta = new Vector2(110, 45);
        Image pbImg = pauseBtnObj.AddComponent<Image>();
        pbImg.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);
        Button pbBtn = pauseBtnObj.AddComponent<Button>();
        pbBtn.targetGraphic = pbImg;
        CreateText(pauseBtnObj.transform, "Label", "PAUSE", font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(110, 45), Vector2.zero, Vector2.one);

        // In-game Music ON/OFF Button in HUD
        GameObject musicBtnObj = new GameObject("Btn_MusicHUD");
        musicBtnObj.transform.SetParent(hud.transform, false);
        RectTransform mbrt = musicBtnObj.AddComponent<RectTransform>();
        mbrt.anchorMin = new Vector2(1, 1);
        mbrt.anchorMax = new Vector2(1, 1);
        mbrt.pivot = new Vector2(1, 1);
        mbrt.anchoredPosition = new Vector2(-150, -30);
        mbrt.sizeDelta = new Vector2(110, 45);
        Image mbImg = musicBtnObj.AddComponent<Image>();
        mbImg.color = new Color(0.2f, 0.75f, 0.35f);
        Button mbBtn = musicBtnObj.AddComponent<Button>();
        mbBtn.targetGraphic = mbImg;
        Text mbTxt = CreateText(musicBtnObj.transform, "Label", "🎵 ON", font, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(110, 45), Vector2.zero, Vector2.one);
        uiMgr.hudMusicToggleBtn = mbBtn;
        uiMgr.hudMusicBtnText = mbTxt;

        // Announcement Banner
        Text announceText = CreateText(hud.transform, "AnnouncementText", "WAVE 1", font, 64, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(0, 100), new Vector2(800, 90), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.announcementBanner = announceText;
        announceText.gameObject.SetActive(false);

        // Tutorial Banner
        Text tutText = CreateText(hud.transform, "TutorialText", "TUTORIAL: A/D to Move, W/S for Depth Lanes, J to Punch, K for Heavy, Shift to Dash, L to Block!", font, 24, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 60), new Vector2(1100, 50), new Vector2(0.5f, 0), new Vector2(0.5f, 0));
        uiMgr.tutorialBanner = tutText;
        tutText.gameObject.SetActive(false);

        // Boss Bar Container
        GameObject bossBar = CreatePanel(hud.transform, "BossBarContainer", Color.clear);
        RectTransform bossRt = bossBar.GetComponent<RectTransform>();
        bossRt.anchorMin = new Vector2(0.5f, 1);
        bossRt.anchorMax = new Vector2(0.5f, 1);
        bossRt.anchoredPosition = new Vector2(0, -95);
        bossRt.sizeDelta = new Vector2(600, 60);

        Text bName = CreateText(bossBar.transform, "BossName", "The Rival", font, 24, FontStyle.Bold, TextAnchor.MiddleCenter, Color.red, new Vector2(0, 20), new Vector2(400, 30), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.bossNameText = bName;

        GameObject bHpBg = CreateImage(bossBar.transform, "BossHP_BG", new Color(0.1f, 0.1f, 0.1f, 0.85f), new Vector2(0, -10), new Vector2(520, 26), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        GameObject bHpFill = CreateImage(bHpBg.transform, "BossHP_Fill", new Color(0.9f, 0.15f, 0.15f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        Image bFillImg = bHpFill.GetComponent<Image>();
        bFillImg.sprite = whiteSprite;
        bFillImg.type = Image.Type.Filled;
        bFillImg.fillMethod = Image.FillMethod.Horizontal;
        uiMgr.bossHealthBar = bFillImg;
        uiMgr.bossBarContainer = bossBar;
        bossBar.SetActive(false);
        hud.SetActive(false);

        // 2. Main Menu Panel (Landing Page)
        GameObject mainMenu = CreatePanel(canvasObj.transform, "MainMenu_Panel", new Color(0.06f, 0.07f, 0.11f, 0.95f));
        uiMgr.mainMenuPanel = mainMenu;

        CreateText(mainMenu.transform, "Title", "FIGHT YOUR ANGER", font, 86, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(0, 240), new Vector2(950, 110), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateText(mainMenu.transform, "Subtitle", "★ THE 2.5D SLAPSTICK PHOTO BRAWLER ★", font, 28, FontStyle.Italic, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 160), new Vector2(750, 50), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        CreateButton(mainMenu.transform, "Btn_Play", "▶ PLAY", font, 36, new Vector2(0, 55), new Vector2(420, 68), () => uiMgr.OnPlayClicked(), new Color(0.18f, 0.78f, 0.32f));
        CreateButton(mainMenu.transform, "Btn_CustPlayer", "👤 UPLOAD PLAYER FACE", font, 20, new Vector2(0, -10), new Vector2(420, 50), () => uiMgr.OpenCustomizer(false), new Color(0.2f, 0.55f, 0.85f));
        CreateButton(mainMenu.transform, "Btn_CustRival", "😈 UPLOAD RIVAL FACE", font, 20, new Vector2(0, -70), new Vector2(420, 50), () => uiMgr.OpenCustomizer(true), new Color(0.85f, 0.25f, 0.25f));
        CreateButton(mainMenu.transform, "Btn_Upgrades", "🥊 GYM UPGRADES", font, 22, new Vector2(0, -130), new Vector2(420, 50), () => uiMgr.OpenUpgrades(), new Color(0.92f, 0.55f, 0.15f));
        CreateButton(mainMenu.transform, "Btn_Settings", "⚙ SETTINGS", font, 22, new Vector2(0, -190), new Vector2(420, 50), () => uiMgr.OnOpenSettingsClicked(), new Color(0.28f, 0.45f, 0.65f));
        CreateButton(mainMenu.transform, "Btn_Quit", "✖ QUIT GAME", font, 22, new Vector2(0, -250), new Vector2(420, 50), () => uiMgr.OnQuitClicked(), new Color(0.72f, 0.22f, 0.22f));

        CreateText(mainMenu.transform, "ControlsHint", "Controls: [A][D] Move | [W][S] Depth | [J] / Left-Click Punch | [K] Heavy Hook | [Shift] Dash | [L] Block", font, 18, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.8f, 0.85f, 0.9f, 0.85f), new Vector2(0, -320), new Vector2(1050, 40), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        mainMenu.SetActive(true); // Landing page shows first on startup!

        // 3. Face Customizer Panel
        GameObject customizer = CreatePanel(canvasObj.transform, "FaceCustomizer_Panel", new Color(0.1f, 0.12f, 0.18f, 0.98f));
        uiMgr.faceCustomizerPanel = customizer;

        Text custTitle = CreateText(customizer.transform, "CustTitle", "CUSTOMIZE FACE", font, 48, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(0, 400), new Vector2(850, 70), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.customizerSlotTitle = custTitle;

        // Circular Face Preview Box (Left Side)
        GameObject faceBox = CreatePanel(customizer.transform, "FaceBox", new Color(0.05f, 0.05f, 0.08f, 0.85f));
        RectTransform fbRt = faceBox.GetComponent<RectTransform>();
        fbRt.anchoredPosition = new Vector2(-280, 150);
        fbRt.sizeDelta = new Vector2(300, 300);

        GameObject faceRaw = new GameObject("FaceRawImage");
        faceRaw.transform.SetParent(faceBox.transform, false);
        faceRaw.transform.localScale = Vector3.one;
        RectTransform frRt = faceRaw.AddComponent<RectTransform>();
        frRt.anchoredPosition = Vector2.zero;
        frRt.sizeDelta = new Vector2(270, 270);
        RawImage rawComp = faceRaw.AddComponent<RawImage>();
        rawComp.color = Color.white;
        uiMgr.facePreviewImage = rawComp;

        // Upload and Crop buttons under preview box
        Button btnUp = CreateButton(customizer.transform, "Btn_UploadPhoto", "📁 BROWSE PHOTO FROM PC", font, 20, new Vector2(-280, -25), new Vector2(320, 46), () => uiMgr.OnUploadPhotoClicked(), new Color(0.18f, 0.55f, 0.88f));
        uiMgr.btnUploadPhoto = btnUp;

        Button btnCrop = CreateButton(customizer.transform, "Btn_CropPhoto", "✂️ CROP PHOTO", font, 22, new Vector2(-280, -78), new Vector2(320, 48), () => uiMgr.OnCropPhotoClicked(), new Color(0.95f, 0.75f, 0.1f));
        uiMgr.btnCropPhoto = btnCrop;

        // Re-center and Zoom helper row
        CreateButton(customizer.transform, "Btn_CenterCrop", "🎯 RE-CENTER", font, 16, new Vector2(-360, -132), new Vector2(150, 40), () => uiMgr.OnCenterCropClicked(), new Color(0.35f, 0.55f, 0.65f));
        CreateButton(customizer.transform, "Btn_ZoomOut", "🔍 -", font, 18, new Vector2(-255, -132), new Vector2(50, 40), () => uiMgr.OnZoomOutClicked(), new Color(0.4f, 0.45f, 0.55f));
        CreateButton(customizer.transform, "Btn_ZoomIn", "🔍 +", font, 18, new Vector2(-195, -132), new Vector2(50, 40), () => uiMgr.OnZoomInClicked(), new Color(0.4f, 0.45f, 0.55f));

        Button btnSamp = CreateButton(customizer.transform, "Btn_SamplePhoto", "🎨 CYCLE SAMPLE FACES", font, 18, new Vector2(-280, -182), new Vector2(320, 42), () => uiMgr.OnCycleSamplePhotoClicked(), new Color(0.6f, 0.35f, 0.85f));
        uiMgr.btnSamplePhoto = btnSamp;

        // InputField & Load button for manual path
        InputField pathInput = CreateInputField(customizer.transform, "InputField_PhotoPath", "Or paste image path here...", font, 16, new Vector2(-335, -232), new Vector2(210, 40));
        uiMgr.photoPathInputField = pathInput;

        Button btnLoad = CreateButton(customizer.transform, "Btn_LoadPath", "LOAD", font, 18, new Vector2(-175, -232), new Vector2(90, 40), () => uiMgr.OnLoadPathClicked(), new Color(0.2f, 0.7f, 0.4f));
        uiMgr.btnLoadPath = btnLoad;

        Text statusTxt = CreateText(customizer.transform, "PhotoStatus", "Upload any photo, adjust sliders & click 'CROP PHOTO'!", font, 18, FontStyle.Italic, TextAnchor.MiddleCenter, new Color(0.9f, 0.9f, 0.5f), new Vector2(-280, -275), new Vector2(360, 35), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.photoStatusText = statusTxt;

        // Sliders on the right
        float sliderStartY = 210f;
        uiMgr.scaleSlider = CreateSlider(customizer.transform, "ScaleSlider", "Face Scale / Zoom", font, 0.4f, 2.5f, 1.0f, new Vector2(250, sliderStartY), () => uiMgr.OnCustomizerSliderChanged());
        uiMgr.rotateSlider = CreateSlider(customizer.transform, "RotateSlider", "Rotation Angle", font, -60f, 60f, 0f, new Vector2(250, sliderStartY - 65), () => uiMgr.OnCustomizerSliderChanged());
        uiMgr.offsetXSlider = CreateSlider(customizer.transform, "OffsetXSlider", "Position Left / Right", font, -0.45f, 0.45f, 0f, new Vector2(250, sliderStartY - 130), () => uiMgr.OnCustomizerSliderChanged());
        uiMgr.offsetYSlider = CreateSlider(customizer.transform, "OffsetYSlider", "Position Up / Down", font, -0.45f, 0.45f, 0f, new Vector2(250, sliderStartY - 195), () => uiMgr.OnCustomizerSliderChanged());
        uiMgr.brightnessSlider = CreateSlider(customizer.transform, "BrightnessSlider", "Face Brightness", font, 0.4f, 1.8f, 1.0f, new Vector2(250, sliderStartY - 260), () => uiMgr.OnCustomizerSliderChanged());

        CreateText(customizer.transform, "CustHint", "Fine-tune sliders to fit the circular punch mask.\nAll photos remain 100% private on your device.", font, 18, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.75f, 0.85f, 0.95f), new Vector2(250, -125), new Vector2(440, 50), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        // Buttons
        CreateButton(customizer.transform, "Btn_SaveFace", "SAVE FACE", font, 26, new Vector2(-160, -320), new Vector2(250, 60), () => uiMgr.SaveCustomFace(), new Color(0.2f, 0.75f, 0.35f));
        CreateButton(customizer.transform, "Btn_RemoveFace", "RESET TO CARTOON", font, 22, new Vector2(160, -320), new Vector2(250, 60), () => uiMgr.RemoveReportFace(), new Color(0.85f, 0.3f, 0.25f));
        CreateButton(customizer.transform, "Btn_CloseCust", "BACK TO MENU", font, 24, new Vector2(0, -400), new Vector2(220, 50), () => uiMgr.CloseCustomizer());

        // Safety notice modal
        GameObject safeModal = CreatePanel(customizer.transform, "SafetyNoticeModal", new Color(0.05f, 0.05f, 0.05f, 0.95f));
        RectTransform smRt = safeModal.GetComponent<RectTransform>();
        smRt.sizeDelta = new Vector2(650, 320);
        CreateText(safeModal.transform, "NoticeTitle", "COMMUNITY SAFETY NOTICE", font, 32, FontStyle.Bold, TextAnchor.MiddleCenter, Color.yellow, new Vector2(0, 90), new Vector2(600, 40), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        Text smTxt = CreateText(safeModal.transform, "NoticeBody", FaceSystem.SAFETY_NOTICE, font, 22, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 10), new Vector2(580, 80), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.safetyNoticeText = smTxt;
        CreateButton(safeModal.transform, "Btn_DismissNotice", "I UNDERSTAND", font, 24, new Vector2(0, -90), new Vector2(240, 50), () => uiMgr.DismissSafetyNotice());
        uiMgr.safetyDisclaimerModal = safeModal;
        safeModal.SetActive(false);

        customizer.SetActive(false);

        // 4. Upgrades Panel
        GameObject upgrades = CreatePanel(canvasObj.transform, "Upgrades_Panel", new Color(0.08f, 0.12f, 0.1f, 0.98f));
        uiMgr.upgradesPanel = upgrades;

        CreateText(upgrades.transform, "UpgTitle", "GYM PROGRESSION & UPGRADES", font, 52, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(0, 360), new Vector2(800, 70), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.currentLevelText = CreateText(upgrades.transform, "CurLevel", "Rank: Rookie (Level 1)", font, 32, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 280), new Vector2(600, 50), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.currentCoinsText = CreateText(upgrades.transform, "CurCoins", "Coins: 50", font, 30, FontStyle.Bold, TextAnchor.MiddleCenter, Color.yellow, new Vector2(0, 230), new Vector2(400, 45), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        GameObject previewBox = CreatePanel(upgrades.transform, "UpgradePreviewBox", new Color(0.05f, 0.08f, 0.05f, 0.85f));
        RectTransform pbRt = previewBox.GetComponent<RectTransform>();
        pbRt.anchoredPosition = new Vector2(0, 30);
        pbRt.sizeDelta = new Vector2(720, 260);

        uiMgr.upgradePreviewTitle = CreateText(previewBox.transform, "PreviewTitle", "NEXT: LEVEL 2 - FIGHTER", font, 28, FontStyle.Bold, TextAnchor.MiddleCenter, Color.green, new Vector2(0, 85), new Vector2(650, 40), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.upgradeAbilitiesList = CreateText(previewBox.transform, "PreviewList", "+ 3-Hit Combos\n+ Invulnerable Dash\n+ Guard/Block (75% reduction)\n+ Special Flurry Move\n+ Red Boxing Outfit", font, 22, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white, new Vector2(0, -10), new Vector2(650, 130), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        Button upgBtn = CreateButton(upgrades.transform, "Btn_Upgrade", "UPGRADE (100 Coins)", font, 30, new Vector2(0, -170), new Vector2(360, 65), () => uiMgr.OnUpgradeClicked());
        uiMgr.upgradeButton = upgBtn;
        uiMgr.upgradeButtonText = upgBtn.GetComponentInChildren<Text>();

        CreateButton(upgrades.transform, "Btn_CloseUpg", "BACK TO MENU", font, 24, new Vector2(0, -260), new Vector2(260, 50), () => uiMgr.CloseUpgrades());
        upgrades.SetActive(false);

        // 5. Pause Panel
        GameObject pause = CreatePanel(canvasObj.transform, "Pause_Panel", new Color(0.05f, 0.05f, 0.08f, 0.9f));
        uiMgr.pausePanel = pause;
        CreateText(pause.transform, "PauseTitle", "GAME PAUSED", font, 64, FontStyle.Bold, TextAnchor.MiddleCenter, Color.yellow, new Vector2(0, 180), new Vector2(500, 80), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateButton(pause.transform, "Btn_Resume", "RESUME FIGHT", font, 30, new Vector2(0, 80), new Vector2(320, 52), () => uiMgr.OnResumeClicked());
        CreateButton(pause.transform, "Btn_Restart", "RESTART STAGE", font, 26, new Vector2(0, 15), new Vector2(320, 48), () => uiMgr.OnRestartClicked());
        Button pauseMusicBtn = CreateButton(pause.transform, "Btn_PauseMusic", "🎵 MUSIC: ON", font, 24, new Vector2(0, -45), new Vector2(320, 48), () => uiMgr.ToggleMusic(), new Color(0.2f, 0.75f, 0.35f));
        uiMgr.pauseMusicToggleBtn = pauseMusicBtn;
        uiMgr.pauseMusicBtnText = pauseMusicBtn.GetComponentInChildren<Text>();
        CreateButton(pause.transform, "Btn_Menu", "MAIN MENU", font, 26, new Vector2(0, -105), new Vector2(320, 48), () => uiMgr.OnMainMenuClicked());
        CreateButton(pause.transform, "Btn_PauseQuit", "QUIT GAME", font, 24, new Vector2(0, -165), new Vector2(320, 48), () => uiMgr.OnQuitClicked());
        pause.SetActive(false);

        // 6. Victory Panel
        GameObject victory = CreatePanel(canvasObj.transform, "Victory_Panel", new Color(0.08f, 0.12f, 0.05f, 0.95f));
        uiMgr.victoryPanel = victory;
        uiMgr.victoryTitleText = CreateText(victory.transform, "VicTitle", "KNOCKOUT VICTORY!!", font, 64, FontStyle.BoldAndItalic, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(0, 190), new Vector2(850, 90), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.victorySubtitleText = CreateText(victory.transform, "VicSub", "You humiliated the competition in slapstick glory!", font, 24, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 115), new Vector2(800, 50), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        uiMgr.victoryRewardText = CreateText(victory.transform, "VicReward", "+100 Coins | +200 XP", font, 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.yellow, new Vector2(0, 55), new Vector2(700, 40), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        Button nxtBtn = CreateButton(victory.transform, "Btn_NextStage", "NEXT STAGE", font, 30, new Vector2(0, -15), new Vector2(360, 56), () => uiMgr.OnNextStageClicked(), new Color(0.2f, 0.75f, 0.35f));
        uiMgr.nextStageButtonText = nxtBtn.GetComponentInChildren<Text>();

        CreateButton(victory.transform, "Btn_SharePic", "SHARE VICTORY PHOTO", font, 24, new Vector2(0, -78), new Vector2(360, 48), () => uiMgr.OnShareVictoryClicked());
        CreateButton(victory.transform, "Btn_VicMenu", "MAIN MENU", font, 24, new Vector2(0, -138), new Vector2(360, 48), () => uiMgr.OnMainMenuClicked());
        CreateButton(victory.transform, "Btn_VicQuit", "QUIT GAME", font, 24, new Vector2(0, -198), new Vector2(360, 48), () => uiMgr.OnQuitClicked());
        victory.SetActive(false);

        // 7. Game Over Panel
        GameObject over = CreatePanel(canvasObj.transform, "GameOver_Panel", new Color(0.18f, 0.05f, 0.05f, 0.94f));
        uiMgr.gameOverPanel = over;
        CreateText(over.transform, "OverTitle", "OUT FOR THE COUNT!", font, 68, FontStyle.Bold, TextAnchor.MiddleCenter, Color.red, new Vector2(0, 150), new Vector2(750, 90), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateButton(over.transform, "Btn_Retry", "TRY AGAIN", font, 30, new Vector2(0, 30), new Vector2(300, 55), () => uiMgr.OnRestartClicked());
        CreateButton(over.transform, "Btn_OverMenu", "MAIN MENU", font, 26, new Vector2(0, -35), new Vector2(300, 50), () => uiMgr.OnMainMenuClicked());
        CreateButton(over.transform, "Btn_OverQuit", "QUIT GAME", font, 24, new Vector2(0, -100), new Vector2(300, 50), () => uiMgr.OnQuitClicked());
        over.SetActive(false);

        // 8. Settings Panel
        GameObject settings = CreatePanel(canvasObj.transform, "Settings_Panel", new Color(0.1f, 0.1f, 0.15f, 0.96f));
        uiMgr.settingsPanel = settings;
        CreateText(settings.transform, "SetTitle", "SETTINGS & AUDIO", font, 52, FontStyle.Bold, TextAnchor.MiddleCenter, Color.yellow, new Vector2(0, 230), new Vector2(700, 70), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateText(settings.transform, "DiffLabel", "Select Difficulty:", font, 26, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 150), new Vector2(400, 36), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateButton(settings.transform, "Btn_Easy", "EASY (Casual Fun)", font, 22, new Vector2(0, 95), new Vector2(300, 45), () => uiMgr.OnDifficultyChanged(0));
        CreateButton(settings.transform, "Btn_Normal", "NORMAL (Standard Brawler)", font, 22, new Vector2(0, 40), new Vector2(300, 45), () => uiMgr.OnDifficultyChanged(1));
        CreateButton(settings.transform, "Btn_Hard", "HARD (Punch-Out Master)", font, 22, new Vector2(0, -15), new Vector2(300, 45), () => uiMgr.OnDifficultyChanged(2));

        CreateText(settings.transform, "MusicLabel", "Background Music:", font, 26, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, new Vector2(0, -75), new Vector2(400, 36), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        Button setMusicBtn = CreateButton(settings.transform, "Btn_SettingsMusic", "🎵 MUSIC: ON", font, 24, new Vector2(0, -125), new Vector2(300, 50), () => uiMgr.ToggleMusic(), new Color(0.2f, 0.75f, 0.35f));
        uiMgr.settingsMusicToggleBtn = setMusicBtn;
        uiMgr.settingsMusicBtnText = setMusicBtn.GetComponentInChildren<Text>();

        CreateButton(settings.transform, "Btn_CloseSet", "BACK", font, 24, new Vector2(0, -200), new Vector2(240, 50), () => uiMgr.OnCloseSettingsClicked());
        settings.SetActive(false);

        return uiMgr;
    }

    private static void SetupEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = panel.AddComponent<Image>();
        img.color = color;
        return panel;
    }

    private static GameObject CreateImage(Transform parent, string name, Color color, Vector2 pos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize, FontStyle style, TextAnchor align, Color color, Vector2 pos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = font;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.alignment = align;
        txt.color = color;
        txt.raycastTarget = false;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 0.85f);
        outline.effectDistance = new Vector2(2, -2);

        return txt;
    }

    private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, Color? btnColor = null)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Color baseColor = btnColor ?? new Color(0.92f, 0.45f, 0.15f); // Punchy cartoon orange
        Image img = btnObj.AddComponent<Image>();
        img.color = baseColor;
        img.raycastTarget = true;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.25f);
        btn.colors = colors;

        if (onClick != null) btn.onClick.AddListener(onClick);

        // Label
        CreateText(btnObj.transform, "Label", label, font, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size, Vector2.zero, Vector2.one);

        return btn;
    }

    private static InputField CreateInputField(Transform parent, string name, string placeholderText, Font font, int fontSize, Vector2 pos, Vector2 size)
    {
        GameObject inputObj = new GameObject(name);
        inputObj.transform.SetParent(parent, false);
        inputObj.transform.localScale = Vector3.one;

        RectTransform rt = inputObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image bg = inputObj.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.15f, 0.22f, 1f);
        bg.raycastTarget = true;

        InputField inputField = inputObj.AddComponent<InputField>();

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(inputObj.transform, false);
        RectTransform textRt = textObj.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(10, 5);
        textRt.offsetMax = new Vector2(-10, -5);
        Text textComp = textObj.AddComponent<Text>();
        textComp.font = font;
        textComp.fontSize = fontSize;
        textComp.color = Color.white;
        textComp.alignment = TextAnchor.MiddleLeft;
        textComp.supportRichText = false;
        textComp.raycastTarget = false;

        GameObject phObj = new GameObject("Placeholder");
        phObj.transform.SetParent(inputObj.transform, false);
        RectTransform phRt = phObj.AddComponent<RectTransform>();
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.offsetMin = new Vector2(10, 5);
        phRt.offsetMax = new Vector2(-10, -5);
        Text phComp = phObj.AddComponent<Text>();
        phComp.font = font;
        phComp.fontSize = fontSize;
        phComp.fontStyle = FontStyle.Italic;
        phComp.color = new Color(0.65f, 0.7f, 0.8f, 0.65f);
        phComp.text = placeholderText;
        phComp.alignment = TextAnchor.MiddleLeft;
        phComp.raycastTarget = false;

        inputField.textComponent = textComp;
        inputField.placeholder = phComp;

        return inputField;
    }

    private static Slider CreateSlider(Transform parent, string name, string labelText, Font font, float min, float max, float defVal, Vector2 pos, UnityEngine.Events.UnityAction onValChange)
    {
        GameObject container = new GameObject(name + "_Container");
        container.transform.SetParent(parent, false);
        RectTransform crt = container.AddComponent<RectTransform>();
        crt.anchoredPosition = pos;
        crt.sizeDelta = new Vector2(400, 50);

        CreateText(container.transform, "Label", labelText, font, 20, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white, new Vector2(0, 18), new Vector2(250, 25), new Vector2(0, 0.5f), new Vector2(0, 0.5f));

        GameObject sliderObj = new GameObject(name);
        sliderObj.transform.SetParent(container.transform, false);
        RectTransform srt = sliderObj.AddComponent<RectTransform>();
        srt.anchoredPosition = new Vector2(0, -10);
        srt.sizeDelta = new Vector2(380, 20);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = defVal;

        // Background
        GameObject bg = CreateImage(sliderObj.transform, "Background", new Color(0.2f, 0.2f, 0.2f), Vector2.zero, new Vector2(380, 16), Vector2.zero, Vector2.one);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fart = fillArea.AddComponent<RectTransform>();
        fart.anchorMin = new Vector2(0, 0.25f);
        fart.anchorMax = new Vector2(1, 0.75f);
        fart.sizeDelta = new Vector2(-20, 0);

        GameObject fill = CreateImage(fillArea.transform, "Fill", new Color(1.0f, 0.75f, 0.1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        slider.fillRect = fill.GetComponent<RectTransform>();

        // Handle Slide Area
        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform hart = handleArea.AddComponent<RectTransform>();
        hart.sizeDelta = new Vector2(-20, 0);
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;

        GameObject handle = CreateImage(handleArea.transform, "Handle", Color.white, Vector2.zero, new Vector2(24, 24), new Vector2(0, 0.5f), new Vector2(0, 0.5f));
        slider.handleRect = handle.GetComponent<RectTransform>();

        if (onValChange != null)
        {
            slider.onValueChanged.AddListener((v) => onValChange());
        }

        return slider;
    }
}
