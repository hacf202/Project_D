using System.IO;
using UnityEditor;
using UnityEngine;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Cấu hình import Sprite 9-slice (Point, Uncompressed) cho bộ Oak & Crimson UI Frames
    /// và mini Stat Icons đồng bộ từ D:\AssetGame123.
    /// </summary>
    public static class UiThemeFrameSyncEditor
    {
        public const string FRAMES_DIR = "Assets/_Project/Art/UI/Frames";
        public const string STATS_DIR = "Assets/_Project/Art/UI/Stats";
        public const string UPGRADES_DIR = "Assets/_Project/Art/UI/Upgrades";
        public const string ABILITIES_SO_DIR = "Assets/_Project/ScriptableObjects/Abilities";
        public const string UPGRADES_SO_DIR = "Assets/_Project/ScriptableObjects/Upgrades";

        [MenuItem("Project_D/UI/Sync Pixel-Art UI Frames", false, 50)]
        public static void EnsureFramesImported()
        {
            ConfigureFolder(FRAMES_DIR, ResolveFrameBorder);
            ConfigureFolder(STATS_DIR, _ => Vector4.zero);
            AssetDatabase.Refresh();
        }

        [MenuItem("Project_D/UI/Sync & Assign Ability Icons", false, 52)]
        public static void SyncAndAssignAbilityIcons()
        {
            ConfigureFolder(UPGRADES_DIR, _ => Vector4.zero);
            AssetDatabase.Refresh();

            int assignedCount = 0;

            if (Directory.Exists(ABILITIES_SO_DIR))
            {
                string[] abilityAssets = Directory.GetFiles(ABILITIES_SO_DIR, "Ability_*.asset", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < abilityAssets.Length; i++)
                {
                    string assetPath = abilityAssets[i].Replace('\\', '/');
                    string iconName = Path.GetFileNameWithoutExtension(assetPath) + ".png";
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UPGRADES_DIR}/{iconName}");
                    if (sprite != null && AssignIconProperty(assetPath, sprite))
                    {
                        assignedCount++;
                    }
                }
            }

            var cardMap = new (string cardFile, string iconFile)[]
            {
                ("card_ability_bloodlust_player.asset", "Ability_BloodlustHarvest.png"),
                ("card_ability_guardian_shield.asset", "Ability_GuardianBarrier.png"),
                ("card_ability_team_heal_minions.asset", "Ability_AlliedHealPulse.png"),
            };

            foreach (var (cardFile, iconFile) in cardMap)
            {
                string cardPath = $"{UPGRADES_SO_DIR}/{cardFile}";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{UPGRADES_DIR}/{iconFile}");
                if (File.Exists(cardPath) && sprite != null && AssignIconProperty(cardPath, sprite))
                {
                    assignedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[UiThemeFrameSync] Đã đồng bộ và gán icon cho {assignedCount} Ability/Upgrade assets.");
        }

        private static bool AssignIconProperty(string assetPath, Sprite sprite)
        {
            Object obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (obj == null) return false;

            var so = new SerializedObject(obj);
            var prop = so.FindProperty("_icon");
            if (prop == null) return false;

            prop.objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(obj);
            return true;
        }

        public static Sprite LoadFrameSprite(string fileName)
        {
            string path = $"{FRAMES_DIR}/{fileName}";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                EnsureFramesImported();
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sp;
        }

        public static Sprite LoadStatIcon(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Vector4 ResolveFrameBorder(string fileName)
        {
            if (fileName.StartsWith("Ribbon_")) return new Vector4(12f, 8f, 12f, 8f);
            if (fileName.StartsWith("HudBar_")) return new Vector4(4f, 4f, 4f, 4f);
            return new Vector4(8f, 8f, 8f, 8f);
        }

        private static void ConfigureFolder(string folderPath, System.Func<string, Vector4> borderResolver)
        {
            if (!Directory.Exists(folderPath)) return;

            string[] files = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                Vector4 border = borderResolver(Path.GetFileName(assetPath));
                bool dirty = false;

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (importer.spriteBorder != border)
                {
                    importer.spriteBorder = border;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
