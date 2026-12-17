#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Project_D.Combat;
using Project_D.Core;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Minions;
using Project_D.Minions.UI;
using Project_D.Sandbox;
using Project_D.Upgrades;

namespace Project_D.EditorTools
{
    public static class CombatSandboxSceneEditor
    {
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";

        [MenuItem("Project_D/Scenes/Create & Open Combat Test Sandbox", false, 25)]
        public static void CreateAndOpenSandboxScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            InstantiatePrefab("Assets/_Project/Prefabs/Environment/GlobalLight2D.prefab", Vector3.zero);
            var camGo = InstantiatePrefab("Assets/_Project/Prefabs/Core/MainCamera.prefab", new Vector3(0f, -2f, -10f));
            InstantiatePrefab("Assets/_Project/Prefabs/Core/EventSystem.prefab", Vector3.zero);

            // Phòng mẫu có tường và 4 cột đá để test va chạm, tầm nhìn, Y-Sort và vùng độc/cảnh báo
            InstantiatePrefab("Assets/_Project/Prefabs/Dungeon/Rooms/Room_Normal_FourPillars.prefab", Vector3.zero);

            // Các Manager lõi (không gắn DungeonManager để tránh auto-wave khi đang test)
            InstantiatePrefab("Assets/_Project/Prefabs/Core/PoolManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/DamageTextManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/PanelQueueManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/FlowFieldManager.prefab", Vector3.zero);
            InstantiatePrefab("Assets/_Project/Prefabs/Core/MinionManager.prefab", Vector3.zero);
            var upgradeManagerGo = InstantiatePrefab("Assets/_Project/Prefabs/Core/UpgradeManager.prefab", Vector3.zero);

            // Player + Bia tập bắn khởi đầu
            var playerGo = InstantiatePrefab("Assets/_Project/Prefabs/Player/Player.prefab", new Vector3(0f, -2f, 0f));
            if (camGo != null && playerGo != null && camGo.TryGetComponent<CameraFollow>(out var camFollow))
            {
                var camSo = new SerializedObject(camFollow);
                camSo.FindProperty("_target").objectReferenceValue = playerGo.transform;
                camSo.ApplyModifiedPropertiesWithoutUndo();
            }
            InstantiatePrefab("Assets/_Project/Prefabs/Enemies/DummyTarget.prefab", new Vector3(4.2f, -2f, 0f));

            // UI GameCanvas (đã dọn các nút thừa: RosterBar, RecipeList, GoldHUD, InventoryBtn)
            var canvasGo = InstantiatePrefab("Assets/_Project/Prefabs/UI/GameCanvas.prefab", Vector3.zero);
            WireUpgradeManagerToCanvas(upgradeManagerGo, canvasGo);
            CleanSandboxCanvas(canvasGo);
            if (canvasGo != null && canvasGo.TryGetComponent<Canvas>(out var hudCanvas))
            {
                Project_D.UI.Editor.RunStatsPanelBuilderEditor.AttachPrefabToCanvasIfAvailable(hudCanvas);
            }

            // Combat Test Sandbox Controller + toàn bộ catalog vũ khí/đòn đánh/quái/lính
            var sandboxGo = new GameObject("CombatTestSandbox", typeof(CombatTestSandboxController));
            var sandbox = sandboxGo.GetComponent<CombatTestSandboxController>();
            PopulateSandboxCatalog(sandbox);

            EditorSceneManager.SaveScene(scene, SANDBOX_SCENE_PATH);
            AssetDatabase.Refresh();
            Debug.Log($"[CombatSandboxScene] Đã tạo và mở scene test: {SANDBOX_SCENE_PATH} (Nhấn Play để test toàn bộ đòn đánh & cơ chế).");
        }

        private static GameObject InstantiatePrefab(string assetPath, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[CombatSandboxScene] Không tìm thấy prefab: {assetPath}");
                return null;
            }
            var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (go != null) go.transform.position = position;
            return go;
        }

        private static void WireUpgradeManagerToCanvas(GameObject upgradeManagerGo, GameObject canvasGo)
        {
            if (upgradeManagerGo == null || canvasGo == null) return;
            var um = upgradeManagerGo.GetComponent<UpgradeManager>();
            Transform levelUpPanel = canvasGo.transform.Find("LevelUpPanel");
            if (um != null && levelUpPanel != null)
            {
                var so = new SerializedObject(um);
                so.FindProperty("_levelUpPanel").objectReferenceValue = levelUpPanel.gameObject;
                so.FindProperty("_cardsContainer").objectReferenceValue = levelUpPanel;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CleanSandboxCanvas(GameObject canvasGo)
        {
            if (canvasGo == null) return;

            LobbyAndEquipmentSetupEditor.CleanHudHierarchy(canvasGo.transform);

            // CombatTestSandbox không có SettingsPanel -> gỡ nút Btn_Settings mồ côi để tránh đè lên nút Đóng Test [F1]
            if (canvasGo.GetComponentInChildren<Project_D.UI.Settings.SettingsPanelUI>(true) == null)
            {
                Transform btnSettings = FindChildRecursive(canvasGo.transform, "Btn_Settings");
                if (btnSettings != null) Object.DestroyImmediate(btnSettings.gameObject);
            }
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }

        private static void PopulateSandboxCatalog(CombatTestSandboxController sandbox)
        {
            var so = new SerializedObject(sandbox);
            AssignArray<WeaponDataSO>(so, "_weapons", "Assets/_Project/ScriptableObjects/Weapons");
            AssignArray<EnemyAttackSO>(so, "_sharedAttacks", "Assets/_Project/ScriptableObjects/EnemyAttacks");
            AssignArray<EnemyDataSO>(so, "_enemyDatas", "Assets/_Project/ScriptableObjects/Enemies");
            AssignArray<MinionDataSO>(so, "_minionDatas", "Assets/_Project/ScriptableObjects/Minions");
            AssignPrefabs(so, "_standaloneEnemyPrefabs", "Assets/_Project/Prefabs/Enemies");
            so.FindProperty("_expGemPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Pickups/ExpGem.prefab");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray<T>(SerializedObject so, string propName, string folder) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            var items = new List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) items.Add(asset);
            }
            var prop = so.FindProperty(propName);
            prop.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void AssignPrefabs(SerializedObject so, string propName, string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            var items = new List<GameObject>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset != null) items.Add(asset);
            }
            var prop = so.FindProperty(propName);
            prop.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
#endif
