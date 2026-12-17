#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Project_D.Upgrades;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Copies the 10 pixel-art 32x32 buff icons into Assets/_Project/Art/UI/Upgrades,
    /// configures crisp Point/Uncompressed Sprite import settings, and wires _icon
    /// on all 10 buff UpgradeDataSO cards.
    /// </summary>
    public static class UpgradeIconSyncEditor
    {
        private const string SOURCE_DIR = @"D:\AssetGame123\ui_icons\buffs";
        private const string UI_ART_DIR = "Assets/_Project/Art/UI/Upgrades";
        private const string UPGRADE_SO_DIR = "Assets/_Project/ScriptableObjects/Upgrades";

        [MenuItem("Project_D/Upgrades/Sync Player & Legion Buff Icons", false, 30)]
        public static void SyncFromMenu()
        {
            EnsureFolder("Assets/_Project/Art/UI");
            EnsureFolder(UI_ART_DIR);

            var cardToIcon = new Dictionary<string, string>
            {
                { "Card_MultiShot.asset",          "Buff_MultiShot.png" },
                { "Card_Damage.asset",             "Buff_Damage.png" },
                { "Card_FireRate.asset",           "Buff_FireRate.png" },
                { "Card_Magnet.asset",             "Buff_Magnet.png" },
                { "Card_MoveSpeed.asset",          "Buff_MoveSpeed.png" },
                { "Card_HealthRegen.asset",        "Buff_HealthRegen.png" },
                { "Card_MinionDamage.asset",       "Buff_MinionDamage.png" },
                { "Card_MinionAttackSpeed.asset",  "Buff_MinionAttackSpeed.png" },
                { "Card_MinionMaxHealth.asset",    "Buff_MinionMaxHealth.png" },
                { "Card_MinionRespawnSpeed.asset", "Buff_MinionRespawnSpeed.png" },
            };

            foreach (var fileName in cardToIcon.Values)
            {
                string src = Path.Combine(SOURCE_DIR, fileName);
                string dst = Path.GetFullPath($"{UI_ART_DIR}/{fileName}");
                if (File.Exists(src))
                {
                    File.Copy(src, dst, true);
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int wiredCount = 0;
            foreach (var kvp in cardToIcon)
            {
                string spritePath = $"{UI_ART_DIR}/{kvp.Value}";
                var sprite = ImportUiSprite(spritePath);
                string cardPath = $"{UPGRADE_SO_DIR}/{kvp.Key}";
                var card = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(cardPath);
                if (card == null || sprite == null) continue;

                var so = new SerializedObject(card);
                var iconProp = so.FindProperty("_icon");
                if (iconProp != null)
                {
                    iconProp.objectReferenceValue = sprite;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(card);
                    wiredCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[UpgradeIconSync] Synced & wired {wiredCount}/10 buff icons on Upgrade cards.");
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
