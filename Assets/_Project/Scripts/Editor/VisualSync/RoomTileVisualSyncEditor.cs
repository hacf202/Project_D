#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Project_D.Core;
using Project_D.Dungeon.Room;
using Project_D.Dungeon.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Project_D.EditorTools
{
    public static class RoomTileVisualSyncEditor
    {
        private const string SOURCE_DIR = @"D:\AssetGame123\environments\dungeon_pack";
        private const string FLOOR_TILES_DIR = "Assets/_Project/Art/Tiles/Floors";
        private const string FLOOR_ATLAS_PATH = "Assets/_Project/Art/Environment/atlas_floor-16x16.png";
        private const string WALL_ATLAS_PATH = "Assets/_Project/Art/Environment/atlas_walls_low-16x16.png";
        private const string WALL_RULE_TILE_PATH = "Assets/_Project/Art/Tiles/Walls/Wall_RuleTile.asset";
        private const string ROOMS_DIR = "Assets/_Project/Prefabs/Dungeon/Rooms";
        private const string PALETTE_PATH = "Assets/_Project/Art/Materials/DungeonPalette.prefab";

        private sealed class FloorPaletteSet
        {
            public TileBase[] CalmSlabs;
            public TileBase[] FlagStones;
            public TileBase[] Details;
            public TileBase PerimeterShadow;
            public TileBase CeremonialSlab;

            public bool IsValid => CalmSlabs != null && CalmSlabs.Length > 0 && CalmSlabs[0] != null;
        }

        [MenuItem("Project_D/Dungeon/Sync Room Floor & Wall Tiles", false, 2)]
        public static void SyncFromMenu()
        {
            CopyAtlasFromSource("atlas_floor-16x16.png", FLOOR_ATLAS_PATH);
            CopyAtlasFromSource("atlas_walls_low-16x16.png", WALL_ATLAS_PATH);

            AssetDatabase.ImportAsset(FLOOR_ATLAS_PATH, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(WALL_ATLAS_PATH, ImportAssetOptions.ForceUpdate);

            int ruleUpdates = UpdateWallRuleTileVariations();
            int refreshedRooms = RefreshAllRoomPrefabs();
            int sortingFixed = NormalizeWorldSortingOrders();
            RefreshPaletteTilemap();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[RoomTileVisualSync] Synced floor & wall atlases | Updated {ruleUpdates} RuleTile rules (end-caps + random brick variants) | Repainted {refreshedRooms} room prefabs | Normalized {sortingFixed} prefab sorting orders.");
        }

        public static void RemoveOldGatesMenu()
        {
            int cleared = RemoveOldGatesInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RoomTileVisualSync] Đã gỡ sprite cổng cũ khỏi Lobby, RoomPortal.prefab và {cleared} prefab phòng.");
        }

        [MenuItem("Project_D/Dungeon/Sync Gates & Violet Variants", false, 4)]
        public static void SyncAllGatesAndVariantsMenu()
        {
            SyncLobbyAndRoomGatesMenu();
            SyncVioletGateVariantsMenu();
        }

        public static void SyncLobbyAndRoomGatesMenu()
        {
            const string lobbyArtDir = "Assets/_Project/Art/Props/LobbyGate";
            const string roomArtDir = "Assets/_Project/Art/Props/RoomGate";
            const string lobbyIdle01Path = "Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_01.png";
            const string lobbyStripPath = "Assets/_Project/Art/Props/LobbyGate/LobbyGate_idle_strip.png";
            const string roomIdle01Path = "Assets/_Project/Art/Props/RoomGate/RoomGate_idle_01.png";
            const string roomStripPath = "Assets/_Project/Art/Props/RoomGate/RoomGate_idle_strip.png";
            const string roomMistStripPath = "Assets/_Project/Art/Props/RoomGate/RoomGate_mist_overlay_strip.png";
            const string roomSparkleStripPath = "Assets/_Project/Art/Props/RoomGate/PortalSparkle_pixel.png";
            const string roomSparkleMatPath = "Assets/_Project/Art/Props/RoomGate/PortalSparkle.mat";
            const string portalPrefabPath = "Assets/_Project/Prefabs/Dungeon/LevelDesign/RoomPortal.prefab";
            const string lobbyPath = "Assets/Scenes/Lobby.unity";

            EnsureFolderPath(lobbyArtDir);
            EnsureFolderPath(roomArtDir);

            CopyFileIfExists(Path.Combine(SOURCE_DIR, "lobby_gate", "LobbyGate_idle_01.png"), lobbyIdle01Path);
            CopyFileIfExists(Path.Combine(SOURCE_DIR, "lobby_gate", "LobbyGate_idle_strip.png"), lobbyStripPath);
            CopyFileIfExists(Path.Combine(SOURCE_DIR, "room_gate", "RoomGate_idle_01.png"), roomIdle01Path);
            CopyFileIfExists(Path.Combine(SOURCE_DIR, "room_gate", "RoomGate_idle_strip.png"), roomStripPath);
            CopyFileIfExists(Path.Combine(SOURCE_DIR, "room_gate", "RoomGate_mist_overlay_strip.png"), roomMistStripPath);
            CopyFileIfExists(Path.Combine(SOURCE_DIR, "room_gate", "PortalSparkle_pixel.png"), roomSparkleStripPath);

            AssetDatabase.Refresh();

            Vector2 gatePivot = new Vector2(0.5f, 0.08f);
            ConfigureGateSingle(lobbyIdle01Path, 16f, gatePivot);
            ConfigureGateStrip(lobbyStripPath, 42, 54, 4, 16f, "LobbyGate_idle", gatePivot);
            ConfigureGateSingle(roomIdle01Path, 16f, gatePivot);
            ConfigureGateStrip(roomStripPath, 44, 56, 4, 16f, "RoomGate_idle", gatePivot);
            ConfigureGateStrip(roomMistStripPath, 44, 56, 4, 16f, "RoomGate_mist", gatePivot);
            ConfigureGateStrip(roomSparkleStripPath, 8, 8, 2, 16f, "PortalSparkle", new Vector2(0.5f, 0.5f));

            Sprite[] lobbyFrames = LoadSortedStrip(lobbyStripPath);
            Sprite[] roomFrames = LoadSortedStrip(roomStripPath);
            Sprite[] mistFrames = LoadSortedStrip(roomMistStripPath);
            Sprite[] sparkleFrames = LoadSortedStrip(roomSparkleStripPath);
            Material sparkleMat = EnsurePortalSparkleMaterial(roomSparkleMatPath);

            if (lobbyFrames.Length == 0 || roomFrames.Length == 0 || mistFrames.Length == 0)
            {
                Debug.LogError("[RoomTileVisualSync] Thiếu frame cổng sau khi import! Hãy kiểm tra nguồn D:\\AssetGame123\\environments\\dungeon_pack.");
                return;
            }

            // 1. Cập nhật RoomPortal.prefab
            if (File.Exists(Path.GetFullPath(portalPrefabPath)))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(portalPrefabPath);
                if (root != null)
                {
                    try
                    {
                        ApplyRoomGateToObject(root, roomFrames, mistFrames, sparkleFrames, sparkleMat);
                        PrefabUtility.SaveAsPrefabAsset(root, portalPrefabPath);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            // 1.5. Cập nhật Tile entity RoomPortal.asset & Palette
            var roomGateIcon = AssetDatabase.LoadAssetAtPath<Sprite>(roomIdle01Path);
            var portalTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Tiles/Entities/RoomPortal.asset");
            if (portalTile != null && roomGateIcon != null)
            {
                portalTile.sprite = roomGateIcon;
                EditorUtility.SetDirty(portalTile);
            }
            RefreshPaletteTilemap();

            // 2. Đồng bộ toàn bộ RoomPortal_* trong 43 Room prefabs (bản unpacked chỉnh trực tiếp; bản nested prefab tự kế thừa RoomPortal.prefab)
            int updatedRooms = 0;
            int updatedPortals = 0;
            string fullRoomsDir = Path.GetFullPath(ROOMS_DIR);
            if (Directory.Exists(fullRoomsDir))
            {
                foreach (string fullPath in Directory.GetFiles(fullRoomsDir, "*.prefab", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = $"{ROOMS_DIR}/{Path.GetFileName(fullPath)}";
                    GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
                    if (root == null) continue;
                    try
                    {
                        var portals = root.GetComponentsInChildren<RoomPortal>(true);
                        if (portals.Length > 0)
                        {
                            bool changed = false;
                            for (int i = 0; i < portals.Length; i++)
                            {
                                if (PrefabUtility.IsPartOfPrefabInstance(portals[i].gameObject))
                                {
                                    // Đảm bảo không còn override cũ che mất prefab RoomPortal mới
                                    continue;
                                }
                                ApplyRoomGateToObject(portals[i].gameObject, roomFrames, mistFrames, sparkleFrames, sparkleMat);
                                updatedPortals++;
                                changed = true;
                            }
                            if (changed)
                            {
                                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                                updatedRooms++;
                            }
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            // 3. Đồng bộ DungeonGate trong Lobby.unity
            bool lobbyUpdated = false;
            if (File.Exists(Path.GetFullPath(lobbyPath)))
            {
                string prevScene = SceneManager.GetActiveScene().path;
                var lobbyScene = EditorSceneManager.OpenScene(lobbyPath, OpenSceneMode.Single);
                var lobbyGateGo = GameObject.Find("DungeonGate");
                if (lobbyGateGo != null)
                {
                    lobbyGateGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                    ConfigureStripAnimatorSerialized(lobbyGateGo, lobbyFrames, 5f, true, 5);

                    var boxCol = lobbyGateGo.GetComponent<BoxCollider2D>();
                    if (boxCol != null)
                    {
                        boxCol.isTrigger = true;
                        boxCol.size = new Vector2(2.2f, 2.2f);
                        boxCol.offset = new Vector2(0f, 0.85f);
                        EditorUtility.SetDirty(boxCol);
                    }

                    EditorUtility.SetDirty(lobbyGateGo);
                    EditorSceneManager.MarkSceneDirty(lobbyScene);
                    EditorSceneManager.SaveScene(lobbyScene);
                    lobbyUpdated = true;
                }
                if (!string.IsNullOrEmpty(prevScene) && prevScene != lobbyPath && File.Exists(Path.GetFullPath(prevScene)))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RoomTileVisualSync] Đã đồng bộ Cổng mới: LobbyGate={(lobbyUpdated ? "OK" : "Skipped")}, RoomPortal.prefab=OK, {updatedPortals} portal trong {updatedRooms} room prefabs.");
        }

        public static void SyncVioletGateVariantsMenu()
        {
            const string variantsRoot = "Assets/_Project/Art/Props/RoomGateVariants";
            const string portalConfigPath = "Assets/_Project/ScriptableObjects/Dungeon/PortalVisualConfig.asset";
            const string portalPrefabPath = "Assets/_Project/Prefabs/Dungeon/LevelDesign/RoomPortal.prefab";
            const string sparkleStripPath = "Assets/_Project/Art/Props/RoomGate/PortalSparkle_pixel.png";
            const string sparkleMatPath = "Assets/_Project/Art/Props/RoomGate/PortalSparkle.mat";

            EnsureFolderPath(variantsRoot);

            var specs = new (string srcFolder, string dstFolder, string prefix, int cellW, int cellH)[]
            {
                ("violet_gate_style1", "VioletGate1", "VioletGate1", 44, 56),
                ("violet_gate_style2", "VioletGate2", "VioletGate2", 44, 56),
                ("violet_gate_style3", "VioletGate3", "VioletGate3", 46, 56),
                ("violet_gate_style4", "VioletGate4", "VioletGate4", 44, 56),
            };

            foreach (var s in specs)
            {
                string dstDir = $"{variantsRoot}/{s.dstFolder}";
                EnsureFolderPath(dstDir);
                CopyFileIfExists(Path.Combine(SOURCE_DIR, s.srcFolder, $"{s.prefix}_idle_01.png"), $"{dstDir}/{s.prefix}_idle_01.png");
                CopyFileIfExists(Path.Combine(SOURCE_DIR, s.srcFolder, $"{s.prefix}_idle_strip.png"), $"{dstDir}/{s.prefix}_idle_strip.png");
                CopyFileIfExists(Path.Combine(SOURCE_DIR, s.srcFolder, $"{s.prefix}_mist_overlay_strip.png"), $"{dstDir}/{s.prefix}_mist_overlay_strip.png");
            }

            AssetDatabase.Refresh();

            Vector2 gatePivot = new Vector2(0.5f, 0.089f);
            var loadedIdle = new Dictionary<string, Sprite[]>();
            var loadedMist = new Dictionary<string, Sprite[]>();
            var loadedIcon = new Dictionary<string, Sprite>();

            foreach (var s in specs)
            {
                string dstDir = $"{variantsRoot}/{s.dstFolder}";
                string idle01 = $"{dstDir}/{s.prefix}_idle_01.png";
                string idleStrip = $"{dstDir}/{s.prefix}_idle_strip.png";
                string mistStrip = $"{dstDir}/{s.prefix}_mist_overlay_strip.png";

                ConfigureGateSingle(idle01, 16f, gatePivot);
                ConfigureGateStrip(idleStrip, s.cellW, s.cellH, 4, 16f, $"{s.prefix}_idle", gatePivot);
                ConfigureGateStrip(mistStrip, s.cellW, s.cellH, 4, 16f, $"{s.prefix}_mist", gatePivot);

                loadedIcon[s.prefix] = AssetDatabase.LoadAssetAtPath<Sprite>(idle01);
                loadedIdle[s.prefix] = LoadSortedStrip(idleStrip);
                loadedMist[s.prefix] = LoadSortedStrip(mistStrip);
            }

            // Gán từng style vào PortalVisualConfig.asset theo loại phòng
            var portalConfig = AssetDatabase.LoadAssetAtPath<PortalVisualConfigSO>(portalConfigPath);
            if (portalConfig != null)
            {
                var so = new SerializedObject(portalConfig);
                var entriesProp = so.FindProperty("_entries");
                if (entriesProp != null && entriesProp.isArray)
                {
                    for (int i = 0; i < entriesProp.arraySize; i++)
                    {
                        var entry = entriesProp.GetArrayElementAtIndex(i);
                        var nodeType = (RunNodeType)entry.FindPropertyRelative("NodeType").enumValueIndex;
                        string styleKey = nodeType switch
                        {
                            RunNodeType.Shop => "VioletGate2",
                            RunNodeType.BigReward => "VioletGate2",
                            RunNodeType.BuffReward => "VioletGate2",
                            RunNodeType.RestSite => "VioletGate3",
                            RunNodeType.EliteBattle => "VioletGate4",
                            RunNodeType.MiniBoss => "VioletGate4",
                            RunNodeType.BossBattle => "VioletGate4",
                            _ => "VioletGate1",
                        };

                        AssignSpriteArray(entry.FindPropertyRelative("GateIdleFrames"), loadedIdle[styleKey]);
                        AssignSpriteArray(entry.FindPropertyRelative("GateMistFrames"), loadedMist[styleKey]);
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(portalConfig);
                }
            }

            // Đặt VioletGate1 (Runic Obsidian) làm sprite mặc định trên RoomPortal.prefab, Tile palette & unpacked room portals
            Sprite[] defaultFrames = loadedIdle["VioletGate1"];
            Sprite[] defaultMist = loadedMist["VioletGate1"];
            Sprite[] sparkleFrames = LoadSortedStrip(sparkleStripPath);
            Material sparkleMat = EnsurePortalSparkleMaterial(sparkleMatPath);

            if (defaultFrames.Length > 0 && defaultMist.Length > 0 && File.Exists(Path.GetFullPath(portalPrefabPath)))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(portalPrefabPath);
                if (root != null)
                {
                    try
                    {
                        ApplyRoomGateToObject(root, defaultFrames, defaultMist, sparkleFrames, sparkleMat);
                        var anim = root.GetComponent<SimpleSpriteStripAnimator>();
                        if (anim != null) anim.Configure(defaultFrames, 6f, true);
                        PrefabUtility.SaveAsPrefabAsset(root, portalPrefabPath);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            var portalTile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Tiles/Entities/RoomPortal.asset");
            if (portalTile != null && loadedIcon["VioletGate1"] != null)
            {
                portalTile.sprite = loadedIcon["VioletGate1"];
                EditorUtility.SetDirty(portalTile);
            }
            RefreshPaletteTilemap();

            int updatedRooms = 0;
            int updatedPortals = 0;
            string fullRoomsDir = Path.GetFullPath(ROOMS_DIR);
            if (Directory.Exists(fullRoomsDir) && defaultFrames.Length > 0)
            {
                foreach (string fullPath in Directory.GetFiles(fullRoomsDir, "*.prefab", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = $"{ROOMS_DIR}/{Path.GetFileName(fullPath)}";
                    GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
                    if (root == null) continue;
                    try
                    {
                        var portals = root.GetComponentsInChildren<RoomPortal>(true);
                        if (portals.Length > 0)
                        {
                            bool changed = false;
                            for (int i = 0; i < portals.Length; i++)
                            {
                                if (PrefabUtility.IsPartOfPrefabInstance(portals[i].gameObject))
                                    continue;
                                ApplyRoomGateToObject(portals[i].gameObject, defaultFrames, defaultMist, sparkleFrames, sparkleMat);
                                updatedPortals++;
                                changed = true;
                            }
                            if (changed)
                            {
                                PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                                updatedRooms++;
                            }
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RoomTileVisualSync] Đã đồng bộ 4 Violet Gate Variants vào PortalVisualConfig.asset + RoomPortal.prefab + {updatedPortals} portal trong {updatedRooms} room prefabs.");
        }

        private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
        {
            if (prop == null) return;
            prop.ClearArray();
            if (sprites == null) return;
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static int RemoveOldGatesInternal()
        {
            const string lobbyPath = "Assets/Scenes/Lobby.unity";
            const string portalPrefabPath = "Assets/_Project/Prefabs/Dungeon/LevelDesign/RoomPortal.prefab";
            const string oldGateFolder = "Assets/_Project/Art/Props/DungeonGate";
            const string oldPurplePortal = "Assets/_Project/Art/Props/portal-purple_32px_scroller_outline_lit.png";

            // 1. Gỡ sprite ở RoomPortal.prefab (giữ collider + logic RoomPortal)
            if (File.Exists(Path.GetFullPath(portalPrefabPath)))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(portalPrefabPath);
                if (root != null)
                {
                    try
                    {
                        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) sr.sprite = null;
                        PrefabUtility.SaveAsPrefabAsset(root, portalPrefabPath);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            // 2. Gỡ sprite cổng cũ ở toàn bộ Room prefabs
            int updatedRooms = 0;
            string fullRoomsDir = Path.GetFullPath(ROOMS_DIR);
            if (Directory.Exists(fullRoomsDir))
            {
                foreach (string fullPath in Directory.GetFiles(fullRoomsDir, "*.prefab", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = $"{ROOMS_DIR}/{Path.GetFileName(fullPath)}";
                    GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
                    if (root == null) continue;
                    try
                    {
                        bool changed = false;
                        foreach (var portal in root.GetComponentsInChildren<Project_D.Dungeon.Room.RoomPortal>(true))
                        {
                            var sr = portal.GetComponent<SpriteRenderer>();
                            if (sr != null && sr.sprite != null)
                            {
                                sr.sprite = null;
                                changed = true;
                            }
                        }
                        if (changed)
                        {
                            PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                            updatedRooms++;
                        }
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
            }

            // 3. Gỡ sprite DungeonGate cũ ở Lobby.unity (giữ collider trigger đi hầm ngục cho tới khi chốt cổng mới)
            if (File.Exists(Path.GetFullPath(lobbyPath)))
            {
                string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
                var lobbyScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(lobbyPath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                var oldGateGo = GameObject.Find("DungeonGate");
                if (oldGateGo != null)
                {
                    foreach (var sr in oldGateGo.GetComponentsInChildren<SpriteRenderer>(true)) sr.sprite = null;
                    foreach (var mono in oldGateGo.GetComponents<MonoBehaviour>())
                    {
                        var so = new SerializedObject(mono);
                        var framesProp = so.FindProperty("_idleFrames");
                        if (framesProp != null && framesProp.isArray)
                        {
                            framesProp.ClearArray();
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                        var spriteProp = so.FindProperty("_idleSprite");
                        if (spriteProp != null)
                        {
                            spriteProp.objectReferenceValue = null;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lobbyScene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(lobbyScene);
                }
                if (!string.IsNullOrEmpty(prevScene) && prevScene != lobbyPath && File.Exists(Path.GetFullPath(prevScene)))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(prevScene, UnityEditor.SceneManagement.OpenSceneMode.Single);
                }
            }

            // 4. Xóa các file sprite cổng cũ không còn dùng
            if (AssetDatabase.IsValidFolder(oldGateFolder))
                AssetDatabase.DeleteAsset(oldGateFolder);
            if (File.Exists(Path.GetFullPath(oldPurplePortal)))
                AssetDatabase.DeleteAsset(oldPurplePortal);

            return updatedRooms;
        }

        private static void CopyAtlasFromSource(string fileName, string unityAssetPath)
        {
            string src = Path.Combine(SOURCE_DIR, fileName);
            string dst = Path.GetFullPath(unityAssetPath);
            if (File.Exists(src))
            {
                File.Copy(src, dst, true);
            }
        }

        private static int UpdateWallRuleTileVariations()
        {
            var ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(WALL_RULE_TILE_PATH);
            if (ruleTile == null)
            {
                Debug.LogWarning($"[RoomTileVisualSync] Wall_RuleTile not found at {WALL_RULE_TILE_PATH}");
                return 0;
            }

            var spritesByName = new Dictionary<string, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(WALL_ATLAS_PATH))
            {
                if (obj is Sprite sp)
                    spritesByName[sp.name] = sp;
            }

            // 1. Giữ nguyên End-Caps chuẩn
            var singleRuleMap = new Dictionary<int, string>
            {
                { 14, "atlas_walls_low-16x16_15" }, // wall on West -> Right End Cap
                { 16, "atlas_walls_low-16x16_14" }, // wall on East -> Left End Cap
                { 15, "atlas_walls_low-16x16_23" }, // wall on North -> Bottom End Cap
                { 17, "atlas_walls_low-16x16_0" },  // wall on South -> Top End Cap
            };

            // 2. Gán biến thể ngẫu nhiên cho các mặt tường hay lặp (Bottom, Top, Core, Horiz Thin)
            var randomRuleMap = new Dictionary<int, string[]>
            {
                { 11, new[] { "atlas_walls_low-16x16_40", "atlas_walls_low-16x16_28", "atlas_walls_low-16x16_29", "atlas_walls_low-16x16_30" } },
                { 10, new[] { "atlas_walls_low-16x16_4",  "atlas_walls_low-16x16_38", "atlas_walls_low-16x16_39" } },
                { 18, new[] { "atlas_walls_low-16x16_33", "atlas_walls_low-16x16_31", "atlas_walls_low-16x16_32" } },
                { 5,  new[] { "atlas_walls_low-16x16_37", "atlas_walls_low-16x16_25", "atlas_walls_low-16x16_41" } },
            };

            int updated = 0;
            foreach (var rule in ruleTile.m_TilingRules)
            {
                if (singleRuleMap.TryGetValue(rule.m_Id, out string spriteName) &&
                    spritesByName.TryGetValue(spriteName, out var sprite))
                {
                    rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single;
                    rule.m_Sprites = new[] { sprite };
                    updated++;
                }
                else if (randomRuleMap.TryGetValue(rule.m_Id, out string[] variantNames))
                {
                    var list = new List<Sprite>(variantNames.Length);
                    foreach (var vn in variantNames)
                    {
                        if (spritesByName.TryGetValue(vn, out var vSp) && vSp != null)
                            list.Add(vSp);
                    }
                    if (list.Count > 1)
                    {
                        rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
                        rule.m_PerlinScale = 0.28f;
                        rule.m_Sprites = list.ToArray();
                        updated++;
                    }
                }
            }

            if (updated > 0)
            {
                EditorUtility.SetDirty(ruleTile);
            }
            return updated;
        }

        private static FloorPaletteSet LoadFloorPaletteSet()
        {
            TileBase LoadFloorTile(int index)
            {
                return AssetDatabase.LoadAssetAtPath<TileBase>($"{FLOOR_TILES_DIR}/atlas_floor-16x16_{index}.asset");
            }

            var calm = new List<TileBase>();
            foreach (int idx in new[] { 40, 41, 42, 32, 33 })
            {
                var t = LoadFloorTile(idx);
                if (t != null) calm.Add(t);
            }

            var flags = new List<TileBase>();
            foreach (int idx in new[] { 2, 3, 0, 1 })
            {
                var t = LoadFloorTile(idx);
                if (t != null) flags.Add(t);
            }

            var details = new List<TileBase>();
            foreach (int idx in new[] { 4, 5, 6 })
            {
                var t = LoadFloorTile(idx);
                if (t != null) details.Add(t);
            }

            return new FloorPaletteSet
            {
                CalmSlabs = calm.ToArray(),
                FlagStones = flags.ToArray(),
                Details = details.ToArray(),
                PerimeterShadow = LoadFloorTile(43),
                CeremonialSlab = LoadFloorTile(44),
            };
        }

        /// <summary>
        /// Sơn lại nền gạch tự nhiên (hạn chế lặp sọc bàn cờ): ~74% đá phẳng dịu mắt,
        /// ~18% phiến đá lớn chuyển nhịp, ~8% vết nứt/rêu nhỏ, kèm viền bóng cạnh tường và bệ nghi lễ.
        /// </summary>
        public static void PaintOrganicFloor(Tilemap floorTm, Tilemap wallsTm, GameObject roomRoot, BoundsInt? overrideBounds = null)
        {
            if (floorTm == null) return;
            var palette = LoadFloorPaletteSet();
            if (!palette.IsValid) return;

            BoundsInt bounds = overrideBounds ?? floorTm.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0) return;

            var accentCells = CollectAccentAnchorCells(roomRoot);
            int seed = roomRoot != null ? roomRoot.name.GetHashCode() : 17;

            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    var pos = new Vector3Int(x, y, 0);
                    if (!overrideBounds.HasValue && !floorTm.HasTile(pos)) continue;

                    bool nearWall = wallsTm != null && IsAdjacentToWall(wallsTm, x, y);
                    bool nearAccent = IsNearAccent(accentCells, x, y);

                    uint h = SpatialHash(x, y, seed);
                    int roll = (int)(h % 100u);

                    TileBase chosen;
                    if (nearAccent && palette.CeremonialSlab != null && (roll < 75 || (x + y) % 2 == 0))
                    {
                        chosen = palette.CeremonialSlab;
                    }
                    else if (nearWall && palette.PerimeterShadow != null && roll < 70)
                    {
                        chosen = palette.PerimeterShadow;
                    }
                    else if (roll < 8 && palette.Details.Length > 0)
                    {
                        chosen = palette.Details[(h >> 8) % (uint)palette.Details.Length];
                    }
                    else if (roll < 26 && palette.FlagStones.Length > 0)
                    {
                        chosen = palette.FlagStones[(h >> 12) % (uint)palette.FlagStones.Length];
                    }
                    else
                    {
                        chosen = palette.CalmSlabs[(h >> 16) % (uint)palette.CalmSlabs.Length];
                    }

                    floorTm.SetTile(pos, chosen);
                    floorTm.SetTileFlags(pos, TileFlags.None);

                    // Biến thiên sắc độ nhẹ từng viên để triệt tiêu cảm giác copy-paste
                    float lum = nearWall ? 0.91f + ((h >> 20) % 5u) * 0.01f : 0.95f + ((h >> 20) % 8u) * 0.01f;
                    float coolShift = ((h >> 24) % 3u) * 0.012f;
                    floorTm.SetColor(pos, new Color(lum, lum + 0.005f, Mathf.Min(1f, lum + coolShift), 1f));
                }
            }

            floorTm.RefreshAllTiles();
        }

        private static bool IsAdjacentToWall(Tilemap wallsTm, int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    if (wallsTm.HasTile(new Vector3Int(x + dx, y + dy, 0))) return true;
                }
            }
            return false;
        }

        private static List<Vector2Int> CollectAccentAnchorCells(GameObject roomRoot)
        {
            var cells = new List<Vector2Int>(8);
            if (roomRoot == null) return cells;

            Transform spRoot = roomRoot.transform.Find("SpawnPoints");
            if (spRoot == null) return cells;

            foreach (string subName in new[] { "Portals", "Interactions" })
            {
                Transform sub = spRoot.Find(subName);
                if (sub == null) continue;
                for (int i = 0; i < sub.childCount; i++)
                {
                    Vector3 p = sub.GetChild(i).localPosition;
                    cells.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
                }
            }
            return cells;
        }

        private static bool IsNearAccent(List<Vector2Int> accents, int x, int y)
        {
            for (int i = 0; i < accents.Count; i++)
            {
                int dx = Mathf.Abs(x - accents[i].x);
                int dy = Mathf.Abs(y - accents[i].y);
                if (dx <= 1 && dy <= 1) return true;
            }
            return false;
        }

        private static uint SpatialHash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)seed * 83492791u;
                h ^= h >> 16;
                h *= 0x85ebca6bu;
                h ^= h >> 13;
                h *= 0xc2b2ae35u;
                h ^= h >> 16;
                return h;
            }
        }

        private static int RefreshAllRoomPrefabs()
        {
            string fullRoomsDir = Path.GetFullPath(ROOMS_DIR);
            if (!Directory.Exists(fullRoomsDir))
                return 0;

            int count = 0;
            foreach (string fullPath in Directory.GetFiles(fullRoomsDir, "*.prefab", SearchOption.TopDirectoryOnly))
            {
                string assetPath = $"{ROOMS_DIR}/{Path.GetFileName(fullPath)}";
                GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
                if (root == null) continue;

                try
                {
                    Tilemap floorTm = null;
                    Tilemap wallsTm = null;

                    foreach (var tm in root.GetComponentsInChildren<Tilemap>(true))
                    {
                        string tmName = tm.gameObject.name;
                        if (tmName.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0) floorTm = tm;
                        else if (tmName.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) >= 0) wallsTm = tm;
                    }

                    if (floorTm != null)
                    {
                        PaintOrganicFloor(floorTm, wallsTm, root);
                    }

                    if (wallsTm != null)
                    {
                        wallsTm.RefreshAllTiles();
                    }

                    foreach (var rend in root.GetComponentsInChildren<TilemapRenderer>(true))
                    {
                        string goName = rend.gameObject.name;
                        if (goName.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            rend.mode = TilemapRenderer.Mode.Individual;
                            rend.sortingOrder = 1;
                        }
                        else if (goName.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            rend.sortingOrder = -10;
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        private static int NormalizeWorldSortingOrders()
        {
            int updated = 0;
            string[] unitAndProjectilePaths =
            {
                "Assets/_Project/Prefabs/Enemies/ArmoredGolem.prefab",
                "Assets/_Project/Prefabs/Enemies/DummyTarget.prefab",
                "Assets/_Project/Prefabs/Enemies/Bosses/Boss_InfernoOverlord.prefab",
                "Assets/_Project/Prefabs/Enemies/Bosses/Boss_NecromancerKing.prefab",
                "Assets/_Project/Prefabs/Enemies/Bosses/MiniBoss_BoneGolem.prefab",
                "Assets/_Project/Prefabs/Enemies/Bosses/MiniBoss_VoidWatcher.prefab",
                "Assets/_Project/Prefabs/Projectiles/EnemyProjectile.prefab",
                "Assets/_Project/Prefabs/Minions/MinionProjectile.prefab",
                "Assets/_Project/Prefabs/Minions/MinionProjectile_TripleDart.prefab"
            };

            foreach (string path in unitAndProjectilePaths)
            {
                if (SetPrefabSpriteSortingOrder(path, 5)) updated++;
            }

            if (SetPrefabSpriteSortingOrder("Assets/_Project/Prefabs/Pickups/ExpGem.prefab", -2)) updated++;
            return updated;
        }

        private static bool SetPrefabSpriteSortingOrder(string assetPath, int targetOrder)
        {
            if (!File.Exists(Path.GetFullPath(assetPath))) return false;

            GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
            if (root == null) return false;

            try
            {
                bool changed = false;
                var sr = root.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sortingOrder != targetOrder)
                {
                    sr.sortingOrder = targetOrder;
                    changed = true;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                }
                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureFolderPath(string assetFolder)
        {
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void CopyFileIfExists(string sourceFullPath, string destAssetPath)
        {
            if (File.Exists(sourceFullPath))
                File.Copy(sourceFullPath, Path.GetFullPath(destAssetPath), true);
        }

        private static void ConfigureGateSingle(string assetPath, float ppu, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void ConfigureGateStrip(string assetPath, int cellW, int cellH, int frameCount, float ppu, string prefix, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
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
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = pivot
                };
            }
            importer.spritesheet = metas;
#pragma warning restore 0618
            importer.SaveAndReimport();
        }

        private static Sprite[] LoadSortedStrip(string assetPath)
        {
            var list = new List<Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static void ConfigureStripAnimatorSerialized(GameObject target, Sprite[] frames, float fps, bool loop, int sortingOrder, Material sharedMaterial = null)
        {
            var sr = target.GetComponent<SpriteRenderer>();
            if (sr == null) sr = target.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.color = Color.white;
            sr.sortingOrder = sortingOrder;
            if (sharedMaterial != null) sr.sharedMaterial = sharedMaterial;
            EditorUtility.SetDirty(sr);

            var anim = target.GetComponent<SimpleSpriteStripAnimator>();
            if (anim == null) anim = target.AddComponent<SimpleSpriteStripAnimator>();

            var so = new SerializedObject(anim);
            var framesProp = so.FindProperty("_frames");
            framesProp.ClearArray();
            framesProp.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++)
            {
                framesProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
            so.FindProperty("_fps").floatValue = fps;
            so.FindProperty("_loop").boolValue = loop;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(anim);
        }

        private static Material EnsurePortalSparkleMaterial(string matAssetPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ??
                                Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) return null;
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matAssetPath);
            }
            return mat;
        }

        private static ParticleSystem ConfigureChargeSparkles(GameObject portalGo, Sprite[] sparkleFrames, Material sparkleMat)
        {
            Transform tr = portalGo.transform.Find("ChargeSparkles");
            GameObject go = tr != null ? tr.gameObject : new GameObject("ChargeSparkles");
            if (tr == null) go.transform.SetParent(portalGo.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 2.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.64f);
            main.startColor = Color.white;
            main.gravityModifier = -0.18f;
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 4f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.55f, 1.8f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.25f),
                new Keyframe(0.35f, 1f),
                new Keyframe(1f, 0f)));

            var tsa = ps.textureSheetAnimation;
            if (sparkleFrames != null && sparkleFrames.Length > 0)
            {
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Sprites;
                while (tsa.spriteCount > 0) tsa.RemoveSprite(0);
                for (int i = 0; i < sparkleFrames.Length; i++)
                {
                    if (sparkleFrames[i] != null) tsa.AddSprite(sparkleFrames[i]);
                }
                tsa.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, sparkleFrames.Length);
                tsa.cycleCount = 2;
            }

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.sortingOrder = 4;
                if (sparkleMat != null) psr.sharedMaterial = sparkleMat;
            }

            EditorUtility.SetDirty(ps);
            EditorUtility.SetDirty(go);
            return ps;
        }

        private static void ApplyRoomGateToObject(GameObject portalGo, Sprite[] gateFrames, Sprite[] mistFrames, Sprite[] sparkleFrames, Material sparkleMat)
        {
            portalGo.transform.localScale = Vector3.one;
            // Đặt tường (1) < cổng (2) < sương (3) < hạt (4) < nhân vật/quái (5)
            ConfigureStripAnimatorSerialized(portalGo, gateFrames, 5f, true, 2);
            var rootSr = portalGo.GetComponent<SpriteRenderer>();

            Transform mistTr = portalGo.transform.Find("MistOverlay");
            GameObject mistGo = mistTr != null ? mistTr.gameObject : new GameObject("MistOverlay");
            if (mistTr == null)
            {
                mistGo.transform.SetParent(portalGo.transform, false);
            }
            mistGo.transform.localPosition = Vector3.zero;
            mistGo.transform.localRotation = Quaternion.identity;
            mistGo.transform.localScale = Vector3.one;
            ConfigureStripAnimatorSerialized(mistGo, mistFrames, 5f, true, 3, rootSr != null ? rootSr.sharedMaterial : null);
            var mistSr = mistGo.GetComponent<SpriteRenderer>();

            // Đảm bảo hitbox là BoxCollider2D hình vuông khớp khung cổng (tạo Box trước rồi mới gỡ Circle do [RequireComponent(Collider2D)])
            var boxCol = portalGo.GetComponent<BoxCollider2D>();
            if (boxCol == null) boxCol = portalGo.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = true;
            boxCol.size = new Vector2(2.2f, 2.2f);
            boxCol.offset = new Vector2(0f, 0.85f);
            EditorUtility.SetDirty(boxCol);

            var oldCircleCol = portalGo.GetComponent<CircleCollider2D>();
            if (oldCircleCol != null)
            {
                UnityEngine.Object.DestroyImmediate(oldCircleCol, true);
            }

            ParticleSystem sparklePs = ConfigureChargeSparkles(portalGo, sparkleFrames, sparkleMat);

            var portalComp = portalGo.GetComponent<RoomPortal>();
            if (portalComp != null)
            {
                var so = new SerializedObject(portalComp);
                var portalRendererProp = so.FindProperty("_portalRenderer");
                if (portalRendererProp != null) portalRendererProp.objectReferenceValue = rootSr;
                var mistRendererProp = so.FindProperty("_mistTintRenderer");
                if (mistRendererProp != null) mistRendererProp.objectReferenceValue = mistSr;
                var sparkleProp = so.FindProperty("_chargeParticles");
                if (sparkleProp != null) sparkleProp.objectReferenceValue = sparklePs;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(portalComp);
            }
        }

        private static void RefreshPaletteTilemap()
        {
            if (File.Exists(Path.GetFullPath(PALETTE_PATH)))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(PALETTE_PATH);
                if (root != null)
                {
                    try
                    {
                        foreach (var tm in root.GetComponentsInChildren<Tilemap>(true))
                            tm.RefreshAllTiles();
                        PrefabUtility.SaveAsPrefabAsset(root, PALETTE_PATH);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }
            }
        }
    }
}
#endif
