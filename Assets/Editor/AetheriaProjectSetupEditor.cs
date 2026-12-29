#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aetheria.Audio;
using Aetheria.CameraSystem;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.Maze;
using Aetheria.UI;

namespace Aetheria.EditorTools
{
    /// <summary>
    /// Unity'yi ilk kez kullananlar için Tek Tıkla Kurulum Sihirbazı.
    /// Menüden: Aetheria > 1. Tüm Projeyi ve 3 Bölümü Kur (Tek Tıkla)
    /// 3 bölümün ScriptableObject verilerini, HUD ve menü UI'ını, kamera/ışık kurulumunu ve
    /// oynanmaya hazır MainScene.unity sahnesini otomatik olarak oluşturur.
    /// </summary>
    public static class AetheriaProjectSetupEditor
    {
        private const string LevelsFolder = "Assets/ScriptableObjects/Levels";
        private const string ScenesFolder = "Assets/Scenes";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        [MenuItem("Aetheria/1. Tüm Projeyi ve 3 Bölümü Kur (Tek Tıkla)", false, 1)]
        public static void SetupEntireProject()
        {
            EnsureFolders();
            ConfigureImportedTextures();

            LevelDataSO level1 = CreateOrUpdateLevel1();
            LevelDataSO level2 = CreateOrUpdateLevel2();
            LevelDataSO level3 = CreateOrUpdateLevel3();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildMainScene(new[] { level1, level2, level3 });

            EditorUtility.DisplayDialog(
                "Aetheria: Kurulum Tamamlandı!",
                "3 bölüm, karakter sistemleri, prosedürel sesler ve HUD arayüzü başarıyla kuruldu.\n\n" +
                "Şimdi Unity'nin üst ortasındaki Play (▶) tuşuna basarak hemen oynayabilirsiniz!\n\n" +
                "Kontroller:\n• WASD / Yön Tuşları: Hareket\n• Space / Shift: Fener Atılması (Dash)\n• ESC / P: Duraklat",
                "Harika, Başlayalım!"
            );
        }

        private static void EnsureFolders()
        {
            if (!Directory.Exists(LevelsFolder)) Directory.CreateDirectory(LevelsFolder);
            if (!Directory.Exists(ScenesFolder)) Directory.CreateDirectory(ScenesFolder);
        }

