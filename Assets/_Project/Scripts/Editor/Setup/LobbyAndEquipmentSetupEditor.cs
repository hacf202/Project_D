#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Project_D.Combat;
using Project_D.Core;
using Project_D.Dungeon.Interactions;
using Project_D.Meta;
using Project_D.UI;

namespace Project_D.EditorTools
{
    public static class LobbyAndEquipmentSetupEditor
    {
        private const string GOLD_COIN_PATH = "Assets/_Project/Art/UI/Currency/GoldCoin_icon.png";
        private const string BLACKSMITH_STRIP_PATH = "Assets/_Project/Art/Characters/NPCs/Blacksmith/Blacksmith_idle_strip.png";
        private const string BLACKSMITH_IDLE01_PATH = "Assets/_Project/Art/Characters/NPCs/Blacksmith/Blacksmith_idle_01.png";
        private const string BLACKSMITH_HAMMER_PATH = "Assets/_Project/Art/Characters/NPCs/Blacksmith/Blacksmith_hammer.png";
        private const string GATE_STRIP_PATH = "Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_strip.png";
        private const string GATE_IDLE01_PATH = "Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_01.png";

        private const string EQUIP_ART_DIR = "Assets/_Project/Art/UI/Equipment";
        private const string MENU_BG_PATH = "Assets/_Project/Art/UI/MainMenu/MainMenu_Background.png";
        private const string MENU_LOGO_FRAME_PATH = "Assets/_Project/Art/UI/MainMenu/MainMenu_LogoFrame.png";
        private const string MENU_BTN_PRIMARY_PATH = "Assets/_Project/Art/UI/MainMenu/MainMenu_BtnPrimary.png";
        private const string MENU_BTN_SECONDARY_PATH = "Assets/_Project/Art/UI/MainMenu/MainMenu_BtnSecondary.png";
        private const string MENU_PANEL_FRAME_PATH = "Assets/_Project/Art/UI/MainMenu/MainMenu_PanelFrame.png";

        private const string EQUIPMENT_RES_DIR = "Assets/_Project/Resources/Equipment";
        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string JOYSTICK_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Controls/JoystickTouchZone.prefab";

        private const string MAIN_MENU_SCENE_PATH = "Assets/Scenes/MainMenu.unity";
        private const string LOBBY_SCENE_PATH = "Assets/Scenes/Lobby.unity";
        private const string DUNGEON_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
        private const string ROBOTO_FONT_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";
        private const string SEGOE_FONT_PATH = "Assets/_Project/Fonts/SegoeUI SDF.asset";
        private const string MINION_DB_PATH = "Assets/_Project/ScriptableObjects/Minions/MinionDatabase.asset";

        // Unified Dark Dungeon Palette
        private static readonly Color COL_INDIGO_DEEP = new Color(0.11f, 0.10f, 0.16f, 1f);
        private static readonly Color COL_INDIGO_MID = new Color(0.16f, 0.15f, 0.23f, 1f);
        private static readonly Color COL_GOLD_HI = new Color(0.99f, 0.93f, 0.60f, 1f);
        private static readonly Color COL_GOLD = new Color(0.95f, 0.81f, 0.36f, 1f);
        private static readonly Color COL_PURPLE_GLOW = new Color(0.78f, 0.58f, 0.96f, 1f);
        private static readonly Color COL_OFF_WHITE = new Color(0.92f, 0.91f, 0.96f, 1f);
        private static readonly Color COL_DARK_INK = new Color(0.12f, 0.09f, 0.16f, 1f);

        [MenuItem("Project_D/Scenes/Setup Lobby & Equipment System", false, 26)]
        public static void SetupAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string previousScenePath = SceneManager.GetActiveScene().path;

            try
            {
                ConfigureAllPixelArtSprites();
                float dungeonCamSize = ReadDungeonCameraOrthoSize();
                EquipmentDatabaseSO database = CreateOrUpdateEquipmentAssets();
                BuildLobbyScene(database, dungeonCamSize);
                UpdateMainMenuScene();
                UpdateDungeonScene();
                UpdateBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("<color=green><b>[SETUP COMPLETE]</b></color> Đã hoàn tất MainMenu Dark Dungeon, 12 trang bị 4 bậc, Scene Lobby & UI Shop 4 Tab / Inventory cuộn dọc!");
                EditorUtility.DisplayDialog(
                    "Setup Hoàn Tất",
                    "Đã hoàn tất cấu hình:\n" +
                    "- Giao diện MainMenu Dark Dungeon Pixel Art + đồng bộ Settings\n" +
                    "- 12 Equipment SO (4 bậc: Trắng 50G, Xanh 100G, Tím 200G, Vàng 500G) + luật mua tuần tự\n" +
                    "- Scene Lobby.unity (Camera cao như Dungeon, Shop 4 Tab, Inventory ScrollView)\n" +
                    "- Cập nhật InGame.unity và Build Settings.",
                    "OK");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }
        }

        public static void RebuildInventoryAndMergeUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RebuildUI] Vui lòng tắt Play Mode trước khi cập nhật UI.");
                return;
            }

            string previousScenePath = SceneManager.GetActiveScene().path;
            try
            {
                // 1. InGame.unity: Rebuild InventoryPanel + MinionMergePanelModal
                if (File.Exists(DUNGEON_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(DUNGEON_SCENE_PATH, OpenSceneMode.Single);
                    Canvas canvas = FindScreenSpaceCanvas() ?? Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
                    if (canvas != null)
                    {
                        RebuildInventoryOnCanvas(canvas.transform);
                        BuildOrUpgradeMergePanelModal(canvas.transform);
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }

                // 2. Lobby.unity: Rebuild InventoryPanel
                if (File.Exists(LOBBY_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(LOBBY_SCENE_PATH, OpenSceneMode.Single);
                    Canvas canvas = FindScreenSpaceCanvas() ?? Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
                    if (canvas != null)
                    {
                        RebuildInventoryOnCanvas(canvas.transform);
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }

                // 3. GameCanvas.prefab: Sync both if present
                string canvasPrefabPath = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
                if (File.Exists(canvasPrefabPath))
                {
                    var root = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
                    try
                    {
                        RebuildInventoryOnCanvas(root.transform);
                        BuildOrUpgradeMergePanelModal(root.transform);
                        PrefabUtility.SaveAsPrefabAsset(root, canvasPrefabPath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("<color=green><b>[REBUILD UI]</b></color> Đã cập nhật xong InventoryPanel và MinionMergePanelModal!");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }
        }

        private static void RebuildInventoryOnCanvas(Transform canvasTransform)
        {
            if (canvasTransform == null) return;

            Transform existingInv = FindChildByNameRecursive(canvasTransform, "InventoryPanel");
            Transform targetParent = existingInv != null ? existingInv.parent : (canvasTransform.Find("[Modals & Detail]") ?? canvasTransform);
            int siblingIdx = existingInv != null ? existingInv.GetSiblingIndex() : -1;
            if (existingInv != null)
            {
                Object.DestroyImmediate(existingInv.gameObject);
            }

            BuildInventoryPanel(targetParent);
            Transform rebuilt = targetParent.Find("InventoryPanel");
            if (rebuilt != null && siblingIdx >= 0)
            {
                rebuilt.SetSiblingIndex(siblingIdx);
            }
        }

        public static void ApplyMainMenuThemeOnly()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string previousScenePath = SceneManager.GetActiveScene().path;
            try
            {
                ConfigureMainMenuSprites();
                UpdateMainMenuScene();
                AssetDatabase.SaveAssets();
                Debug.Log("<color=green><b>[MAINMENU THEME APPLIED]</b></color> Đã cập nhật giao diện Dark Dungeon Pixel Art cho MainMenu.unity!");
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }
        }

        // =====================================================================
        // 1. PIXEL ART IMPORT SETTINGS & SLICING
        // =====================================================================

        private static void ConfigureAllPixelArtSprites()
        {
            ConfigureSingleSprite(GOLD_COIN_PATH, 32f);
            ConfigureSingleSprite(BLACKSMITH_IDLE01_PATH, 32f);
            ConfigureSingleSprite(BLACKSMITH_HAMMER_PATH, 32f);
            ConfigureSingleSprite(GATE_IDLE01_PATH, 16f);

            string[] types = { "Sword", "Armor", "Boots" };
            string[] tiers = { "Common", "Rare", "Epic", "Legendary" };
            foreach (string type in types)
            {
                ConfigureSingleSprite($"{EQUIP_ART_DIR}/Equip_{type}.png", 32f);
                foreach (string tier in tiers)
                {
                    ConfigureSingleSprite($"{EQUIP_ART_DIR}/Equip_{type}_{tier}.png", 32f);
                }
            }

            ConfigureStripSprite(BLACKSMITH_STRIP_PATH, 32, 32, 4, 32f, "Blacksmith_idle");
            ConfigureStripSprite(GATE_STRIP_PATH, 42, 54, 4, 16f, "LobbyGate_idle");

            ConfigureMainMenuSprites();
        }

        private static void ConfigureMainMenuSprites()
        {
            ConfigureSingleSprite(MENU_BG_PATH, 32f);
            ConfigureSingleSprite(MENU_LOGO_FRAME_PATH, 32f, new Vector4(10f, 10f, 10f, 10f));
            ConfigureSingleSprite(MENU_BTN_PRIMARY_PATH, 32f, new Vector4(8f, 8f, 8f, 8f));
            ConfigureSingleSprite(MENU_BTN_SECONDARY_PATH, 32f, new Vector4(8f, 8f, 8f, 8f));
            ConfigureSingleSprite(MENU_PANEL_FRAME_PATH, 32f, new Vector4(12f, 12f, 12f, 12f));
        }

        private static void ConfigureSingleSprite(string assetPath, float ppu, Vector4? border = null)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Setup] Không tìm thấy texture: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            if (border.HasValue)
            {
                importer.spriteBorder = border.Value;
            }
            importer.SaveAndReimport();
        }

        private static void ConfigureStripSprite(string assetPath, int cellW, int cellH, int frameCount, float ppu, string prefix)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Setup] Không tìm thấy strip texture: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

#pragma warning disable 0618
            var metas = new SpriteMetaData[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{prefix}_{i}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f)
                };
            }
            importer.spritesheet = metas;
