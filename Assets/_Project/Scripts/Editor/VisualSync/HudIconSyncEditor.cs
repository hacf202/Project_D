#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Project_D.Dungeon.Run;
using Project_D.Dungeon.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Imports the 10 32x32 pixel-art HUD icons into Assets/_Project/Art/UI/HUD,
    /// populates HudIconConfigSO, and wires icon references on RunHUD prefabs and scenes.
    /// </summary>
    public static class HudIconSyncEditor
    {
        private const string SOURCE_DIR = @"D:\AssetGame123\ui_icons\hud";
        private const string UI_ART_DIR = "Assets/_Project/Art/UI/HUD";
        private const string CONFIG_DIR = "Assets/_Project/ScriptableObjects/UI";
        private const string CONFIG_ASSET_PATH = "Assets/_Project/ScriptableObjects/UI/HudIconConfigSO.asset";

        private static readonly string[] HudIconFiles =
        {
            "Hud_Soul.png",
            "Hud_Enemy.png",
            "Hud_RoomNormal.png",
            "Hud_RoomElite.png",
            "Hud_RoomBoss.png",
            "Hud_RoomRest.png",
            "Hud_RoomShop.png",
            "Hud_RoomReward.png",
            "Hud_WaveFilled.png",
            "Hud_WaveEmpty.png",
            "Hud_Reroll.png",
            "Hud_MapArrow.png",
            "Map_ParchmentBg.png",
            "Map_TrailDash.png",
            "Hud_MapLock.png",
        };

        private static readonly string[] TargetPrefabs =
        {
            "Assets/_Project/Prefabs/UI/Panels/RunHUDPanel.prefab",
            "Assets/_Project/Prefabs/UI/GameCanvas.prefab",
        };

        private static readonly string[] TargetScenes =
        {
            "Assets/Scenes/InGame.unity",
        };

        [MenuItem("Project_D/UI/Sync & Wire HUD Icons", false, 31)]
        public static void SyncAndWireAll()
        {
            EnsureFolder("Assets/_Project/Art/UI");
            EnsureFolder(UI_ART_DIR);
            EnsureFolder("Assets/_Project/ScriptableObjects");
            EnsureFolder(CONFIG_DIR);

            foreach (string fileName in HudIconFiles)
            {
                string src = Path.Combine(SOURCE_DIR, fileName);
                string dst = Path.GetFullPath($"{UI_ART_DIR}/{fileName}");
                if (!File.Exists(src))
                {
                    Debug.LogWarning($"[HudIconSync] Missing source icon: {src}");
                    continue;
                }
                File.Copy(src, dst, true);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var sprites = new Dictionary<string, Sprite>();
            foreach (string fileName in HudIconFiles)
            {
                var sprite = ImportUiSprite($"{UI_ART_DIR}/{fileName}");
                if (sprite != null)
                {
                    sprites[fileName] = sprite;
                }
            }

            var config = CreateOrUpdateConfig(sprites);
            int wiredPrefabs = WirePrefabs(config);
            int wiredScenes = WireScenes(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[HudIconSync] Imported {sprites.Count}/10 sprites, updated {CONFIG_ASSET_PATH}, wired {wiredPrefabs} prefabs and {wiredScenes} scenes.");
        }

        private static HudIconConfigSO CreateOrUpdateConfig(Dictionary<string, Sprite> sprites)
        {
            var config = AssetDatabase.LoadAssetAtPath<HudIconConfigSO>(CONFIG_ASSET_PATH);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<HudIconConfigSO>();
                AssetDatabase.CreateAsset(config, CONFIG_ASSET_PATH);
            }

            var so = new SerializedObject(config);
            SetSpriteProp(so, "_soulIcon", sprites, "Hud_Soul.png");
            SetSpriteProp(so, "_enemyIcon", sprites, "Hud_Enemy.png");
            SetSpriteProp(so, "_waveFilledIcon", sprites, "Hud_WaveFilled.png");
            SetSpriteProp(so, "_waveEmptyIcon", sprites, "Hud_WaveEmpty.png");

            var roomMap = new (RunNodeType type, string file)[]
            {
                (RunNodeType.NormalBattle,  "Hud_RoomNormal.png"),
                (RunNodeType.EliteBattle,   "Hud_RoomElite.png"),
                (RunNodeType.MiniBoss,      "Hud_RoomBoss.png"),
                (RunNodeType.BossBattle,    "Hud_RoomBoss.png"),
                (RunNodeType.RestSite,      "Hud_RoomRest.png"),
                (RunNodeType.Shop,          "Hud_RoomShop.png"),
                (RunNodeType.StarterReward, "Hud_RoomReward.png"),
                (RunNodeType.BigReward,     "Hud_RoomReward.png"),
                (RunNodeType.BuffReward,    "Hud_RoomReward.png"),
            };

            var listProp = so.FindProperty("_roomIcons");
            listProp.ClearArray();
            for (int i = 0; i < roomMap.Length; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                var elem = listProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("NodeType").enumValueIndex = (int)roomMap[i].type;
                sprites.TryGetValue(roomMap[i].file, out var sp);
                elem.FindPropertyRelative("Icon").objectReferenceValue = sp;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            config.RebuildLookup();
            EditorUtility.SetDirty(config);
            return config;
        }

        private static int WirePrefabs(HudIconConfigSO config)
        {
            int count = 0;
            foreach (string prefabPath in TargetPrefabs)
            {
                if (!File.Exists(Path.GetFullPath(prefabPath))) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    bool changed = WireRunHudHierarchy(root, config);
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                        count++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        private static int WireScenes(HudIconConfigSO config)
        {
            int count = 0;
            string originalScenePath = SceneManager.GetActiveScene().path;
            foreach (string scenePath in TargetScenes)
            {
                if (!File.Exists(Path.GetFullPath(scenePath))) continue;
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool changed = false;
                foreach (var rootGo in scene.GetRootGameObjects())
                {
                    if (WireRunHudHierarchy(rootGo, config))
                    {
                        changed = true;
                    }
                }
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    count++;
                }
            }

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(Path.GetFullPath(originalScenePath)))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
            return count;
        }

        private static bool WireRunHudHierarchy(GameObject root, HudIconConfigSO config)
        {
            bool changed = false;
            var huds = root.GetComponentsInChildren<RunHUD>(true);
            for (int i = 0; i < huds.Length; i++)
            {
                var hud = huds[i];
                if (hud == null) continue;
                hud.ConfigureInEditor(config);
                EditorUtility.SetDirty(hud);
                changed = true;
            }
            return changed;
        }

        private static void SetSpriteProp(SerializedObject so, string propName, Dictionary<string, Sprite> sprites, string fileName)
        {
            var prop = so.FindProperty(propName);
            if (prop != null && sprites.TryGetValue(fileName, out var sprite))
            {
                prop.objectReferenceValue = sprite;
            }
        }

        private static Sprite ImportUiSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return null;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