        private static void ConfigureImportedTextures()
        {
            string[] charPaths =
            {
                "Assets/Resources/Art/Characters/Lira.png",
                "Assets/Resources/Art/Characters/AshWisp.png",
                "Assets/Resources/Art/Characters/ThornStalker.png",
                "Assets/Resources/Art/Characters/VoidArbiter.png"
            };

            foreach (string path in charPaths)
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            string[] biomePaths =
            {
                "Assets/Resources/Art/Biomes/Biome1_Wall.png",
                "Assets/Resources/Art/Biomes/Biome1_Floor.png",
                "Assets/Resources/Art/Biomes/Biome2_Wall.png",
                "Assets/Resources/Art/Biomes/Biome2_Floor.png",
                "Assets/Resources/Art/Biomes/Biome3_Wall.png",
                "Assets/Resources/Art/Biomes/Biome3_Floor.png"
            };

            foreach (string path in biomePaths)
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            string[] normalPaths =
            {
                "Assets/Resources/Art/Biomes/Biome1_Wall_Normal.png",
                "Assets/Resources/Art/Biomes/Biome1_Floor_Normal.png",
                "Assets/Resources/Art/Biomes/Biome2_Wall_Normal.png",
                "Assets/Resources/Art/Biomes/Biome2_Floor_Normal.png",
                "Assets/Resources/Art/Biomes/Biome3_Wall_Normal.png",
                "Assets/Resources/Art/Biomes/Biome3_Floor_Normal.png"
            };

            foreach (string path in normalPaths)
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.NormalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static LevelDataSO LoadOrCreateLevelAsset(string path)
        {
            LevelDataSO asset = AssetDatabase.LoadAssetAtPath<LevelDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<LevelDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static LevelDataSO CreateOrUpdateLevel1()
        {
            LevelDataSO lvl = LoadOrCreateLevelAsset($"{LevelsFolder}/Level_01_YosunluTapinak.asset");
            lvl.levelIndex = 1;
            lvl.levelName = "Yosunlu Tapınak";
            lvl.levelSubtitle = "Bölüm 1 • Kadim Taşların Fısıltısı";
            lvl.parTimeSeconds = 75f;

            lvl.wallBaseColor = new Color(0.36f, 0.38f, 0.33f);
            lvl.wallAccentColor = new Color(0.22f, 0.52f, 0.28f); // Zümrüt yosun
            lvl.floorBaseColor = new Color(0.24f, 0.25f, 0.22f);
            lvl.floorAltColor = new Color(0.21f, 0.22f, 0.19f);
            lvl.accentGlowColor = new Color(1.0f, 0.72f, 0.24f);  // Sıcak kehribar meşale
            lvl.ambientLightColor = new Color(0.18f, 0.22f, 0.19f);
            lvl.fogColor = new Color(0.08f, 0.12f, 0.10f);
            lvl.fogDensity = 0.020f;

            lvl.primaryEnemy = EnemyArchetype.AshWisp;
            lvl.enemyPatrolSpeed = 2.5f;
            lvl.enemyChaseSpeed = 3.9f;
            lvl.enemyDetectionRange = 6.2f;
            lvl.tileSize = 2.5f;
            lvl.wallHeight = 2.3f;

            lvl.mapRows = new[]
            {
                "#############",
                "#P..#...S..T#",
                "#.#.#.#####.#",
                "#.#S..#...#.#",
                "#.###.#.#.#.#",
                "#...#...#E..#",
                "###.#####.###",
                "#K..#..S..#X#",
                "#.#.#.###.#D#",
                "#..SE...S...#",
                "#############"
            };

            EditorUtility.SetDirty(lvl);
            return lvl;
        }

        private static LevelDataSO CreateOrUpdateLevel2()
        {
            LevelDataSO lvl = LoadOrCreateLevelAsset($"{LevelsFolder}/Level_02_KristalMahzen.asset");
            lvl.levelIndex = 2;
            lvl.levelName = "Kristal Mahzen";
            lvl.levelSubtitle = "Bölüm 2 • Derin Obsidyen Yankısı";
            lvl.parTimeSeconds = 95f;

            lvl.wallBaseColor = new Color(0.16f, 0.17f, 0.26f);
            lvl.wallAccentColor = new Color(0.16f, 0.76f, 0.88f); // Parlayan cyan kristal şerit
            lvl.floorBaseColor = new Color(0.11f, 0.12f, 0.19f);
            lvl.floorAltColor = new Color(0.09f, 0.10f, 0.16f);
            lvl.accentGlowColor = new Color(0.25f, 0.85f, 1.0f);  // Turkuaz-ametist kristal ışığı
            lvl.ambientLightColor = new Color(0.12f, 0.16f, 0.26f);
            lvl.fogColor = new Color(0.05f, 0.07f, 0.14f);
            lvl.fogDensity = 0.023f;

            lvl.primaryEnemy = EnemyArchetype.ThornStalker;
            lvl.enemyPatrolSpeed = 2.8f;
            lvl.enemyChaseSpeed = 4.3f;
            lvl.enemyDetectionRange = 7.0f;
            lvl.tileSize = 2.5f;
            lvl.wallHeight = 2.5f;

            lvl.mapRows = new[]
            {
                "###############",
                "#P..#..S..#..K#",
                "#.#.#.###.#.#.#",
                "#.#.^.#T#...#.#",
                "#.#####.#.###.#",
                "#S..E...#.^S..#",
                "###.###.###.###",
                "#K..#..B..#..T#",
                "#.#.#.###.#.#.#",
                "#.#S..#.^.#S#X#",
                "#.###.#.###.#D#",
                "#...E..^.S....#",
                "###############"
            };

            EditorUtility.SetDirty(lvl);
            return lvl;
        }

        private static LevelDataSO CreateOrUpdateLevel3()
        {
            LevelDataSO lvl = LoadOrCreateLevelAsset($"{LevelsFolder}/Level_03_AltinHiclikMabedi.asset");
            lvl.levelIndex = 3;
            lvl.levelName = "Altın Hiçlik Mabedi";
            lvl.levelSubtitle = "Bölüm 3 • Mühürcülerin Tahtı";
            lvl.parTimeSeconds = 120f;

            lvl.wallBaseColor = new Color(0.09f, 0.08f, 0.12f);
            lvl.wallAccentColor = new Color(0.92f, 0.72f, 0.22f); // Erimiş altın devre şeridi
            lvl.floorBaseColor = new Color(0.07f, 0.06f, 0.10f);
            lvl.floorAltColor = new Color(0.10f, 0.08f, 0.13f);
            lvl.accentGlowColor = new Color(0.95f, 0.24f, 0.48f); // Kızıl-mor astral parıltı
            lvl.ambientLightColor = new Color(0.18f, 0.12f, 0.20f);
            lvl.fogColor = new Color(0.05f, 0.03f, 0.08f);
            lvl.fogDensity = 0.024f;

            lvl.primaryEnemy = EnemyArchetype.VoidArbiter;
            lvl.enemyPatrolSpeed = 3.1f;
            lvl.enemyChaseSpeed = 4.7f;
            lvl.enemyDetectionRange = 7.8f;
            lvl.tileSize = 2.5f;
            lvl.wallHeight = 2.7f;

            lvl.mapRows = new[]
            {
                "#################",
                "#P..#.^.S...#..K#",
                "#.#.#.#####.#.#.#",
                "#.#S..#T..#...#.#",
                "#.###.###.###.#.#",
                "#...E.^.#...B..S#",
                "###.###.#.###.###",
                "#K..#...S.^.#..T#",
                "#.#.#.##.##.#.#.#",
                "#.#.^.#...#...#.#",
                "#.###.#.#.#.#####",
                "#S..B...#...E.#X#",
                "###.#####.#####D#",
                "#K....S..^..S...#",
                "#################"
            };

            EditorUtility.SetDirty(lvl);
            return lvl;
        }

        private static void BuildMainScene(LevelDataSO[] levels)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Kamera + CameraRig
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            UnityEngine.Camera cam = camObj.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 46f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.10f, 0.09f);
            camObj.AddComponent<AudioListener>();
            CameraRig cameraRig = camObj.AddComponent<CameraRig>();

            // 2. Yumuşak Yönlü Işık (Rim Light)
            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.86f, 0.90f, 1.0f);
            dirLight.intensity = 0.95f;
            dirLight.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            // 3. Sistemler (GameManager, MazeGenerator, ProceduralSFX, GameJuiceManager)
            GameObject systemsObj = new GameObject("GameSystems");
            GameManager gm = systemsObj.AddComponent<GameManager>();
            MazeGenerator mazeGen = systemsObj.AddComponent<MazeGenerator>();
            systemsObj.AddComponent<ProceduralSFX>();
            systemsObj.AddComponent<GameJuiceManager>();
            systemsObj.AddComponent<EagleVisionController>();