#pragma warning restore 0618

            importer.SaveAndReimport();
        }

        private static Sprite[] LoadStripSprites(string assetPath)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s) list.Add(s);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        // =====================================================================
        // 2. 12 TIERED EQUIPMENT SCRIPTABLEOBJECTS & DATABASE
        // =====================================================================

        private static EquipmentDatabaseSO CreateOrUpdateEquipmentAssets()
        {
            EnsureFolder(EQUIPMENT_RES_DIR);
            var allItems = new List<EquipmentDataSO>(12);

            // --- COMMON (TRẮNG - 50G) ---
            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Sword_Common.asset",
                "equip_sword_common", "Kiếm Thép", "Thanh kiếm thép rèn chuẩn của thợ rèn.",
                EquipmentSlot.Weapon, EquipmentRarity.Common, LoadEquipSprite("Sword", "Common"),
                50, flatDamage: 5, hpPercent: 0f, spdPercent: 0f, requiredPrevId: ""));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Armor_Common.asset",
                "equip_armor_common", "Giáp Sắt", "Giáp ngực sắt cơ bản bảo vệ sinh lực.",
                EquipmentSlot.Armor, EquipmentRarity.Common, LoadEquipSprite("Armor", "Common"),
                50, flatDamage: 0, hpPercent: 0.10f, spdPercent: 0f, requiredPrevId: ""));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Boots_Common.asset",
                "equip_boots_common", "Giày Chiến", "Đôi ủng da bọc mũi thép linh hoạt.",
                EquipmentSlot.Boots, EquipmentRarity.Common, LoadEquipSprite("Boots", "Common"),
                50, flatDamage: 0, hpPercent: 0f, spdPercent: 0.15f, requiredPrevId: ""));

            // --- RARE (XANH - 100G) ---
            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Sword_Rare.asset",
                "equip_sword_rare", "Kiếm Lam Ngọc", "Lưỡi kiếm tôi luyện tinh thể lam sắc bén.",
                EquipmentSlot.Weapon, EquipmentRarity.Rare, LoadEquipSprite("Sword", "Rare"),
                100, flatDamage: 12, hpPercent: 0f, spdPercent: 0f, requiredPrevId: "equip_sword_common"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Armor_Rare.asset",
                "equip_armor_rare", "Giáp Lam Ngọc", "Giáp hợp kim lam tăng mạnh sức bền.",
                EquipmentSlot.Armor, EquipmentRarity.Rare, LoadEquipSprite("Armor", "Rare"),
                100, flatDamage: 0, hpPercent: 0.25f, spdPercent: 0f, requiredPrevId: "equip_armor_common"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Boots_Rare.asset",
                "equip_boots_rare", "Giày Lam Ngọc", "Ủng nhẹ khảm lam giúp bước chạy thanh thoát.",
                EquipmentSlot.Boots, EquipmentRarity.Rare, LoadEquipSprite("Boots", "Rare"),
                100, flatDamage: 0, hpPercent: 0f, spdPercent: 0.25f, requiredPrevId: "equip_boots_common"));

            // --- EPIC (TÍM - 200G) ---
            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Sword_Epic.asset",
                "equip_sword_epic", "Kiếm Tinh Thể", "Kiếm khắc lõi năng lượng tím hầm ngục.",
                EquipmentSlot.Weapon, EquipmentRarity.Epic, LoadEquipSprite("Sword", "Epic"),
                200, flatDamage: 25, hpPercent: 0f, spdPercent: 0f, requiredPrevId: "equip_sword_rare"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Armor_Epic.asset",
                "equip_armor_epic", "Giáp Tinh Thể", "Giáp tinh thể tím gia cố sinh lực vượt trội.",
                EquipmentSlot.Armor, EquipmentRarity.Epic, LoadEquipSprite("Armor", "Epic"),
                200, flatDamage: 0, hpPercent: 0.45f, spdPercent: 0f, requiredPrevId: "equip_armor_rare"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Boots_Epic.asset",
                "equip_boots_epic", "Giày Tinh Thể", "Ủng cánh tinh thể tăng tốc độ né đòn.",
                EquipmentSlot.Boots, EquipmentRarity.Epic, LoadEquipSprite("Boots", "Epic"),
                200, flatDamage: 0, hpPercent: 0f, spdPercent: 0.40f, requiredPrevId: "equip_boots_rare"));

            // --- LEGENDARY (VÀNG - 500G) ---
            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Sword_Legendary.asset",
                "equip_sword_legendary", "Kiếm Hoàng Kim", "Thánh kiếm hoàng kim chém tan mọi tầng ngục.",
                EquipmentSlot.Weapon, EquipmentRarity.Legendary, LoadEquipSprite("Sword", "Legendary"),
                500, flatDamage: 50, hpPercent: 0f, spdPercent: 0f, requiredPrevId: "equip_sword_epic"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Armor_Legendary.asset",
                "equip_armor_legendary", "Giáp Hoàng Kim", "Thánh giáp hoàng kim khảm ngọc lam bất khuất.",
                EquipmentSlot.Armor, EquipmentRarity.Legendary, LoadEquipSprite("Armor", "Legendary"),
                500, flatDamage: 0, hpPercent: 0.80f, spdPercent: 0f, requiredPrevId: "equip_armor_epic"));

            allItems.Add(CreateOrUpdateItem(
                $"{EQUIPMENT_RES_DIR}/Equip_Boots_Legendary.asset",
                "equip_boots_legendary", "Giày Hoàng Kim", "Chiến ủng hoàng kim lướt gió thần tốc.",
                EquipmentSlot.Boots, EquipmentRarity.Legendary, LoadEquipSprite("Boots", "Legendary"),
                500, flatDamage: 0, hpPercent: 0f, spdPercent: 0.60f, requiredPrevId: "equip_boots_epic"));

            string dbPath = $"{EQUIPMENT_RES_DIR}/EquipmentDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<EquipmentDatabaseSO>(dbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<EquipmentDatabaseSO>();
                AssetDatabase.CreateAsset(db, dbPath);
            }

            db.SetItems(allItems);
            EditorUtility.SetDirty(db);
            return db;
        }

        private static Sprite LoadEquipSprite(string type, string tier)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{EQUIP_ART_DIR}/Equip_{type}_{tier}.png");
        }

        private static EquipmentDataSO CreateOrUpdateItem(
            string path,
            string id,
            string displayName,
            string desc,
            EquipmentSlot slot,
            EquipmentRarity rarity,
            Sprite icon,
            int price,
            int flatDamage,
            float hpPercent,
            float spdPercent,
            string requiredPrevId)
        {
            var asset = AssetDatabase.LoadAssetAtPath<EquipmentDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EquipmentDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Configure(id, displayName, desc, slot, icon, price, flatDamage, hpPercent, spdPercent, rarity, requiredPrevId);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // =====================================================================
        // 3. BUILD LOBBY SCENE (SOUL KNIGHT STYLE HUB)
        // =====================================================================

        private static float ReadDungeonCameraOrthoSize()
        {
            if (File.Exists(DUNGEON_SCENE_PATH))
            {
                EditorSceneManager.OpenScene(DUNGEON_SCENE_PATH, OpenSceneMode.Single);
                var mainCam = Camera.main ?? Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
                if (mainCam != null && mainCam.orthographic && mainCam.orthographicSize > 0.5f)
                {
                    Debug.Log($"[Setup] Đọc Camera OrthographicSize từ InGame: {mainCam.orthographicSize}");
                    return mainCam.orthographicSize;
                }
            }
            return 10f;
        }

        private static void BuildLobbyScene(EquipmentDatabaseSO database, float cameraOrthoSize)
        {
            EnsureFolder("Assets/Scenes");
            Scene lobbyScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // MetaProgressionManager
            var metaGo = new GameObject("[MetaProgressionManager]");
            var meta = metaGo.AddComponent<MetaProgressionManager>();
            var metaSo = new SerializedObject(meta);
            metaSo.FindProperty("_database").objectReferenceValue = database;
            metaSo.ApplyModifiedPropertiesWithoutUndo();

            // EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Room Floor & Boundary Walls
            BuildLobbyEnvironment();

            // Player
            GameObject playerObj = SpawnLobbyPlayer();

            // Main Camera + CameraFollow (cao đúng bằng Camera trong Dungeon)
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = cameraOrthoSize;
            cam.backgroundColor = COL_INDIGO_DEEP;
            var camFollow = camGo.AddComponent<CameraFollow>();
            if (playerObj != null)
            {
                var cfSo = new SerializedObject(camFollow);
                var targetProp = cfSo.FindProperty("_target") ?? cfSo.FindProperty("target");
                if (targetProp != null)
                {
                    targetProp.objectReferenceValue = playerObj.transform;
                    cfSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // NPC Blacksmith
            CreateLobbyInteractable(
                "NPC_Blacksmith",
                new Vector3(-3.0f, 0.5f, 0f),
                new Vector3(2.2f, 2.2f, 1f),
                LoadStripSprites(BLACKSMITH_STRIP_PATH),
                AssetDatabase.LoadAssetAtPath<Sprite>(BLACKSMITH_IDLE01_PATH),
                InteractionType.BlacksmithShop,
                "Thợ Rèn (Mua trang bị)",
                new Vector2(1.4f, 1.4f),
                "InGame");

            // Dungeon Gate
            CreateLobbyInteractable(
                "DungeonGate",
                new Vector3(0f, 3.6f, 0f),
                new Vector3(1.15f, 1.15f, 1f),
                LoadStripSprites(GATE_STRIP_PATH),
                AssetDatabase.LoadAssetAtPath<Sprite>(GATE_IDLE01_PATH),
                InteractionType.DungeonGate,
                "Vào Hầm Ngục",
                new Vector2(2.2f, 2.2f),
                "InGame");

            // Lobby UI Canvas (Portrait 1080x1920) — bỏ GoldHUD & InventoryHUDButton (dùng Souls)
            Canvas canvas = CreateRootCanvas("LobbyCanvas");
            BuildInventoryPanel(canvas.transform);
            BuildBlacksmithShopPanel(canvas.transform);

            var joystickPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JOYSTICK_PREFAB_PATH);
            if (joystickPrefab != null)
            {
                var joyObj = (GameObject)PrefabUtility.InstantiatePrefab(joystickPrefab, canvas.transform);
                joyObj.transform.SetAsFirstSibling();
            }

            EditorSceneManager.SaveScene(lobbyScene, LOBBY_SCENE_PATH);
        }

        private static Sprite EnsureSolidTileSprite()
        {
            const string tilePath = "Assets/_Project/Art/Environment/LobbySolidTile.png";
            EnsureFolder("Assets/_Project/Art/Environment");

            if (!File.Exists(tilePath))
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var pixels = new Color32[16 * 16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(tilePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(tilePath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureSingleSprite(tilePath, 16f);
            return AssetDatabase.LoadAssetAtPath<Sprite>(tilePath);
        }

        private static void BuildLobbyEnvironment()
        {
            var envRoot = new GameObject("--- LOBBY ENVIRONMENT ---");
            Sprite solidTile = EnsureSolidTileSprite();

            var floor = new GameObject("LobbyFloor", typeof(SpriteRenderer));
            floor.transform.SetParent(envRoot.transform, false);
            floor.transform.position = new Vector3(0f, 0.5f, 0f);
            floor.transform.localScale = new Vector3(14f, 12f, 1f);
            var floorSr = floor.GetComponent<SpriteRenderer>();
            floorSr.sprite = solidTile;
            floorSr.color = new Color(0.22f, 0.20f, 0.27f, 1f);
            floorSr.sortingOrder = -20;

            var carpet = new GameObject("GatePath", typeof(SpriteRenderer));
            carpet.transform.SetParent(envRoot.transform, false);
            carpet.transform.position = new Vector3(0f, 0.8f, 0f);
            carpet.transform.localScale = new Vector3(2.8f, 8.6f, 1f);
            var carpetSr = carpet.GetComponent<SpriteRenderer>();
            carpetSr.sprite = solidTile;
            carpetSr.color = new Color(0.30f, 0.17f, 0.28f, 1f);
            carpetSr.sortingOrder = -15;

            CreateWall(envRoot.transform, "Wall_Top", new Vector3(0f, 6.9f, 0f), new Vector3(15.6f, 0.8f, 1f), solidTile);
            CreateWall(envRoot.transform, "Wall_Bottom", new Vector3(0f, -5.9f, 0f), new Vector3(15.6f, 0.8f, 1f), solidTile);
            CreateWall(envRoot.transform, "Wall_Left", new Vector3(-7.4f, 0.5f, 0f), new Vector3(0.8f, 13.6f, 1f), solidTile);
            CreateWall(envRoot.transform, "Wall_Right", new Vector3(7.4f, 0.5f, 0f), new Vector3(0.8f, 13.6f, 1f), solidTile);
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Sprite sprite)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.16f, 0.15f, 0.21f, 1f);
            sr.sortingOrder = -10;
        }

        private static GameObject SpawnLobbyPlayer()
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB_PATH);
            if (playerPrefab == null)
            {
                Debug.LogWarning($"[Setup] Không tìm thấy Player.prefab tại {PLAYER_PREFAB_PATH}");
                return null;
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0f, -1.8f, 0f);

            var weapons = player.GetComponentsInChildren<WeaponController>(true);
            for (int i = 0; i < weapons.Length; i++)
            {
                weapons[i].enabled = false;
            }
            return player;
        }

        private static void CreateLobbyInteractable(
            string name,
            Vector3 position,
            Vector3 scale,
            Sprite[] stripFrames,
            Sprite fallbackSprite,
            InteractionType type,
            string promptText,
            Vector2 triggerSize,
            string targetSceneName)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(InteractionPoint));
            go.transform.position = position;
            go.transform.localScale = scale;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = (stripFrames != null && stripFrames.Length > 0) ? stripFrames[0] : fallbackSprite;
            sr.sortingOrder = 5;

            if (stripFrames != null && stripFrames.Length > 1)
            {
                var anim = go.AddComponent<SimpleSpriteStripAnimator>();
                anim.Configure(stripFrames, 5f, true);
            }

            var col = go.GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = triggerSize;
            col.offset = new Vector2(0f, 0.5f);

            var interact = go.GetComponent<InteractionPoint>();
            interact.Configure(type, promptText, oneTimeUse: false, targetSceneName: targetSceneName);
        }

        // =====================================================================
        // 4. DARK DUNGEON PIXEL ART MAIN MENU THEME + DUNGEON SCENE UPDATES
        // =====================================================================

        private static void UpdateMainMenuScene()
        {
            if (!File.Exists(MAIN_MENU_SCENE_PATH)) return;

            Scene scene = EditorSceneManager.OpenScene(MAIN_MENU_SCENE_PATH, OpenSceneMode.Single);

            // Camera background
            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            if (cam != null)
            {
                cam.backgroundColor = COL_INDIGO_DEEP;
                EditorUtility.SetDirty(cam);
            }

            var menuUi = Object.FindAnyObjectByType<MainMenuUI>(FindObjectsInactive.Include);
            if (menuUi == null)
            {
                EditorSceneManager.SaveScene(scene);
                return;
            }

            var so = new SerializedObject(menuUi);
            var sceneProp = so.FindProperty("_gameplaySceneName");
            if (sceneProp != null)
            {
                sceneProp.stringValue = "Lobby";
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_BG_PATH);
            Sprite logoFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_LOGO_FRAME_PATH);
            Sprite btnPrimarySprite = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_BTN_PRIMARY_PATH);
            Sprite btnSecondarySprite = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_BTN_SECONDARY_PATH);
            Sprite panelFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_PANEL_FRAME_PATH);

            Canvas rootCanvas = FindScreenSpaceCanvas() ?? Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            if (rootCanvas != null)
            {
                // 1. SafeAreaContainer stretch full & Background image (chỉ lấy con trực tiếp của Canvas/SafeArea, tránh Slider/Toggle)
                Transform safeArea = rootCanvas.transform.Find("SafeAreaContainer") ?? rootCanvas.transform;
                if (safeArea != rootCanvas.transform && safeArea is RectTransform safeRt)
                {
                    StretchFull(safeRt);
                    EditorUtility.SetDirty(safeRt);
                }

                Transform bgTf = rootCanvas.transform.Find("Background") ?? safeArea.Find("Background");
                if (bgTf != null && bgTf.TryGetComponent<Image>(out var bgImg) && bgSprite != null)
                {
                    bgImg.sprite = bgSprite;
                    bgImg.color = Color.white;
                    bgImg.type = Image.Type.Simple;
                    bgImg.preserveAspect = false;
                    StretchFull(bgImg.rectTransform);
                    EditorUtility.SetDirty(bgImg);
                }

                // 2. Logo Crest Banner ("PROJECT D")
                BuildOrUpdateMainMenuLogo(safeArea, logoFrameSprite, so);

                // 3. Primary & Secondary Buttons (giữ nguyên toàn bộ onClick listener của MainMenuUI)
                StyleMainMenuButton(so.FindProperty("_playButton")?.objectReferenceValue as Button, btnPrimarySprite, COL_DARK_INK, "BẮT ĐẦU");
                StyleMainMenuButton(so.FindProperty("_settingsButton")?.objectReferenceValue as Button, btnSecondarySprite, COL_OFF_WHITE, "CÀI ĐẶT");
                StyleMainMenuButton(so.FindProperty("_quitButton")?.objectReferenceValue as Button, btnSecondarySprite, COL_OFF_WHITE, "THOÁT");

                // Đặt cụm nút lên ngay giữa màn hình và XÓA padding.top = 400 cũ gây tụt nút xuống đáy
                Transform btnContainer = FindChildByNameRecursive(safeArea, "ButtonsContainer");
                if (btnContainer != null && btnContainer is RectTransform btnRt)
                {
                    btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                    btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                    btnRt.pivot = new Vector2(0.5f, 0.5f);
                    btnRt.anchoredPosition = new Vector2(0f, -80f);
                    btnRt.sizeDelta = new Vector2(520f, 380f);

                    if (btnContainer.TryGetComponent<VerticalLayoutGroup>(out var btnVlg))
                    {
                        btnVlg.padding = new RectOffset(0, 0, 0, 0);
                        btnVlg.spacing = 28f;
                        btnVlg.childAlignment = TextAnchor.MiddleCenter;
                        EditorUtility.SetDirty(btnVlg);
                    }
                    EditorUtility.SetDirty(btnRt);
                }

                // 4. Đồng bộ bảng màu Dark Dungeon cho SettingsModalPanel
                var settingsPanel = so.FindProperty("_settingsPanel")?.objectReferenceValue as GameObject;
                var closeSettingsBtn = so.FindProperty("_closeSettingsButton")?.objectReferenceValue as Button;
                if (settingsPanel != null)
                {
                    StyleSettingsModalPanel(settingsPanel, closeSettingsBtn, panelFrameSprite, btnSecondarySprite);
                }
            }

            EditorUtility.SetDirty(menuUi);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildOrUpdateMainMenuLogo(Transform parent, Sprite logoFrameSprite, SerializedObject menuSo)
        {
            var settingsPanel = menuSo.FindProperty("_settingsPanel")?.objectReferenceValue as GameObject;
            Transform btnContainer = FindChildByNameRecursive(parent, "ButtonsContainer");

            // Ẩn tiêu đề cũ nằm trực tiếp trong SafeArea (nếu có) để tránh chữ đè lên Logo mới
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == "LogoCrestBanner" || child.name == "Background") continue;
                if (btnContainer != null && child == btnContainer) continue;
                if (settingsPanel != null && child.gameObject == settingsPanel) continue;

                if (child.name.ToLowerInvariant().Contains("title") || child.name.ToLowerInvariant().Contains("logo") || child.GetComponent<TMP_Text>() != null)
                {
                    child.gameObject.SetActive(false);
                }
            }

            Transform existing = parent.Find("LogoCrestBanner");
            GameObject bannerGo;
            if (existing != null)
            {
                bannerGo = existing.gameObject;
            }
            else
            {
                bannerGo = new GameObject("LogoCrestBanner", typeof(RectTransform), typeof(Image));
                bannerGo.transform.SetParent(parent, false);
            }

            var rt = bannerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -150f);
            rt.sizeDelta = new Vector2(800f, 230f);

            var img = bannerGo.GetComponent<Image>();
            img.sprite = logoFrameSprite;
            img.type = logoFrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.pixelsPerUnitMultiplier = 0.25f;

            // Main Title: PROJECT D
            TMP_Text titleTmp = EnsureBannerText(bannerGo.transform, "TitleText", new Vector2(0f, 24f), new Vector2(740f, 100f));
            titleTmp.text = "PROJECT D";
            titleTmp.fontSize = 80f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = COL_GOLD_HI;
            titleTmp.alignment = TextAlignmentOptions.Center;

            // Subtitle: DARK DUNGEON
            TMP_Text subTmp = EnsureBannerText(bannerGo.transform, "SubtitleText", new Vector2(0f, -52f), new Vector2(700f, 44f));
            subTmp.text = "DARK DUNGEON";
            subTmp.fontSize = 28f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.characterSpacing = 12f;
            subTmp.color = COL_PURPLE_GLOW;
            subTmp.alignment = TextAlignmentOptions.Center;

            // Đặt ngay trên Background nhưng dưới SettingsModalPanel
            if (settingsPanel != null && settingsPanel.transform.parent == parent)
            {
                bannerGo.transform.SetSiblingIndex(Mathf.Max(0, settingsPanel.transform.GetSiblingIndex() - 1));
            }
        }

        private static TMP_Text EnsureBannerText(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            Transform tf = parent.Find(name);
            GameObject go = tf != null ? tf.gameObject : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            if (tf == null) go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go.GetComponent<TMP_Text>();
        }

        private static void StyleMainMenuButton(Button button, Sprite frameSprite, Color textColor, string fallbackLabel)
        {
            if (button == null) return;

            if (button.TryGetComponent<Image>(out var img) && frameSprite != null)
            {
                img.sprite = frameSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.pixelsPerUnitMultiplier = 0.25f;
                EditorUtility.SetDirty(img);
            }

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.85f, 1f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            var tmp = button.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                if (string.IsNullOrWhiteSpace(tmp.text)) tmp.text = fallbackLabel;
                tmp.color = textColor;
                tmp.fontStyle = FontStyles.Bold;
                EditorUtility.SetDirty(tmp);
            }

            EditorUtility.SetDirty(button);
        }

        private static void StyleSettingsModalPanel(GameObject panelRoot, Button closeBtn, Sprite panelFrameSprite, Sprite btnSecondarySprite)
        {
            // Dimmed overlay on root
            if (panelRoot.TryGetComponent<Image>(out var rootImg))
            {
                rootImg.color = new Color(0.06f, 0.05f, 0.10f, 0.78f);
                EditorUtility.SetDirty(rootImg);
            }

            // Inner window frame (first child with Image)
            for (int i = 0; i < panelRoot.transform.childCount; i++)
            {
                Transform child = panelRoot.transform.GetChild(i);
                if (child.TryGetComponent<Image>(out var winImg) && panelFrameSprite != null)
                {
                    winImg.sprite = panelFrameSprite;
                    winImg.type = Image.Type.Sliced;
                    winImg.color = Color.white;
                    winImg.pixelsPerUnitMultiplier = 0.25f;
                    EditorUtility.SetDirty(winImg);
                    break;
                }
            }

            // Texts
            var texts = panelRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                bool isTitle = texts[i].fontSize >= 36f || texts[i].name.ToLowerInvariant().Contains("title");
                texts[i].color = isTitle ? COL_GOLD_HI : COL_OFF_WHITE;
                EditorUtility.SetDirty(texts[i]);
            }

            // Sliders (BGM / SFX)
            var sliders = panelRoot.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                var slider = sliders[i];
                if (slider.fillRect != null && slider.fillRect.TryGetComponent<Image>(out var fillImg))
                {
                    fillImg.color = COL_GOLD;
                    EditorUtility.SetDirty(fillImg);
                }
                if (slider.handleRect != null && slider.handleRect.TryGetComponent<Image>(out var handleImg))
                {
                    handleImg.color = COL_GOLD_HI;
                    EditorUtility.SetDirty(handleImg);
                }
                Transform bgTf = slider.transform.Find("Background");
                if (bgTf != null && bgTf.TryGetComponent<Image>(out var bgImg))
                {
                    bgImg.color = COL_INDIGO_MID;
                    EditorUtility.SetDirty(bgImg);
                }
            }

            // Toggles
            var toggles = panelRoot.GetComponentsInChildren<Toggle>(true);
            for (int i = 0; i < toggles.Length; i++)
            {
                var t = toggles[i];
                if (t.targetGraphic is Image bgImg)
                {
                    bgImg.color = COL_INDIGO_MID;
                    EditorUtility.SetDirty(bgImg);
                }
                if (t.graphic is Image checkImg)
                {
                    checkImg.color = COL_GOLD;
                    EditorUtility.SetDirty(checkImg);
                }
            }

            // Close button
            StyleMainMenuButton(closeBtn, btnSecondarySprite, COL_GOLD_HI, "ĐÓNG");
        }

        private static Transform FindChildByNameRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildByNameRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void UpdateDungeonScene()
        {
            if (!File.Exists(DUNGEON_SCENE_PATH)) return;

            Scene scene = EditorSceneManager.OpenScene(DUNGEON_SCENE_PATH, OpenSceneMode.Single);
            Canvas canvas = FindScreenSpaceCanvas();
            if (canvas == null)
            {
                canvas = CreateRootCanvas("GameCanvas");
            }

            // Loại bỏ GoldHUD & InventoryHUDButton (game dùng Souls, không dùng nút Túi đồ hay hiển thị tiền)
            var existingGoldHud = Object.FindAnyObjectByType<GoldHUDUI>(FindObjectsInactive.Include);
            if (existingGoldHud != null) Object.DestroyImmediate(existingGoldHud.gameObject);

            var existingInvBtn = Object.FindAnyObjectByType<InventoryHUDButton>(FindObjectsInactive.Include);
            if (existingInvBtn != null) Object.DestroyImmediate(existingInvBtn.gameObject);

            var existingRoster = Object.FindAnyObjectByType<Project_D.Minions.UI.MinionRosterBarUI>(FindObjectsInactive.Include);
            if (existingRoster != null) Object.DestroyImmediate(existingRoster.gameObject);

            var existingQuickBar = Object.FindAnyObjectByType<Project_D.Minions.UI.MinionQuickMergeBarUI>(FindObjectsInactive.Include);
            if (existingQuickBar != null)
            {
                Transform btnRecipe = existingQuickBar.transform.Find("Btn_RecipeList");
                if (btnRecipe != null) Object.DestroyImmediate(btnRecipe.gameObject);
                Transform slotsCol = existingQuickBar.transform.Find("SlotsColumn");
                if (slotsCol is RectTransform sRt)
                {
                    sRt.anchorMin = Vector2.zero;
                    sRt.anchorMax = Vector2.one;
                    sRt.anchoredPosition = Vector2.zero;
                    sRt.sizeDelta = Vector2.zero;
                }
            }

            // Tái tạo InventoryPanel & MinionMergePanelModal để đồng bộ Dark Dungeon mới nhất
            RebuildInventoryOnCanvas(canvas.transform);
            BuildOrUpgradeMergePanelModal(canvas.transform);

            // Đổi nhãn nút VictoryUI sang "Về Lobby" nếu có
            var victoryUi = Object.FindAnyObjectByType<Project_D.Dungeon.UI.VictoryUI>(FindObjectsInactive.Include);
            if (victoryUi != null)
            {
                var so = new SerializedObject(victoryUi);
                var btnProp = so.FindProperty("_restartRunButton");
                if (btnProp != null && btnProp.objectReferenceValue is Button vicBtn)
                {
                    var label = vicBtn.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.text = "Về Lobby";
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Thêm nút "Về Lobby" vào GameOverUI nếu chưa có
            var gameOverUi = Object.FindAnyObjectByType<GameOverUI>(FindObjectsInactive.Include);
            if (gameOverUi != null)
            {
                var so = new SerializedObject(gameOverUi);
                var lobbyBtnProp = so.FindProperty("_returnLobbyButton");
                var restartBtnProp = so.FindProperty("_restartButton");
                if (lobbyBtnProp != null && lobbyBtnProp.objectReferenceValue == null &&
                    restartBtnProp != null && restartBtnProp.objectReferenceValue is Button restartBtn)
                {
                    var lobbyBtnObj = Object.Instantiate(restartBtn.gameObject, restartBtn.transform.parent);
                    lobbyBtnObj.name = "ReturnLobbyButton";
                    var rt = lobbyBtnObj.GetComponent<RectTransform>();
                    rt.anchoredPosition += new Vector2(0f, -72f);
                    var lbl = lobbyBtnObj.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) lbl.text = "Về Lobby";
                    var btn = lobbyBtnObj.GetComponent<Button>();
                    btn.onClick.RemoveAllListeners();
                    lobbyBtnProp.objectReferenceValue = btn;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.SaveScene(scene);
        }

        private static void UpdateBuildSettings()
        {
            var orderedPaths = new[] { MAIN_MENU_SCENE_PATH, LOBBY_SCENE_PATH, DUNGEON_SCENE_PATH };
            var newList = new List<EditorBuildSettingsScene>();

            foreach (string path in orderedPaths)
            {
                if (File.Exists(path))
                {
                    newList.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            foreach (var existing in EditorBuildSettings.scenes)
            {
                bool alreadyAdded = false;
                for (int i = 0; i < newList.Count; i++)
                {
                    if (newList[i].path == existing.path) { alreadyAdded = true; break; }
                }
                if (!alreadyAdded) newList.Add(existing);
            }

            EditorBuildSettings.scenes = newList.ToArray();
        }

        // =====================================================================
        // 5. CLEAN HUD & INVENTORY/SHOP BUILDERS
        // =====================================================================

        [MenuItem("Project_D/UI/Clean & Align HUD (All Scenes & GameCanvas)", false, 20)]
        public static void CleanHudInScenesMenu()
        {
            CleanGameCanvasPrefab();

            string prevScene = SceneManager.GetActiveScene().path;
            try
            {
                CleanSingleSceneHud(MAIN_MENU_SCENE_PATH);
                CleanSingleSceneHud(DUNGEON_SCENE_PATH);
                CleanSingleSceneHud(SANDBOX_SCENE_PATH);
                CleanSingleSceneHud(LOBBY_SCENE_PATH);
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[LobbyAndEquipmentSetup] Đã dọn sạch GoldHUD, InventoryHUDButton, MinionRosterBar, MinionDetailStatsPanel, Btn_RecipeList khỏi GameCanvas.prefab, InGame, CombatTestSandbox và Lobby.");
        }

        private static void CleanGameCanvasPrefab()
        {
            if (!File.Exists(GAME_CANVAS_PREFAB_PATH)) return;
            var root = PrefabUtility.LoadPrefabContents(GAME_CANVAS_PREFAB_PATH);
            try
            {
                if (CleanHudHierarchy(root.transform))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, GAME_CANVAS_PREFAB_PATH);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CleanSingleSceneHud(string scenePath)
        {
            if (!File.Exists(scenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (CleanLoadedSceneObjects(scene))
            {
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool CleanLoadedSceneObjects(Scene scene)
        {
            bool changed = false;
            var roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (CleanHudHierarchy(roots[i].transform))
                {
                    changed = true;
                }
            }

            // Ở CombatTestSandbox không có SettingsPanel -> gỡ nút Btn_Settings mồ côi khỏi góc trên phải
            if (scene.path == SANDBOX_SCENE_PATH && Object.FindAnyObjectByType<Project_D.UI.Settings.SettingsPanelUI>(FindObjectsInactive.Include) == null)
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    Transform btnSettings = FindChildByName(roots[i].transform, "Btn_Settings");
                    if (btnSettings != null)
                    {
                        Object.DestroyImmediate(btnSettings.gameObject);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return changed;
        }

        public static bool CleanHudHierarchy(Transform searchRoot)
        {
            if (searchRoot == null) return false;
            bool changed = false;

            foreach (var g in searchRoot.GetComponentsInChildren<GoldHUDUI>(true))
            {
                if (g != null) { Object.DestroyImmediate(g.gameObject); changed = true; }
            }
            foreach (var b in searchRoot.GetComponentsInChildren<InventoryHUDButton>(true))
            {
                if (b != null) { Object.DestroyImmediate(b.gameObject); changed = true; }
            }
            foreach (var r in searchRoot.GetComponentsInChildren<Project_D.Minions.UI.MinionRosterBarUI>(true))
            {
                if (r != null) { Object.DestroyImmediate(r.gameObject); changed = true; }
            }
            foreach (var d in searchRoot.GetComponentsInChildren<Project_D.Minions.UI.MinionDetailStatsPanelUI>(true))
            {
                if (d != null) { Object.DestroyImmediate(d.gameObject); changed = true; }
            }

            foreach (var qb in searchRoot.GetComponentsInChildren<Project_D.Minions.UI.MinionQuickMergeBarUI>(true))
            {
                if (qb == null) continue;

                var qbSo = new SerializedObject(qb);
                var btnProp = qbSo.FindProperty("_btnOpenRecipes");
                if (btnProp != null && btnProp.objectReferenceValue != null)
                {
                    btnProp.objectReferenceValue = null;
                    qbSo.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }

                Transform btnRecipe = qb.transform.Find("Btn_RecipeList");
                if (btnRecipe != null)
                {
                    Object.DestroyImmediate(btnRecipe.gameObject);
                    changed = true;
                }

                Transform slotsCol = qb.transform.Find("SlotsColumn");
                if (slotsCol is RectTransform sRt && (sRt.anchorMin != Vector2.zero || sRt.anchorMax != Vector2.one || sRt.anchoredPosition != Vector2.zero || sRt.sizeDelta != Vector2.zero))
                {
                    sRt.anchorMin = Vector2.zero;
                    sRt.anchorMax = Vector2.one;
                    sRt.anchoredPosition = Vector2.zero;
                    sRt.sizeDelta = Vector2.zero;
                    EditorUtility.SetDirty(sRt);
                    changed = true;
                }
                EditorUtility.SetDirty(qb);
            }

            foreach (var runHud in searchRoot.GetComponentsInChildren<Project_D.Dungeon.UI.RunHUD>(true))
            {
                if (runHud == null) continue;
                bool hudChanged = false;
                var floorTr = runHud.transform.Find("FloorText") as RectTransform;
                if (floorTr != null && floorTr.anchoredPosition != new Vector2(18f, -176f))
                {
                    floorTr.anchorMin = new Vector2(0f, 1f);
                    floorTr.anchorMax = new Vector2(0f, 1f);
                    floorTr.pivot = new Vector2(0f, 1f);
                    floorTr.anchoredPosition = new Vector2(18f, -176f);
                    floorTr.sizeDelta = new Vector2(340f, 40f);
                    hudChanged = true;
                }
                var roomTr = runHud.transform.Find("RoomTypeText") as RectTransform;
                if (roomTr != null && roomTr.anchoredPosition != new Vector2(18f, -216f))
                {
                    roomTr.anchorMin = new Vector2(0f, 1f);
                    roomTr.anchorMax = new Vector2(0f, 1f);
                    roomTr.pivot = new Vector2(0f, 1f);
                    roomTr.anchoredPosition = new Vector2(18f, -216f);
                    roomTr.sizeDelta = new Vector2(340f, 48f);
                    hudChanged = true;
                }
                var soulsTr = runHud.transform.Find("SoulsText") as RectTransform;
                if (soulsTr != null && (soulsTr.anchoredPosition != new Vector2(-90f, -40f) || soulsTr.sizeDelta != new Vector2(320f, 48f)))
                {
                    soulsTr.anchoredPosition = new Vector2(-90f, -40f);
                    soulsTr.sizeDelta = new Vector2(320f, 48f);
                    hudChanged = true;
                }
                var waveTr = FindChildByName(runHud.transform, "WaveProgressText") as RectTransform;
                if (waveTr != null && waveTr.anchoredPosition != new Vector2(0f, -98f))
                {
                    waveTr.anchoredPosition = new Vector2(0f, -98f);
                    hudChanged = true;
                }
                var remTr = FindChildByName(runHud.transform, "RemainingEnemiesText") as RectTransform;
                if (remTr != null && remTr.anchoredPosition != new Vector2(0f, -142f))
                {
                    remTr.anchoredPosition = new Vector2(0f, -142f);
                    hudChanged = true;
                }
                if (hudChanged)
                {
                    EditorUtility.SetDirty(runHud);
                    changed = true;
                }
            }

            foreach (var hudCtrl in searchRoot.GetComponentsInChildren<HUDController>(true))
            {
                if (hudCtrl == null) continue;
                var hpBg = FindChildByName(hudCtrl.transform, "HPBar_BG") as RectTransform;
                if (hpBg != null && (hpBg.anchoredPosition != new Vector2(18f, -40f) || hpBg.sizeDelta != new Vector2(336f, 44f)))
                {
                    hpBg.anchorMin = new Vector2(0f, 1f);
                    hpBg.anchorMax = new Vector2(0f, 1f);
                    hpBg.pivot = new Vector2(0f, 1f);
                    hpBg.anchoredPosition = new Vector2(18f, -40f);
                    hpBg.sizeDelta = new Vector2(336f, 44f);
                    EditorUtility.SetDirty(hpBg);
                    changed = true;
                }
            }

            if (UpgradePanelsToSubCanvas(searchRoot))
            {
                changed = true;
            }

            return changed;
        }

        private static bool UpgradePanelsToSubCanvas(Transform searchRoot)
        {
            bool changed = false;

            changed |= ConvertPanelFieldToSubCanvas<Project_D.Dungeon.UI.ShopUI>(searchRoot, "_panel", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<Project_D.Dungeon.UI.RestSiteUI>(searchRoot, "_panel", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<InventoryUI>(searchRoot, "_panel", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<BlacksmithShopUI>(searchRoot, "_panel", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<Project_D.Minions.UI.MinionMergePanelUI>(searchRoot, "_panelRoot", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<RunStatsPanelUI>(searchRoot, "_modalRoot", UILayerOrder.NORMAL_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<Project_D.UI.Settings.SettingsPanelUI>(searchRoot, "_panelRoot", UILayerOrder.SETTINGS_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<MainMenuUI>(searchRoot, "_settingsPanel", UILayerOrder.SETTINGS_PANEL);
            changed |= ConvertPanelFieldToSubCanvas<Project_D.Upgrades.UpgradeManager>(searchRoot, "_levelUpPanel", UILayerOrder.QUEUED_MODAL);
            changed |= ConvertPanelFieldToSubCanvas<Project_D.Dungeon.UI.VictoryUI>(searchRoot, "_panel", UILayerOrder.CRITICAL_OVERRIDE);
            changed |= ConvertPanelFieldToSubCanvas<GameOverUI>(searchRoot, "_gameOverPanel", UILayerOrder.CRITICAL_OVERRIDE);

            return changed;
        }

        private static bool ConvertPanelFieldToSubCanvas<T>(Transform searchRoot, string targetFieldName, int sortingOrder) where T : Component
        {
            bool changed = false;
            foreach (var comp in searchRoot.GetComponentsInChildren<T>(true))
            {
                if (comp == null) continue;
                var so = new SerializedObject(comp);
                var prop = so.FindProperty(targetFieldName);
                GameObject target = prop != null && prop.objectReferenceValue is GameObject go ? go : comp.gameObject;
                if (target == null) continue;

                bool needsUpgrade = !target.activeSelf
                    || !target.TryGetComponent<Canvas>(out var c)
                    || !c.overrideSorting
                    || c.sortingOrder != sortingOrder
                    || c.enabled
                    || !target.TryGetComponent<UnityEngine.UI.GraphicRaycaster>(out var r)
                    || r.enabled
                    || target.TryGetComponent<CanvasGroup>(out _);
                if (!needsUpgrade) continue;

                SubCanvasPanelUtility.SetVisible(target, false, sortingOrder);
                if (target.TryGetComponent<CanvasGroup>(out var cg))
                {
                    Object.DestroyImmediate(cg);
                }
                EditorUtility.SetDirty(target);
                changed = true;
            }
            return changed;
        }

        private static Transform FindChildByName(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == targetName) return c;
                Transform nested = FindChildByName(c, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static Canvas FindScreenSpaceCanvas()
        {
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                var c = canvases[i];
                if (c != null && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    if (c.name.Contains("GameCanvas") || c.name.Contains("HUD"))
                    {
                        return c;
                    }
                    if (fallback == null) fallback = c;
                }
            }
            return fallback;
        }

        private static Canvas CreateRootCanvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void BuildInventoryPanel(Transform parent)
        {
            Sprite panelFrame = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_PANEL_FRAME_PATH);
            TMP_FontAsset sharedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Project_D.UI.Editor.FontReplacementEditor.PRIMARY_SDF_PATH)
                                    ?? Project_D.UI.Editor.FontReplacementEditor.EnsurePrimarySdfAsset()
                                    ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ROBOTO_FONT_PATH)
                                    ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SEGOE_FONT_PATH);

            var root = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image), typeof(Button), typeof(InventoryUI));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.03f, 0.025f, 0.06f, 0.90f);
            var backdropBtn = root.GetComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;

            SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.NORMAL_PANEL);

            var window = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            window.layer = 5;
            window.transform.SetParent(root.transform, false);
            var winRt = window.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(940f, 1140f);
            var winImg = window.GetComponent<Image>();
            if (panelFrame != null)
            {
                winImg.sprite = panelFrame;
                winImg.type = Image.Type.Sliced;
                winImg.color = Color.white;
                winImg.pixelsPerUnitMultiplier = 0.35f;
            }
            else
            {
                winImg.color = COL_INDIGO_DEEP;
            }

            var vlg = window.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(44, 44, 36, 36);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Button closeBtn = BuildModalHeader(window.transform, "TÚI ĐỒ", sharedFont);

            // Đường phân cách header
            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divider.layer = 5;
            divider.transform.SetParent(window.transform, false);
            var divLe = divider.GetComponent<LayoutElement>();
            divLe.preferredHeight = 2f;
            divLe.flexibleHeight = 0f;
            divider.GetComponent<Image>().color = new Color(COL_GOLD.r, COL_GOLD.g, COL_GOLD.b, 0.32f);

            // Equipped 3 slots bar
            var slotsRow = new GameObject("EquippedSlots", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            slotsRow.layer = 5;
            slotsRow.transform.SetParent(window.transform, false);
            var slotsLe = slotsRow.GetComponent<LayoutElement>();
            slotsLe.preferredHeight = 148f;
            slotsLe.flexibleHeight = 0f;
            var slotsHlg = slotsRow.GetComponent<HorizontalLayoutGroup>();
            slotsHlg.spacing = 14f;
            slotsHlg.childControlWidth = true;
            slotsHlg.childControlHeight = true;
            slotsHlg.childForceExpandWidth = true;
            slotsHlg.childForceExpandHeight = true;

            var (wIcon, wLabel) = BuildSlotCard(slotsRow.transform, "VŨ KHÍ", "Trống", sharedFont);
            var (aIcon, aLabel) = BuildSlotCard(slotsRow.transform, "GIÁP", "Trống", sharedFont);
            var (bIcon, bLabel) = BuildSlotCard(slotsRow.transform, "GIÀY", "Trống", sharedFont);

            // Total stats bar (khung tối gọn đẹp)
            var statsBox = new GameObject("StatsBar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            statsBox.layer = 5;
            statsBox.transform.SetParent(window.transform, false);
            var sbLe = statsBox.GetComponent<LayoutElement>();
            sbLe.preferredHeight = 48f;
            sbLe.flexibleHeight = 0f;
            statsBox.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.13f, 0.95f);
            var statsOutline = statsBox.AddComponent<Outline>();
            statsOutline.effectColor = new Color(0.28f, 0.25f, 0.44f, 0.85f);
            statsOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var statsGo = new GameObject("TotalStatsText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statsGo.layer = 5;
            statsGo.transform.SetParent(statsBox.transform, false);
            StretchFull(statsGo.GetComponent<RectTransform>());
            var statsTmp = statsGo.GetComponent<TextMeshProUGUI>();
            if (sharedFont != null) statsTmp.font = sharedFont;
            statsTmp.text = "Sát thương +0   •   Máu +0%   •   Tốc +0%";
            statsTmp.fontSize = 20f;
            statsTmp.fontStyle = FontStyles.Bold;
            statsTmp.color = COL_OFF_WHITE;
            statsTmp.alignment = TextAlignmentOptions.Center;

            // ScrollView for Owned Equipment
            var scrollGo = new GameObject("OwnedScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.layer = 5;
            scrollGo.transform.SetParent(window.transform, false);
            var scrollLe = scrollGo.GetComponent<LayoutElement>();
            scrollLe.preferredHeight = 680f;
            scrollLe.flexibleHeight = 1f;
            scrollGo.GetComponent<Image>().color = new Color(0.06f, 0.055f, 0.10f, 0.88f);
            var scrollOutline = scrollGo.AddComponent<Outline>();
            scrollOutline.effectColor = new Color(0.24f, 0.21f, 0.36f, 0.85f);
            scrollOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.layer = 5;
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            StretchFull(vpRt);
            vpRt.offsetMin = new Vector2(12f, 12f);
            vpRt.offsetMax = new Vector2(-12f, -12f);

            var contentGo = new GameObject("OwnedList", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.layer = 5;
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            var listVlg = contentGo.GetComponent<VerticalLayoutGroup>();
            listVlg.spacing = 12f;
            listVlg.childControlWidth = true;
            listVlg.childControlHeight = true;
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.viewport = vpRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 35f;

            var emptyGo = new GameObject("EmptyHint", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            emptyGo.layer = 5;
            emptyGo.transform.SetParent(contentGo.transform, false);
            emptyGo.GetComponent<LayoutElement>().preferredHeight = 90f;
            var emptyTmp = emptyGo.GetComponent<TextMeshProUGUI>();
            if (sharedFont != null) emptyTmp.font = sharedFont;
            emptyTmp.text = "Chưa có trang bị.\nMua thêm tại Thợ Rèn ở Lobby.";
            emptyTmp.fontSize = 20f;
            emptyTmp.color = new Color(0.68f, 0.67f, 0.78f, 1f);
            emptyTmp.alignment = TextAlignmentOptions.Center;

            root.GetComponent<InventoryUI>().Configure(
                root, null, closeBtn,
                wIcon, wLabel, aIcon, aLabel, bIcon, bLabel,
                statsTmp, contentGo.transform, emptyTmp);
        }

        public static void BuildOrUpgradeMergePanelModal(Transform canvasTransform)
        {
            if (canvasTransform == null) return;

            Transform existingTf = FindChildByNameRecursive(canvasTransform, "MinionMergePanelModal");
            Transform targetParent = existingTf != null ? existingTf.parent : canvasTransform;
            int siblingIdx = existingTf != null ? existingTf.GetSiblingIndex() : -1;
            if (existingTf != null)
            {
                Object.DestroyImmediate(existingTf.gameObject);
            }

            Sprite panelFrame = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_PANEL_FRAME_PATH);
            TMP_FontAsset sharedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Project_D.UI.Editor.FontReplacementEditor.PRIMARY_SDF_PATH)
                                    ?? Project_D.UI.Editor.FontReplacementEditor.EnsurePrimarySdfAsset()
                                    ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ROBOTO_FONT_PATH)
                                    ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SEGOE_FONT_PATH);

            var modalObj = new GameObject("MinionMergePanelModal", typeof(RectTransform));
            modalObj.layer = 5;
            modalObj.transform.SetParent(targetParent, false);
            if (siblingIdx >= 0) modalObj.transform.SetSiblingIndex(siblingIdx);
            StretchFull(modalObj.GetComponent<RectTransform>());

            SubCanvasPanelUtility.SetVisible(modalObj, false, UILayerOrder.NORMAL_PANEL);

            var darkBg = new GameObject("DarkOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
            darkBg.layer = 5;
            darkBg.transform.SetParent(modalObj.transform, false);
            StretchFull(darkBg.GetComponent<RectTransform>());
            darkBg.GetComponent<Image>().color = new Color(0.03f, 0.025f, 0.06f, 0.90f);
            var dbBtn = darkBg.GetComponent<Button>();
            dbBtn.transition = Selectable.Transition.None;

            var boxObj = new GameObject("DialogBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            boxObj.layer = 5;
            boxObj.transform.SetParent(modalObj.transform, false);
            var boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(940f, 1180f);
            var boxImg = boxObj.GetComponent<Image>();
            if (panelFrame != null)
            {
                boxImg.sprite = panelFrame;
                boxImg.type = Image.Type.Sliced;
                boxImg.color = Color.white;
                boxImg.pixelsPerUnitMultiplier = 0.35f;
            }
            else
            {
                boxImg.color = COL_INDIGO_DEEP;
            }

            var boxVlg = boxObj.GetComponent<VerticalLayoutGroup>();
            boxVlg.padding = new RectOffset(44, 44, 36, 36);
            boxVlg.spacing = 14f;
            boxVlg.childControlWidth = true;
            boxVlg.childControlHeight = true;
            boxVlg.childForceExpandWidth = true;
            boxVlg.childForceExpandHeight = false;

            Button closeBtn = BuildModalHeader(boxObj.transform, "CÔNG THỨC HỢP THỂ", sharedFont);
            TMP_Text titleTmp = boxObj.transform.Find("Header/Title")?.GetComponent<TMP_Text>();

            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divider.layer = 5;
            divider.transform.SetParent(boxObj.transform, false);
            var divLe = divider.GetComponent<LayoutElement>();
            divLe.preferredHeight = 2f;
            divLe.flexibleHeight = 0f;
            divider.GetComponent<Image>().color = new Color(COL_GOLD.r, COL_GOLD.g, COL_GOLD.b, 0.32f);

            var scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollObj.layer = 5;
            scrollObj.transform.SetParent(boxObj.transform, false);
            scrollObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
            scrollObj.GetComponent<Image>().color = new Color(0.06f, 0.055f, 0.10f, 0.88f);
            var scrollOutline = scrollObj.AddComponent<Outline>();
            scrollOutline.effectColor = new Color(0.24f, 0.21f, 0.36f, 0.85f);
            scrollOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var scrollRect = scrollObj.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 35f;

            var viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportObj.layer = 5;
            viewportObj.transform.SetParent(scrollObj.transform, false);
            var vpRt = viewportObj.GetComponent<RectTransform>();
            StretchFull(vpRt);
            vpRt.offsetMin = new Vector2(12f, 12f);
            vpRt.offsetMax = new Vector2(-12f, -12f);

            var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.layer = 5;
            contentObj.transform.SetParent(viewportObj.transform, false);
            var cRt = contentObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            var cvlg = contentObj.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 12f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            var csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = cRt;
            scrollRect.viewport = vpRt;

            var emptyGo = new GameObject("EmptyHint", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            emptyGo.layer = 5;
            emptyGo.transform.SetParent(contentObj.transform, false);
            emptyGo.GetComponent<LayoutElement>().preferredHeight = 80f;
            var emptyTmp = emptyGo.GetComponent<TextMeshProUGUI>();
            if (sharedFont != null) emptyTmp.font = sharedFont;
            emptyTmp.text = "Chưa có công thức hợp thể.";
            emptyTmp.fontSize = 20f;
            emptyTmp.color = new Color(0.68f, 0.67f, 0.78f, 1f);
            emptyTmp.alignment = TextAlignmentOptions.Center;
            emptyGo.SetActive(false);

            var panelUI = modalObj.AddComponent<Project_D.Minions.UI.MinionMergePanelUI>();
            panelUI.SetupReferences(modalObj, cRt, closeBtn, null, dbBtn, titleTmp, emptyTmp);

            var db = AssetDatabase.LoadAssetAtPath<Project_D.Minions.MinionDatabaseSO>(MINION_DB_PATH);
            if (db != null)
            {
                var panelSo = new SerializedObject(panelUI);
                var dbProp = panelSo.FindProperty("_database");
                if (dbProp != null)
                {
                    dbProp.objectReferenceValue = db;
                    panelSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Liên kết lại MinionQuickMergeBarUI và MinionMergeButtonHUD nếu có trong Canvas
            var quickBar = canvasTransform.GetComponentInChildren<Project_D.Minions.UI.MinionQuickMergeBarUI>(true);
            if (quickBar != null)
            {
                var qbSo = new SerializedObject(quickBar);
                var modalProp = qbSo.FindProperty("_mergePanelModal");
                if (modalProp != null)
                {
                    modalProp.objectReferenceValue = panelUI;
                    qbSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var mergeHudBtns = canvasTransform.GetComponentsInChildren<Project_D.Minions.UI.MinionMergeButtonHUD>(true);
            for (int i = 0; i < mergeHudBtns.Length; i++)
            {
                var btnSo = new SerializedObject(mergeHudBtns[i]);
                var pProp = btnSo.FindProperty("_mergePanel");
                if (pProp != null)
                {
                    pProp.objectReferenceValue = panelUI;
                    btnSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void BuildBlacksmithShopPanel(Transform parent)
        {
            Sprite panelFrame = AssetDatabase.LoadAssetAtPath<Sprite>(MENU_PANEL_FRAME_PATH);

            var root = new GameObject("BlacksmithShopPanel", typeof(RectTransform), typeof(Image), typeof(BlacksmithShopUI));
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.09f, 0.72f);
            SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.NORMAL_PANEL);

            var window = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            window.transform.SetParent(root.transform, false);
            var winRt = window.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(940f, 680f);
            var winImg = window.GetComponent<Image>();
            if (panelFrame != null)
            {
                winImg.sprite = panelFrame;
                winImg.type = Image.Type.Sliced;
                winImg.color = Color.white;
                winImg.pixelsPerUnitMultiplier = 0.35f;
            }
            else
            {
                winImg.color = COL_INDIGO_DEEP;
            }

            var vlg = window.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(46, 46, 44, 44);
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Button closeBtn = BuildModalHeader(window.transform, "CỬA HÀNG THỢ RÈN");

            var goldGo = new GameObject("GoldHeaderText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            goldGo.transform.SetParent(window.transform, false);
            var goldLe = goldGo.GetComponent<LayoutElement>();
            goldLe.preferredHeight = 36f;
            goldLe.flexibleHeight = 0f;
            var goldTmp = goldGo.GetComponent<TextMeshProUGUI>();
            goldTmp.text = "Gold hiện có: 0";
            goldTmp.fontSize = 23f;
            goldTmp.color = COL_OFF_WHITE;
            goldTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // 4-Tier Rarity Tab Bar (Trắng | Xanh | Tím | Vàng)
            var tabsGo = new GameObject("TabsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            tabsGo.transform.SetParent(window.transform, false);
            var tabsLe = tabsGo.GetComponent<LayoutElement>();
            tabsLe.preferredHeight = 56f;
            tabsLe.flexibleHeight = 0f;
            var tabsHlg = tabsGo.GetComponent<HorizontalLayoutGroup>();
            tabsHlg.spacing = 12f;
            tabsHlg.childControlWidth = true;
            tabsHlg.childControlHeight = true;
            tabsHlg.childForceExpandWidth = true;
            tabsHlg.childForceExpandHeight = true;

            var itemsGo = new GameObject("ItemsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            itemsGo.transform.SetParent(window.transform, false);
            var itemsLe = itemsGo.GetComponent<LayoutElement>();
            itemsLe.preferredHeight = 360f;
            itemsLe.flexibleHeight = 1f;
            var itemsVlg = itemsGo.GetComponent<VerticalLayoutGroup>();
            itemsVlg.spacing = 14f;
            itemsVlg.childControlWidth = true;
            itemsVlg.childControlHeight = true;
            itemsVlg.childForceExpandWidth = true;
            itemsVlg.childForceExpandHeight = false;

            root.GetComponent<BlacksmithShopUI>().Configure(
                root, null, closeBtn, goldTmp, itemsGo.transform, tabsGo.transform);
        }

        private static Button BuildModalHeader(Transform parent, string title, TMP_FontAsset font = null)
        {
            var header = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            header.layer = 5;
            header.transform.SetParent(parent, false);
            var headerLe = header.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 52f;
            headerLe.flexibleHeight = 0f;
            var hlg = header.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleGo.layer = 5;
            titleGo.transform.SetParent(header.transform, false);
            var titleLe = titleGo.GetComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.preferredHeight = 52f;
            titleLe.flexibleHeight = 0f;
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = title;
            titleTmp.fontSize = 30f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = COL_GOLD_HI;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;

            var closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.layer = 5;
            closeGo.transform.SetParent(header.transform, false);
            var closeLe = closeGo.GetComponent<LayoutElement>();
            closeLe.preferredWidth = 52f;
            closeLe.preferredHeight = 52f;
            closeLe.flexibleWidth = 0f;
            closeLe.flexibleHeight = 0f;
            closeGo.GetComponent<Image>().color = new Color(0.28f, 0.14f, 0.18f, 1f);
            var cOutline = closeGo.AddComponent<Outline>();
            cOutline.effectColor = new Color(0.75f, 0.30f, 0.36f, 0.9f);
            cOutline.effectDistance = new Vector2(2f, -2f);

            var xGo = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            xGo.layer = 5;
            xGo.transform.SetParent(closeGo.transform, false);
            StretchFull(xGo.GetComponent<RectTransform>());
            var xTmp = xGo.GetComponent<TextMeshProUGUI>();
            if (font != null) xTmp.font = font;
            xTmp.text = "X";
            xTmp.fontSize = 24f;
            xTmp.fontStyle = FontStyles.Bold;
            xTmp.color = Color.white;
            xTmp.alignment = TextAlignmentOptions.Center;

            return closeGo.GetComponent<Button>();
        }

        private static (Image, TMP_Text) BuildSlotCard(Transform parent, string slotCategory, string defaultLabel, TMP_FontAsset font = null)
        {
            var card = new GameObject($"Slot_{slotCategory}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup));
            card.layer = 5;
            card.transform.SetParent(parent, false);
            card.GetComponent<Image>().color = COL_INDIGO_MID;

            var outline = card.GetComponent<Outline>();
            outline.effectColor = new Color(0.32f, 0.30f, 0.44f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 8);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var catGo = new GameObject("Category", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            catGo.layer = 5;
            catGo.transform.SetParent(card.transform, false);
            catGo.GetComponent<LayoutElement>().preferredHeight = 20f;
            var catTmp = catGo.GetComponent<TextMeshProUGUI>();
            if (font != null) catTmp.font = font;
            catTmp.text = slotCategory;
            catTmp.fontSize = 14f;
            catTmp.fontStyle = FontStyles.Bold;
            catTmp.color = new Color(0.62f, 0.60f, 0.74f, 1f);
            catTmp.alignment = TextAlignmentOptions.Center;

            var socketGo = new GameObject("IconSocket", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            socketGo.layer = 5;
            socketGo.transform.SetParent(card.transform, false);
            var sockLe = socketGo.GetComponent<LayoutElement>();
            sockLe.preferredWidth = 64f;
            sockLe.preferredHeight = 64f;
            socketGo.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.13f, 1f);
            var sOutline = socketGo.AddComponent<Outline>();
            sOutline.effectColor = new Color(0.28f, 0.26f, 0.40f, 0.8f);
            sOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(socketGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            StretchFull(iconRt);
            iconRt.offsetMin = new Vector2(4f, 4f);
            iconRt.offsetMax = new Vector2(-4f, -4f);
            var img = iconGo.GetComponent<Image>();
            img.preserveAspect = true;
            img.enabled = false;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            lblGo.layer = 5;
            lblGo.transform.SetParent(card.transform, false);
            var lblLe = lblGo.GetComponent<LayoutElement>();
            lblLe.preferredWidth = 240f;
            lblLe.preferredHeight = 28f;
            var tmp = lblGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = defaultLabel;
            tmp.fontSize = 18f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = COL_OFF_WHITE;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;

            return (img, tmp);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
