#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;
using Project_D.Core;
using Project_D.Dungeon.Interactions;
using Project_D.Hub;
using Project_D.Player.Data;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Dựng Scene Sảnh Chờ (Lobby) phong cách Living Room của Soul Knight:
    /// - Sàn gỗ óc chó trầm ấm + thảm đỏ dệt liền mạch + tường đá lâu đài Wall_RuleTile
    /// - Tự động chuẩn hóa 16 PPU / Point cho các prop trang trí
    /// - Toàn bộ Cổng Run, Bệ Tướng và NPC (khác biệt với Tướng) đều có animation idle
    /// </summary>
    public static class LobbyLivingRoomBuilderEditor
    {
        private const string LOBBY_SCENE_PATH = "Assets/Scenes/Lobby.unity";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string HUB_SO_DIR = "Assets/_Project/ScriptableObjects/Hub";
        private const string LOBBY_ANIM_DIR = "Assets/_Project/Animations/Lobby";
        private const string OBSTACLES_DIR = "Assets/_Project/Art/Environment/Obstacles";

        [MenuItem("Project_D/Setup/Build Lobby Living Room Scene", false, 15)]
        public static void BuildLobbyScene()
        {
            EnsureFolder("Assets/_Project/ScriptableObjects");
            EnsureFolder(HUB_SO_DIR);
            EnsureFolder("Assets/_Project/Animations");
            EnsureFolder(LOBBY_ANIM_DIR);
            EnsureObstacleImportSettings();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Core Prefabs
            InstantiatePrefab("Assets/_Project/Prefabs/Core/MainCamera.prefab", new Vector3(0f, 0f, -10f));
            InstantiatePrefab("Assets/_Project/Prefabs/Environment/GlobalLight2D.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/EventSystem.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/PanelQueueManager.prefab", Vector3.zero);

            var playerGo = InstantiatePrefab("Assets/_Project/Prefabs/Player/Player.prefab", new Vector3(0f, -1.3f, 0f));
            if (playerGo != null)
            {
                playerGo.tag = "Player";
            }

            // 2. Hub Dialogue UI
            var dialogueGo = new GameObject("HubDialogueCanvas");
            dialogueGo.AddComponent<HubDialogueUI>();

            // 3. Living Room Tilemap (20x14 gọn gàng, không trống trải)
            BuildLivingRoomTilemap();

            // 4. Thảm dệt liền mạch (SpriteRenderer nguyên tấm, không chia ô lưới)
            BuildSeamlessRugs();

            // 5. Trang trí kiến trúc & nội thất ấm cúng
            BuildDecorations();

            // 6. Cổng vào Run (Top Center, sortingOrder = 10 để luôn nổi trên tường)
            BuildRunGate(new Vector3(0f, 4.4f, 0f));

            // 7. Khu Chọn Nhân Vật (Left Wing)
            BuildHeroStands();

            // 8. Khu NPC Giao Tiếp & Thợ Rèn (Right Wing - dùng sprite Minion khác biệt)
            BuildNpcArea();

            // 9. Khu Dự Định Phát Triển Sau (Bottom Alcove)
            BuildComingSoonArea();

            // 10. Save Scene & Build Settings
            EditorSceneManager.SaveScene(scene, LOBBY_SCENE_PATH);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[LobbyLivingRoomBuilder] Đã dựng lại Assets/Scenes/Lobby.unity gọn đẹp, đồng bộ PPU và animation.");
        }

        private static void EnsureObstacleImportSettings()
        {
            string fullDir = Path.GetFullPath(OBSTACLES_DIR);
            if (!Directory.Exists(fullDir)) return;

            bool changed = false;
            foreach (string file in Directory.GetFiles(fullDir, "*.png"))
            {
                string assetPath = $"{OBSTACLES_DIR}/{Path.GetFileName(file)}";
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;
                if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f || importer.filterMode != FilterMode.Point)
                {
                    importer.spritePixelsPerUnit = 16f;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                    changed = true;
                }
            }
            if (changed) AssetDatabase.Refresh();
        }

        private static void BuildLivingRoomTilemap()
        {
            var gridGo = new GameObject("LivingRoomGrid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(gridGo.transform, false);
            var floorMap = floorGo.AddComponent<Tilemap>();
            var floorRenderer = floorGo.AddComponent<TilemapRenderer>();
            floorRenderer.sortingOrder = -10;

            var wallGo = new GameObject("Walls");
            wallGo.transform.SetParent(gridGo.transform, false);
            var wallMap = wallGo.AddComponent<Tilemap>();
            var wallRenderer = wallGo.AddComponent<TilemapRenderer>();
            wallRenderer.sortingOrder = 2;
            wallGo.AddComponent<TilemapCollider2D>();

            var oakA = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Lobby/Tile_lobby_floor_oak.asset");
            var oakB = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Lobby/Tile_lobby_floor_oak_alt.asset");
            var wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Walls/Wall_RuleTile.asset");

            const int minX = -10, maxX = 9;
            const int minY = -7, maxY = 6;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var pos = new Vector3Int(x, y, 0);
                    bool isBorder = (x == minX || x == maxX || y == minY || y >= maxY - 1);

                    if (isBorder)
                    {
                        if (wallTile != null) wallMap.SetTile(pos, wallTile);
                    }
                    else
                    {
                        TileBase floorTile = ((x + y) & 1) == 0 ? oakA : oakB;
                        if (floorTile != null) floorMap.SetTile(pos, floorTile);
                    }
                }
            }
        }

        private static void BuildSeamlessRugs()
        {
            var rugRoot = new GameObject("Carpets");
            PlaceProp(rugRoot.transform, "Rug_CenterRunner", new Vector3(0f, 1.8f, 0f),
                "Assets/_Project/Art/Tiles/Lobby/lobby_rug_runner.png", -8);
            PlaceProp(rugRoot.transform, "Rug_HeroLounge", new Vector3(-5.2f, 1.5f, 0f),
                "Assets/_Project/Art/Tiles/Lobby/lobby_rug_large.png", -8);
            PlaceProp(rugRoot.transform, "Rug_NpcLounge", new Vector3(5.2f, 1.2f, 0f),
                "Assets/_Project/Art/Tiles/Lobby/lobby_rug_large.png", -8);
        }

        private static void BuildDecorations()
        {
            var decorRoot = new GameObject("Decorations");

            // Lò sưởi trung tâm trên thảm
            PlaceProp(decorRoot.transform, "Hearth_Campfire", new Vector3(0f, 0.8f, 0f),
                "Assets/_Project/Art/Props/prop_rest_campfire.png", 0);

            // Hốc nến & đuốc dọc tường trên (sortingOrder = 3 để nổi trên tường nhưng sau Player)
            PlaceProp(decorRoot.transform, "WallNiche_Left", new Vector3(-3.5f, 5.2f, 0f),
                $"{OBSTACLES_DIR}/wall_candle_niche_double.png", 3);
            PlaceProp(decorRoot.transform, "WallNiche_Right", new Vector3(3.5f, 5.2f, 0f),
                $"{OBSTACLES_DIR}/wall_candle_niche_double.png", 3);
            PlaceProp(decorRoot.transform, "WallTorch_Left", new Vector3(-7.0f, 5.2f, 0f),
                $"{OBSTACLES_DIR}/wall_torch.png", 3);
            PlaceProp(decorRoot.transform, "WallTorch_Right", new Vector3(7.0f, 5.2f, 0f),
                $"{OBSTACLES_DIR}/wall_torch.png", 3);

            // Cặp lò lửa gác Cổng Run
            PlaceProp(decorRoot.transform, "GateBrazier_Left", new Vector3(-2.1f, 4.0f, 0f),
                $"{OBSTACLES_DIR}/obs_brazier.png", 3);
            PlaceProp(decorRoot.transform, "GateBrazier_Right", new Vector3(2.1f, 4.0f, 0f),
                $"{OBSTACLES_DIR}/obs_brazier.png", 3);

            // Góc kho & trang trí gọn ở 2 góc trên
            PlaceProp(decorRoot.transform, "Decor_Crate_TL", new Vector3(-8.5f, 4.1f, 0f),
                $"{OBSTACLES_DIR}/obs_crate.png", 1);
            PlaceProp(decorRoot.transform, "Decor_Barrel_TL", new Vector3(-7.4f, 4.2f, 0f),
                $"{OBSTACLES_DIR}/obs_barrel.png", 1);
            PlaceProp(decorRoot.transform, "Decor_Chest_TR", new Vector3(8.2f, 4.1f, 0f),
                $"{OBSTACLES_DIR}/obs_chest.png", 1);
            PlaceProp(decorRoot.transform, "Decor_Gold_TR", new Vector3(7.1f, 4.0f, 0f),
                $"{OBSTACLES_DIR}/obs_gold_pile.png", 1);

            // Cột đá trang trí 2 bên sảnh
            PlaceProp(decorRoot.transform, "Pillar_Left", new Vector3(-8.6f, -1.2f, 0f),
                $"{OBSTACLES_DIR}/obs_pillar_tall.png", 2);
            PlaceProp(decorRoot.transform, "Pillar_Right", new Vector3(8.2f, -1.2f, 0f),
                $"{OBSTACLES_DIR}/obs_pillar_tall.png", 2);
        }

        private static void BuildRunGate(Vector3 pos)
        {
            var gateGo = new GameObject("LobbyRunGate");
            gateGo.transform.position = pos;

            var sr = gateGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4; // Nổi trước tường (2) nhưng nằm sau Player (5)

            Sprite[] frames = LoadSortedSprites("Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_strip.png");
            if (frames.Length > 0)
            {
                sr.sprite = frames[0];
                var controller = EnsureStripAnimatorController("LobbyGate_Idle", frames, 6f);
                var animator = gateGo.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
            }
            else
            {
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_01.png");
            }

            var col = gateGo.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.5f;

            var interact = gateGo.AddComponent<InteractionPoint>();
            interact.Configure(InteractionType.DungeonGate, "Vào Hầm Ngục", false, "InGame");

            CreateWorldLabel(gateGo.transform, "CỔNG HẦM NGỤC", new Vector3(0f, -1.55f, 0f), new Color(0.84f, 0.66f, 1f));
        }

        private static void BuildHeroStands()
        {
            var root = new GameObject("HeroSelectionZone");
            var db = HeroDatabaseSO.LoadDefault();
            if (db == null || db.Heroes == null) return;

            Sprite pedestalSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{OBSTACLES_DIR}/floor_pedestal_32x32.png");
            float startX = -7.8f;
            float spacing = 2.5f;

            for (int i = 0; i < db.Heroes.Count; i++)
            {
                HeroDataSO hero = db.Heroes[i];
                if (hero == null) continue;

                var standGo = new GameObject($"HeroStand_{hero.HeroId}");
                standGo.transform.SetParent(root.transform, false);
                standGo.transform.position = new Vector3(startX + i * spacing, 1.6f, 0f);

                if (pedestalSprite != null)
                {
                    var pedSr = standGo.AddComponent<SpriteRenderer>();
                    pedSr.sprite = pedestalSprite;
                    pedSr.sortingOrder = -3;
                }

                var previewGo = new GameObject("HeroPreview");
                previewGo.transform.SetParent(standGo.transform, false);
                previewGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                var previewSr = previewGo.AddComponent<SpriteRenderer>();
                previewSr.sprite = hero.Portrait;
                previewSr.sortingOrder = 2;

                var heroAnim = previewGo.AddComponent<SimpleSpriteStripAnimator>();

                var col = standGo.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.85f;

                standGo.AddComponent<HubInteractionTrigger>();
                var stand = standGo.AddComponent<HubHeroStand>();
                var label = CreateWorldLabel(standGo.transform, hero.HeroName, new Vector3(0f, -0.95f, 0f), Color.white);
                stand.Configure(hero, previewSr, label, heroAnim);
            }
        }

        private static void BuildNpcArea()
        {
            var root = new GameObject("NpcZone");

            var eldricData = EnsureNpcAsset("NpcDialogue_Eldric.asset", "Trưởng Làng Eldric", "Người Gác Sảnh", new[]
            {
                "Chào mừng chiến binh trở lại Sảnh Chờ!",
                "Bên trái là khu chọn Tướng — hãy đổi tướng tùy thích trước khi bước vào Cổng Hầm Ngục.",
                "Mỗi lượt vượt tầng sẽ mở khóa thêm nhiều phần thưởng ở các bản cập nhật tới."
            });
            CreateAnimatedNpcObject(root.transform, "NPC_Eldric", new Vector3(4.0f, 2.0f, 0f),
                "Assets/_Project/Art/Characters/Minions/Warrior/Tier2/WarriorT2_idle_strip.png",
                eldricData, new Color(0.95f, 0.80f, 0.34f));

            var lyraData = EnsureNpcAsset("NpcDialogue_Lyra.asset", "Học Giả Lyra", "Nghiên Cứu Cổ Ngữ", new[]
            {
                "Các viên pha lê EXP rơi ra từ quái vật có 3 cấp: Thường, x10 và x100.",
                "Thu thập đủ EXP để chọn thẻ Buff và tiến hóa Tướng Chính lên Tier 4!"
            });
            CreateAnimatedNpcObject(root.transform, "NPC_Lyra", new Vector3(6.8f, 2.0f, 0f),
                "Assets/_Project/Art/Characters/Minions/FrostMage/Tier2/FrostMageT2_idle_strip.png",
                lyraData, new Color(0.55f, 0.88f, 1f));

            var smithGo = new GameObject("NPC_Blacksmith");
            smithGo.transform.SetParent(root.transform, false);
            smithGo.transform.position = new Vector3(5.4f, -0.5f, 0f);
            var smithSr = smithGo.AddComponent<SpriteRenderer>();
            smithSr.sortingOrder = 2;
            Sprite[] smithFrames = LoadSortedSprites("Assets/_Project/Art/Characters/Minions/CatfolkDuelist/Tier2/CatfolkDuelistT2_idle_strip.png");
            if (smithFrames.Length > 0)
            {
                smithSr.sprite = smithFrames[0];
                var smithCtrl = EnsureStripAnimatorController("Npc_Blacksmith_Idle", smithFrames, 5f);
                var smithAnim = smithGo.AddComponent<Animator>();
                smithAnim.runtimeAnimatorController = smithCtrl;
            }
            var smithCol = smithGo.AddComponent<CircleCollider2D>();
            smithCol.isTrigger = true;
            smithCol.radius = 0.85f;
            var smithInteract = smithGo.AddComponent<InteractionPoint>();
            smithInteract.Configure(InteractionType.BlacksmithShop, "Thợ Rèn", false);
            CreateWorldLabel(smithGo.transform, "Thợ Rèn", new Vector3(0f, -0.95f, 0f), new Color(1f, 0.68f, 0.32f));
        }

        private static void BuildComingSoonArea()
        {
            var root = new GameObject("FutureFeaturesZone");

            CreateComingSoonObject(root.transform, "Station_CraftingTable", new Vector3(-5.6f, -4.4f, 0f),
                "Assets/_Project/Art/Props/prop_buff_altar.png",
                "Bàn Rèn Cổ Ngữ", "Nơi chế tạo và nâng cấp trang bị khởi đầu — tính năng đang phát triển.");

            CreateComingSoonObject(root.transform, "Station_PetGarden", new Vector3(0f, -4.4f, 0f),
                $"{OBSTACLES_DIR}/obs_chest.png",
                "Vườn Linh Thú", "Khu chăm sóc và chọn bạn đồng hành trước khi vào Run — tính năng đang phát triển.");

            CreateComingSoonObject(root.transform, "Station_ChallengeBoard", new Vector3(5.6f, -4.4f, 0f),
                $"{OBSTACLES_DIR}/obs_pillar_broken.png",
                "Bảng Thử Thách", "Nhiệm vụ hàng ngày và chế độ Boss Rush — tính năng đang phát triển.");
        }

        private static void CreateAnimatedNpcObject(Transform parent, string goName, Vector3 pos, string stripPath, NpcDialogueDataSO data, Color labelColor)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;

            Sprite[] frames = LoadSortedSprites(stripPath);
            if (frames.Length > 0)
            {
                sr.sprite = frames[0];
                var ctrl = EnsureStripAnimatorController($"{goName}_Idle", frames, 5f);
                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
            }

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;

            go.AddComponent<HubInteractionTrigger>();
            var npc = go.AddComponent<HubNpcController>();
            npc.Configure(data);
            CreateWorldLabel(go.transform, data.NpcName, new Vector3(0f, -0.95f, 0f), labelColor);
        }

        private static void CreateComingSoonObject(Transform parent, string goName, Vector3 pos, string spritePath, string title, string desc)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.color = new Color(0.84f, 0.86f, 0.92f, 0.95f);
            sr.sortingOrder = 1;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;

            go.AddComponent<HubInteractionTrigger>();
            var station = go.AddComponent<HubComingSoonStation>();
            station.Configure(title, desc);
            CreateWorldLabel(go.transform, $"{title}\n<size=75%><color=#9AA5B8>(Sắp ra mắt)</color></size>", new Vector3(0f, -1.05f, 0f), new Color(0.86f, 0.89f, 0.96f));
        }

        private static void PlaceProp(Transform parent, string name, Vector3 pos, string spritePath, int sortingOrder)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        private static RuntimeAnimatorController EnsureStripAnimatorController(string baseName, Sprite[] frames, float fps)
        {
            string clipPath = $"{LOBBY_ANIM_DIR}/{baseName}.anim";
            string ctrlPath = $"{LOBBY_ANIM_DIR}/{baseName}.controller";

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = Mathf.Max(1f, fps);
            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            var keyframes = new ObjectReferenceKeyframe[frames.Length];
            float frameTime = 1f / clip.frameRate;
            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameTime,
                    value = frames[i],
                };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            }

            var rootStateMachine = controller.layers[0].stateMachine;
            if (rootStateMachine.states.Length == 0)
            {
                var state = rootStateMachine.AddState(baseName);
                state.motion = clip;
                rootStateMachine.defaultState = state;
            }
            else
            {
                rootStateMachine.states[0].state.motion = clip;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Sprite[] LoadSortedSprites(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null || assets.Length == 0) return Array.Empty<Sprite>();
            var list = new List<Sprite>();
            foreach (var obj in assets)
            {
                if (obj is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return list.ToArray();
        }

        private static NpcDialogueDataSO EnsureNpcAsset(string fileName, string npcName, string role, string[] lines)
        {
            string assetPath = $"{HUB_SO_DIR}/{fileName}";
            var asset = AssetDatabase.LoadAssetAtPath<NpcDialogueDataSO>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<NpcDialogueDataSO>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("_npcName").stringValue = npcName;
            so.FindProperty("_roleTitle").stringValue = role;
            var linesProp = so.FindProperty("_dialogueLines");
            linesProp.ClearArray();
            for (int i = 0; i < lines.Length; i++)
            {
                linesProp.InsertArrayElementAtIndex(i);
                linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static TMP_Text CreateWorldLabel(Transform parent, string text, Vector3 localPos, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 2.6f;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 50;
            tmp.rectTransform.sizeDelta = new Vector2(4.0f, 1.0f);
            return tmp;
        }

        private static GameObject InstantiatePrefab(string path, Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[LobbyLivingRoomBuilder] Không tìm thấy prefab: {path}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance != null) instance.transform.position = pos;
            return instance;
        }

        private static void UpdateBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            if (File.Exists(Path.GetFullPath(LOBBY_SCENE_PATH)))
                list.Add(new EditorBuildSettingsScene(LOBBY_SCENE_PATH, true));
            if (File.Exists(Path.GetFullPath(INGAME_SCENE_PATH)))
                list.Add(new EditorBuildSettingsScene(INGAME_SCENE_PATH, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            string name = Path.GetFileName(assetFolder);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
#endif