            gm.levels = levels;
            gm.mazeGenerator = mazeGen;
            gm.cameraRig = cameraRig;

            // 4. EventSystem (UI tıklamaları için zorunlu)
            GameObject eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            eventSys.AddComponent<StandaloneInputModule>();

            // 5. Canvas + HUD + Tüm Menüler
            UIManager uiManager = BuildUICanvas(gm);
            gm.uiManager = uiManager;

            // Sahneyi kaydet ve Build Settings'e ekle
            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }

        private static UIManager BuildUICanvas(GameManager gm)
        {
            GameObject canvasObj = new GameObject("Aetheria_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            UIManager ui = canvasObj.AddComponent<UIManager>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Color panelDark = new Color(0.06f, 0.08f, 0.13f, 0.88f);
            Color hudCard = new Color(0.07f, 0.09f, 0.15f, 0.78f);
            Color goldAccent = new Color(0.95f, 0.78f, 0.34f, 1f);
            Color cyanAccent = new Color(0.28f, 0.90f, 0.98f, 1f);
            Color buttonBg = new Color(0.16f, 0.30f, 0.54f, 1f);

            // Hasar Flash Katmanı (En altta, tıklamayı engellemez)
            GameObject flashObj = CreatePanel("DamageFlashOverlay", canvasObj.transform, new Color(0.88f, 0.12f, 0.22f, 0f));
            Image flashImg = flashObj.GetComponent<Image>();
            flashImg.raycastTarget = false;
            ui.damageFlashOverlay = flashImg;

            // ================= HUD PANELİ (Güvenli Kenar Boşluklarıyla) =================
            GameObject hud = CreatePanel("HUD_Panel", canvasObj.transform, new Color(0, 0, 0, 0));
            hud.GetComponent<Image>().raycastTarget = false;
            ui.hudPanel = hud;

            // Sol Üst Kart: Bölüm Başlığı, Can, Anahtar, Aether
            GameObject topLeft = CreateAnchoredBox("TopLeftStats", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(460, 165), hudCard);
            ui.levelTitleText = CreateText("LevelTitle", topLeft.transform, font, "YOSUNLU TAPINAK  •  BÖLÜM 1/3", 22, goldAccent, TextAnchor.UpperLeft, new Vector2(20, -16), new Vector2(420, 32));
            ui.healthText = CreateText("HealthText", topLeft.transform, font, "CAN: ♥ ♥ ♥", 24, new Color(1f, 0.42f, 0.48f), TextAnchor.MiddleLeft, new Vector2(20, -56), new Vector2(420, 32));
            ui.keysText = CreateText("KeysText", topLeft.transform, font, "ANAHTAR: 0 / 1", 21, goldAccent, TextAnchor.MiddleLeft, new Vector2(20, -94), new Vector2(210, 30));
            ui.shardsText = CreateText("ShardsText", topLeft.transform, font, "AETHER: 0 / 6", 21, cyanAccent, TextAnchor.MiddleLeft, new Vector2(230, -94), new Vector2(210, 30));

            // Dash Barı (Sol üst kartın altı)
            CreateText("DashLabel", topLeft.transform, font, "FENER ATILMASI [SPACE]", 15, new Color(0.82f, 0.86f, 0.92f), TextAnchor.MiddleLeft, new Vector2(20, -130), new Vector2(200, 24));
            GameObject dashBg = CreateAnchoredBox("DashBarBg", topLeft.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(220, -134), new Vector2(215, 16), new Color(0.15f, 0.18f, 0.25f, 1f));
            GameObject dashFillObj = new GameObject("DashBarFill");
            dashFillObj.transform.SetParent(dashBg.transform, false);
            Image dashFill = dashFillObj.AddComponent<Image>();
            dashFill.color = goldAccent;
            dashFill.type = Image.Type.Filled;
            dashFill.fillMethod = Image.FillMethod.Horizontal;
            RectTransform dfRt = dashFill.rectTransform;
            dfRt.anchorMin = Vector2.zero;
            dfRt.anchorMax = Vector2.one;
            dfRt.offsetMin = Vector2.zero;
            dfRt.offsetMax = Vector2.zero;
            ui.dashFillImage = dashFill;

            // Sağ Üst Kart: Skor ve Süre
            GameObject topRight = CreateAnchoredBox("TopRightStats", hud.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(270, 96), hudCard);
            ui.scoreText = CreateText("ScoreText", topRight.transform, font, "SKOR: 0", 24, Color.white, TextAnchor.MiddleRight, new Vector2(20, -14), new Vector2(230, 34));
            ui.timerText = CreateText("TimerText", topRight.transform, font, "00:00", 22, cyanAccent, TextAnchor.MiddleRight, new Vector2(20, -52), new Vector2(230, 32));

            // Sağ Alt Kart: Canlı HUD Minimap (Güvenli Kenar Boşluklu)
            GameObject minimapCard = CreateAnchoredBox("MinimapCard", hud.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(220, 238), hudCard);
            minimapCard.GetComponent<Image>().raycastTarget = false;
            Text minimapTitle = CreateText("MinimapTitle", minimapCard.transform, font, "HARİTA", 16, goldAccent, TextAnchor.MiddleCenter, new Vector2(12, -8), new Vector2(196, 24));
            minimapTitle.raycastTarget = false;

            GameObject minimapImgObj = new GameObject("MinimapRawImage");
            minimapImgObj.transform.SetParent(minimapCard.transform, false);
            RawImage minimapRaw = minimapImgObj.AddComponent<RawImage>();
            minimapRaw.color = new Color(0.08f, 0.10f, 0.16f, 1f);
            minimapRaw.raycastTarget = false;
            RectTransform mmRt = minimapRaw.rectTransform;
            mmRt.anchorMin = new Vector2(0.5f, 0f);
            mmRt.anchorMax = new Vector2(0.5f, 0f);
            mmRt.pivot = new Vector2(0.5f, 0f);
            mmRt.anchoredPosition = new Vector2(0f, 12f);
            mmRt.sizeDelta = new Vector2(192f, 192f);

            MinimapController minimapCtrl = minimapCard.AddComponent<MinimapController>();
            minimapCtrl.minimapImage = minimapRaw;
            gm.minimapController = minimapCtrl;
            if (gm.mazeGenerator != null)
            {
                gm.mazeGenerator.minimapController = minimapCtrl;
            }

            // Mobil Dokunmatik Kontroller (Açılıp Kapatılabilir Overlay + Sağ Üst Toggle Butonu)
            MobileTouchControls touchCtrl = hud.AddComponent<MobileTouchControls>();
            gm.mobileTouchControls = touchCtrl;

            GameObject touchToggleObj = CreateAnchoredBox("TouchToggleButton", hud.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -148), new Vector2(210, 38), new Color(0.12f, 0.16f, 0.26f, 0.85f));
            Button touchToggleBtn = touchToggleObj.AddComponent<Button>();
            Text touchToggleTxt = CreateCenteredText("TouchToggleLabel", touchToggleObj.transform, font, "DOKUNMATİK: KAPALI", 15, new Color(0.86f, 0.90f, 0.96f), Vector2.zero, new Vector2(200, 34));
            touchToggleTxt.raycastTarget = false;
            touchCtrl.toggleButtonLabel = touchToggleTxt;
            UnityEventTools.AddPersistentListener(touchToggleBtn.onClick, touchCtrl.ToggleControls);

            GameObject touchOverlay = CreatePanel("MobileTouch_Overlay", hud.transform, new Color(0f, 0f, 0f, 0f));
            touchOverlay.GetComponent<Image>().raycastTarget = false;
            touchCtrl.controlsRoot = touchOverlay;

            // Sol Alt: Sanal Analog (Virtual Thumbstick)
            GameObject stickBgObj = CreateAnchoredBox("VirtualThumbstick", touchOverlay.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 56), new Vector2(180, 180), new Color(0.08f, 0.11f, 0.18f, 0.58f));
            GameObject stickHandleObj = CreateAnchoredBox("ThumbstickHandle", stickBgObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74, 74), new Color(0.95f, 0.78f, 0.34f, 0.82f));
            stickHandleObj.GetComponent<Image>().raycastTarget = false;

            VirtualThumbstick thumbstick = stickBgObj.AddComponent<VirtualThumbstick>();
            thumbstick.background = stickBgObj.GetComponent<RectTransform>();
            thumbstick.handle = stickHandleObj.GetComponent<RectTransform>();
            thumbstick.maxRadius = 64f;
            touchCtrl.thumbstick = thumbstick;

            // Sağ Alt (Minimap'in solunda, çakışmadan): Dokunmatik Dash Butonu
            GameObject touchDashObj = CreateAnchoredBox("TouchDashButton", touchOverlay.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-284, 56), new Vector2(128, 128), new Color(0.16f, 0.32f, 0.56f, 0.78f));
            TouchActionButton touchDashBtn = touchDashObj.AddComponent<TouchActionButton>();
            Text touchDashTxt = CreateCenteredText("TouchDashLabel", touchDashObj.transform, font, "DASH", 24, goldAccent, Vector2.zero, new Vector2(120, 44));
            touchDashTxt.raycastTarget = false;
            touchCtrl.dashButton = touchDashBtn;

            // Alt Orta Bildirim (Toast)
            ui.toastText = CreateCenteredText("ToastText", hud.transform, font, "", 28, goldAccent, new Vector2(0, -420), new Vector2(960, 56));

            // ================= BAŞLANGIÇ EKRANI =================
            GameObject title = CreatePanel("Title_Panel", canvasObj.transform, panelDark);
            ui.titlePanel = title;
            CreateCenteredText("TitleLogo", title.transform, font, "AETHERIA", 76, goldAccent, new Vector2(0, 160), new Vector2(900, 100));
            CreateCenteredText("TitleSub", title.transform, font, "KAYIP FENERLERİN LABİRENTİ  •  3 BÖLÜM", 26, cyanAccent, new Vector2(0, 88), new Vector2(900, 44));
            CreateCenteredText("TitleControls", title.transform, font,
                "WASD / Yön Tuşları: Hareket   •   SPACE / SHIFT: Fener Atılması (Dash)\nTüm Rün Anahtarlarını Topla, Gölge Bekçilerinden Kaç ve Çıkış Portalına Ulaş!",
                22, new Color(0.86f, 0.90f, 0.96f), new Vector2(0, -10), new Vector2(1100, 80));

            Button startBtn = CreateButton("StartButton", title.transform, font, "OYUNA BAŞLA", new Vector2(0, -135), new Vector2(320, 68), buttonBg, goldAccent);
            UnityEventTools.AddPersistentListener(startBtn.onClick, gm.StartNewGame);

            // ================= DURAKLATMA MENÜSÜ =================
            GameObject pause = CreatePanel("Pause_Panel", canvasObj.transform, panelDark);
            ui.pausePanel = pause;
            CreateCenteredText("PauseTitle", pause.transform, font, "DURAKLATILDI", 56, goldAccent, new Vector2(0, 120), new Vector2(600, 80));
            Button resumeBtn = CreateButton("ResumeButton", pause.transform, font, "DEVAM ET", new Vector2(0, 10), new Vector2(300, 62), buttonBg, Color.white);
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, gm.TogglePause);
            Button restartPauseBtn = CreateButton("RestartPauseButton", pause.transform, font, "BÖLÜMÜ YENİLE", new Vector2(0, -72), new Vector2(300, 62), new Color(0.25f, 0.28f, 0.36f), Color.white);
            UnityEventTools.AddPersistentListener(restartPauseBtn.onClick, gm.RestartCurrentLevel);

            // ================= BÖLÜM TAMAMLANDI PANELİ =================
            GameObject lvlComplete = CreatePanel("LevelComplete_Panel", canvasObj.transform, panelDark);
            ui.levelCompletePanel = lvlComplete;
            CreateCenteredText("LCTitle", lvlComplete.transform, font, "BÖLÜM TAMAMLANDI!", 56, goldAccent, new Vector2(0, 150), new Vector2(800, 80));
            ui.levelCompleteStatsText = CreateCenteredText("LCStats", lvlComplete.transform, font, "", 26, Color.white, new Vector2(0, 20), new Vector2(700, 140));
            Button nextLvlBtn = CreateButton("NextLevelButton", lvlComplete.transform, font, "SONRAKİ BÖLÜME GEÇ ▶", new Vector2(0, -125), new Vector2(360, 68), buttonBg, goldAccent);
            UnityEventTools.AddPersistentListener(nextLvlBtn.onClick, gm.LoadNextLevel);

            // ================= ZAFER PANELİ (3 BÖLÜM BİTTİ) =================
            GameObject victory = CreatePanel("Victory_Panel", canvasObj.transform, panelDark);
            ui.victoryPanel = victory;
            CreateCenteredText("VictoryTitle", victory.transform, font, "ZAFER!", 68, goldAccent, new Vector2(0, 160), new Vector2(700, 90));
            ui.victoryStatsText = CreateCenteredText("VictoryStats", victory.transform, font, "", 26, cyanAccent, new Vector2(0, 20), new Vector2(800, 160));
            Button playAgainBtn = CreateButton("PlayAgainButton", victory.transform, font, "TEKRAR OYNA", new Vector2(0, -135), new Vector2(320, 68), buttonBg, goldAccent);
            UnityEventTools.AddPersistentListener(playAgainBtn.onClick, gm.StartNewGame);

            // ================= OYUN BİTTİ PANELİ =================
            GameObject gameOver = CreatePanel("GameOver_Panel", canvasObj.transform, panelDark);
            ui.gameOverPanel = gameOver;
            CreateCenteredText("GameOverTitle", gameOver.transform, font, "FENER SÖNDÜ", 62, new Color(1f, 0.35f, 0.42f), new Vector2(0, 120), new Vector2(700, 86));
            CreateCenteredText("GameOverSub", gameOver.transform, font, "Gölge Bekçileri Lira'yı yakaladı. Tekrar dene!", 24, Color.white, new Vector2(0, 35), new Vector2(760, 48));
            Button retryBtn = CreateButton("RetryButton", gameOver.transform, font, "TEKRAR DENE", new Vector2(0, -80), new Vector2(320, 66), buttonBg, goldAccent);
            UnityEventTools.AddPersistentListener(retryBtn.onClick, gm.RestartCurrentLevel);

            return ui;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateAnchoredBox(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, Color color, TextAnchor align, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = FontStyle.Bold;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static Text CreateCenteredText(string name, Transform parent, Font font, string content, int fontSize, Color color, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontStyle = FontStyle.Bold;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static Button CreateButton(string name, Transform parent, Font font, string label, Vector2 pos, Vector2 size, Color bgColor, Color textColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();

            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text txt = CreateCenteredText("Label", go.transform, font, label, 24, textColor, Vector2.zero, size);
            txt.raycastTarget = false;
            return btn;
        }
    }
}
#endif
