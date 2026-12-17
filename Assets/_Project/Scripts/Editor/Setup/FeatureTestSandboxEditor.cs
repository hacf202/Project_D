#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Project_D.Dungeon.Room;
using Project_D.Minions;
using Project_D.Sandbox;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Dựng Scene FeatureTestSandbox.unity để test nhanh toàn bộ các tính năng mới:
    /// - Thanh Merge Lính Nhanh (^^2, ^^3, ^^4, bo tròn, sort dưới lên)
    /// - EXP mới (scale 50%, SortingOrder > tường)
    /// - Bảng thông báo Dọn Sạch Phòng & Lên Tier 2/3/4
    /// - Sprite RestSite_Campfire, Buff_Altar và hitbox RoomPortal mới
    /// </summary>
    public static class FeatureTestSandboxEditor
    {
        private const string SCENE_PATH = "Assets/Scenes/FeatureTestSandbox.unity";

        [MenuItem("Project_D/Setup/Build Feature Test Scene", false, 20)]
        public static void BuildFeatureTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Core & Managers
            InstantiatePrefab("Assets/_Project/Prefabs/Core/MainCamera.prefab", new Vector3(0f, 0f, -10f));
            InstantiatePrefab("Assets/_Project/Prefabs/Environment/GlobalLight2D.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/EventSystem.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/PanelQueueManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/PoolManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/MinionManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/UpgradeManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/DamageTextManager.prefab", Vector3.zero);

            // 2. Player & GameCanvas
            var playerGo = InstantiatePrefab("Assets/_Project/Prefabs/Player/Player.prefab", new Vector3(0f, -1.2f, 0f));
            if (playerGo != null) playerGo.tag = "Player";
            InstantiatePrefab("Assets/_Project/Prefabs/UI/GameCanvas.prefab", Vector3.zero);

            // 3. Phòng Dungeon Test + 1 khối tường giữa phòng để kiểm tra EXP nổi trên tường
            BuildTestDungeonRoom();

            // 4. Các đối tượng vừa nâng cấp: RestSite_Campfire, Buff_Altar, RoomPortal
            InstantiatePrefab("Assets/_Project/Prefabs/Dungeon/LevelDesign/RestSite_Campfire.prefab", new Vector3(-4.5f, 1.8f, 0f));
            InstantiatePrefab("Assets/_Project/Prefabs/Dungeon/LevelDesign/Buff_Altar.prefab", new Vector3(4.5f, 1.8f, 0f));
            var portalGo = InstantiatePrefab("Assets/_Project/Prefabs/Dungeon/LevelDesign/RoomPortal.prefab", new Vector3(0f, 4.2f, 0f));

            // 5. Controller Bảng Test Nhanh
            var ctrlGo = new GameObject("FeatureTestController");
            var ctrl = ctrlGo.AddComponent<FeatureTestSandboxController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("_expGemPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Pickups/ExpGem.prefab");
            if (portalGo != null)
            {
                so.FindProperty("_testPortal").objectReferenceValue = portalGo.GetComponent<RoomPortal>();
            }

            string[] t1Paths =
            {
                "Assets/_Project/ScriptableObjects/Minions/Minion_minion_warrior_T1.asset",
                "Assets/_Project/ScriptableObjects/Minions/Minion_minion_archer_T1.asset",
                "Assets/_Project/ScriptableObjects/Minions/Minion_minion_frost_mage_T1.asset",
                "Assets/_Project/ScriptableObjects/Minions/Minion_minion_catfolk_duelist_T1.asset",
            };
            var listProp = so.FindProperty("_t1Minions");
            listProp.ClearArray();
            for (int i = 0; i < t1Paths.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<MinionDataSO>(t1Paths[i]);
                if (asset == null) continue;
                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = asset;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, SCENE_PATH);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[FeatureTestSandboxEditor] Đã dựng xong Assets/Scenes/FeatureTestSandbox.unity. Bấm Play để test!");
        }

        private static void BuildTestDungeonRoom()
        {
            var gridGo = new GameObject("TestDungeonGrid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(gridGo.transform, false);
            var floorMap = floorGo.AddComponent<Tilemap>();
            floorGo.AddComponent<TilemapRenderer>().sortingOrder = -10;

            var wallGo = new GameObject("Walls");
            wallGo.transform.SetParent(gridGo.transform, false);
            var wallMap = wallGo.AddComponent<Tilemap>();
            wallGo.AddComponent<TilemapRenderer>().sortingOrder = 10;
            wallGo.AddComponent<TilemapCollider2D>();

            var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Floors/atlas_floor-16x16_0.asset");
            var wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Walls/Wall_RuleTile.asset");

            const int minX = -10, maxX = 9;
            const int minY = -7, maxY = 6;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var pos = new Vector3Int(x, y, 0);
                    if (floorTile != null) floorMap.SetTile(pos, floorTile);
                    bool isBorder = (x == minX || x == maxX || y == minY || y >= maxY - 1);
                    bool isTestWallBlock = (x >= -4 && x <= -2 && y >= -4 && y <= -3) || (x >= 2 && x <= 4 && y >= -4 && y <= -3);
                    if ((isBorder || isTestWallBlock) && wallTile != null)
                    {
                        wallMap.SetTile(pos, wallTile);
                    }
                }
            }
        }

        private static GameObject InstantiatePrefab(string path, Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[FeatureTestSandboxEditor] Không tìm thấy prefab: {path}");
                return null;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance != null) instance.transform.position = pos;
            return instance;
        }
    }
}
#endif
