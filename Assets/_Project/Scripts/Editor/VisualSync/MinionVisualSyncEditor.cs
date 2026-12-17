#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Project_D.Core;
using Project_D.Enemies.Editor;
using Project_D.Minions;
using Project_D.Upgrades;

namespace Project_D.Minions.Editor
{
    /// <summary>
    /// Slices Warrior (T1-T3) and HighElfArcher (T1-T3) strips + Elven arrows,
    /// replaces old placeholder minion prefabs/icons, and wires merge-tier MinionDataSOs.
    /// </summary>
    public static class MinionVisualSyncEditor
    {
        private const string ART_ROOT = "Assets/_Project/Art/Characters/Minions";
        private const string PREFAB_ROOT = "Assets/_Project/Prefabs/Minions";
        private const string SO_ROOT = "Assets/_Project/ScriptableObjects/Minions";
        private const string UPGRADE_ROOT = "Assets/_Project/ScriptableObjects/Upgrades";
        private const string VFX_ROOT = "Assets/_Project/Prefabs/VFX/EnemyAttacks";
        private const string BASE_ENEMY_PROJ = "Assets/_Project/Prefabs/Projectiles/EnemyProjectile.prefab";
        private const float PPU = 16f;

        private readonly struct UnitVisualSet
        {
            public readonly Sprite[] Idle;
            public readonly Sprite[] Walk;
            public readonly Sprite[] Attack;
            public readonly Sprite[] Die;

            public UnitVisualSet(Sprite[] idle, Sprite[] walk, Sprite[] attack, Sprite[] die)
            {
                Idle = idle;
                Walk = walk;
                Attack = attack;
                Die = die;
            }

            public Sprite Icon => Idle != null && Idle.Length > 0 ? Idle[0] : null;
        }

        [InitializeOnLoadMethod]
        private static void AutoSyncIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying) return;
                string t3Sentinel = $"{PREFAB_ROOT}/Minion_Warrior_T3.prefab";
                string arrowT3Sentinel = $"{PREFAB_ROOT}/MinionProjectile_Archer_T3.prefab";
                if (!File.Exists(t3Sentinel) || !File.Exists(arrowT3Sentinel))
                {
                    SyncMinionVisuals(logSummary: true);
                }
            };
        }

        [MenuItem("Project_D/Minions/Sync Warrior & Archer Sprites (T1-T3)", false, 15)]
        public static void SyncFromMenu()
        {
            SyncMinionVisuals(logSummary: true);
        }

        public static void SyncMinionVisuals(bool logSummary)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!File.Exists($"{VFX_ROOT}/VFX_SingleBolt_Impact.prefab"))
            {
                EnemyAttackVfxSyncEditor.SyncAllAttackVfx(logSummary: false);
            }

            // 1. Import & Slice Warrior T1-T3 and HighElfArcher T1-T3
            var wT1Set = ImportUnitPack($"{ART_ROOT}/Warrior/Tier1", "Warrior");
            var wT2Set = ImportUnitPack($"{ART_ROOT}/Warrior/Tier2", "WarriorT2");
            var wT3Set = ImportUnitPack($"{ART_ROOT}/Warrior/Tier3", "WarriorT3");

            var aT1Set = ImportUnitPack($"{ART_ROOT}/HighElfArcher/Tier1", "HighElfArcher");
            var aT2Set = ImportUnitPack($"{ART_ROOT}/HighElfArcher/Tier2", "HighElfArcherT2");
            var aT3Set = ImportUnitPack($"{ART_ROOT}/HighElfArcher/Tier3", "HighElfArcherT3");

            // 2. Import 3 Elven Arrow sprites
            var arrowT1 = ImportSingleSprite($"{ART_ROOT}/HighElfArcher/Tier1/HighElfArcher_arrow.png");
            var arrowT2 = ImportSingleSprite($"{ART_ROOT}/HighElfArcher/Tier2/HighElfArcherT2_arrow.png");
            var arrowT3 = ImportSingleSprite($"{ART_ROOT}/HighElfArcher/Tier3/HighElfArcherT3_arrow.png");

            // 3. Update base T1 Prefabs in-place (preserves GUIDs), then clone/update T2 & T3 prefabs
            string warriorT1Path = $"{PREFAB_ROOT}/Minion_Warrior.prefab";
            string warriorT2Path = $"{PREFAB_ROOT}/Minion_Warrior_T2.prefab";
            string warriorT3Path = $"{PREFAB_ROOT}/Minion_Warrior_T3.prefab";

            string archerT1Path = $"{PREFAB_ROOT}/Minion_Archer.prefab";
            string archerT2Path = $"{PREFAB_ROOT}/Minion_Archer_T2.prefab";
            string archerT3Path = $"{PREFAB_ROOT}/Minion_Archer_T3.prefab";

            var warriorT1Prefab = ApplyVisualsToMinionPrefab(warriorT1Path, wT1Set, new Vector2(0f, -0.08f), 0.34f, new Vector2(0f, 0.02f), 0.46f);
            var warriorT2Prefab = CloneAndApplyMinionPrefab(warriorT1Path, warriorT2Path, wT2Set, new Vector2(0f, -0.06f), 0.38f, new Vector2(0f, 0.07f), 0.52f);
            var warriorT3Prefab = CloneAndApplyMinionPrefab(warriorT1Path, warriorT3Path, wT3Set, new Vector2(0f, -0.04f), 0.42f, new Vector2(0f, 0.14f), 0.58f);

            var archerT1Prefab = ApplyVisualsToMinionPrefab(archerT1Path, aT1Set, new Vector2(0f, -0.16f), 0.28f, new Vector2(0f, -0.14f), 0.38f);
            var archerT2Prefab = CloneAndApplyMinionPrefab(archerT1Path, archerT2Path, aT2Set, new Vector2(0f, -0.08f), 0.32f, new Vector2(0f, 0.01f), 0.44f);
            var archerT3Prefab = CloneAndApplyMinionPrefab(archerT1Path, archerT3Path, aT3Set, new Vector2(0f, -0.04f), 0.36f, new Vector2(0f, 0.08f), 0.50f);

            // 4. Update & create Elven Arrow projectile prefabs
            Material spriteMaterial = ResolveSpriteMaterial();
            var impBolt = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_ROOT}/VFX_SingleBolt_Impact.prefab");
            var impTriple = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_ROOT}/VFX_TripleSpreadShot_Impact.prefab");

            string projBasePath = $"{PREFAB_ROOT}/MinionProjectile.prefab";
            var projT1 = UpdateArrowProjectilePrefab(projBasePath, projBasePath, arrowT1, impBolt, 0.30f, 0.58f, spriteMaterial);
            var projT2 = UpdateArrowProjectilePrefab(projBasePath, $"{PREFAB_ROOT}/MinionProjectile_Archer_T2.prefab", arrowT2, impBolt, 0.32f, 0.60f, spriteMaterial);
            var projT3 = UpdateArrowProjectilePrefab(projBasePath, $"{PREFAB_ROOT}/MinionProjectile_Archer_T3.prefab", arrowT3, impTriple, 0.34f, 0.62f, spriteMaterial);

            // 5. Wire MinionDataSOs (T1-T3 full visuals; T4 keeps T4 stats/VFX and uses T3 visual temporarily)
            int wiredCount = 0;
            wiredCount += WireMinion("Minion_minion_warrior_T1.asset", warriorT1Prefab, wT1Set.Icon, null);
            wiredCount += WireMinion("Minion_minion_warrior_T2.asset", warriorT2Prefab, wT2Set.Icon, null);
            wiredCount += WireMinion("Minion_minion_warrior_T3.asset", warriorT3Prefab, wT3Set.Icon, null);
            wiredCount += WireMinion("Minion_minion_warrior_T4.asset", warriorT3Prefab, wT3Set.Icon, null);

            wiredCount += WireMinion("Minion_minion_archer_T1.asset", archerT1Prefab, aT1Set.Icon, projT1);
            wiredCount += WireMinion("Minion_minion_archer_T2.asset", archerT2Prefab, aT2Set.Icon, projT2);
            wiredCount += WireMinion("Minion_minion_archer_T3.asset", archerT3Prefab, aT3Set.Icon, projT3);
            wiredCount += WireMinion("Minion_minion_archer_T4.asset", archerT3Prefab, aT3Set.Icon, null); // Keep NovaOrb on T4

            // 6. Wire Summon Upgrade Card icons
            WireUpgradeCardIcon($"{UPGRADE_ROOT}/card_summon_warrior_t1.asset", wT1Set.Icon);
            WireUpgradeCardIcon($"{UPGRADE_ROOT}/card_summon_archer_t1.asset", aT1Set.Icon);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log($"[MinionVisualSync] Replaced Warrior & Archer visuals (T1-T3) + Elven arrows, wired {wiredCount}/8 MinionDataSOs.");
            }
        }

        private static UnitVisualSet ImportUnitPack(string folder, string prefix)
        {
            var idle = SliceStrip($"{folder}/{prefix}_idle_strip.png", 32, 4);
            var walk = SliceStrip($"{folder}/{prefix}_walk_strip.png", 32, 4);
            var attack = SliceStrip($"{folder}/{prefix}_attack_strip.png", 32, 5);
            var die = SliceStrip($"{folder}/{prefix}_die_strip.png", 32, 4);
            return new UnitVisualSet(idle, walk, attack, die);
        }

        private static Sprite[] SliceStrip(string assetPath, int cellSize, int frameCount)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[MinionVisualSync] Missing strip: {assetPath}");
                return Array.Empty<Sprite>();
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
#pragma warning disable 0618
            var metas = new SpriteMetaData[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * cellSize, 0, cellSize, cellSize),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.34f),
                };
            }
            importer.spritesheet = metas;
#pragma warning restore 0618
            importer.SaveAndReimport();

            var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s) list.Add(s);
            }
            list.Sort((a, b) => ExtractTrailingIndex(a.name).CompareTo(ExtractTrailingIndex(b.name)));
            return list.ToArray();
        }

        private static Sprite ImportSingleSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[MinionVisualSync] Missing arrow sprite: {assetPath}");
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static int ExtractTrailingIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static GameObject CloneAndApplyMinionPrefab(
            string sourcePath,
            string targetPath,
            UnitVisualSet visuals,
            Vector2 solidOffset,
            float solidRadius,
            Vector2 hurtOffset,
            float hurtRadius)
        {
            if (!File.Exists(targetPath))
            {
                AssetDatabase.CopyAsset(sourcePath, targetPath);
            }
            return ApplyVisualsToMinionPrefab(targetPath, visuals, solidOffset, solidRadius, hurtOffset, hurtRadius);
        }

        private static GameObject ApplyVisualsToMinionPrefab(
            string prefabPath,
            UnitVisualSet visuals,
            Vector2 solidOffset,
            float solidRadius,
            Vector2 hurtOffset,
            float hurtRadius)
        {
            if (!File.Exists(prefabPath)) return null;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.TryGetComponent<SpriteRenderer>(out var sr))
                {
                    sr.sprite = visuals.Icon;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                }

                var anim = root.GetComponent<UnitStateSpriteAnimator>() ?? root.AddComponent<UnitStateSpriteAnimator>();
                anim.Configure(visuals.Idle, visuals.Walk, visuals.Attack, visuals.Die, 5f, 6f, 10f, 10f);

                var cols = root.GetComponents<CircleCollider2D>();
                var solidCol = cols.Length > 0 ? cols[0] : root.AddComponent<CircleCollider2D>();
                solidCol.isTrigger = false;
                solidCol.offset = solidOffset;
                solidCol.radius = solidRadius;

                var hurtCol = cols.Length > 1 ? cols[1] : root.AddComponent<CircleCollider2D>();
                hurtCol.isTrigger = true;
                hurtCol.offset = hurtOffset;
                hurtCol.radius = hurtRadius;

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject UpdateArrowProjectilePrefab(
            string basePrefabPath,
            string targetPath,
            Sprite arrowSprite,
            GameObject impactVfxPrefab,
            float colliderRadius,
            float visualScale,
            Material spriteMaterial)
        {
            if (targetPath != basePrefabPath && !File.Exists(targetPath))
            {
                AssetDatabase.CopyAsset(basePrefabPath, targetPath);
            }
            if (!File.Exists(targetPath)) return null;

            GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
            try
            {
                root.transform.localScale = new Vector3(visualScale, visualScale, 1f);

                // Remove strip animator if copying from animated bolt prefab so static arrow sprite stays crisp
                if (root.TryGetComponent<SimpleSpriteStripAnimator>(out var stripAnim))
                {
                    UnityEngine.Object.DestroyImmediate(stripAnim);
                }

                if (root.TryGetComponent<SpriteRenderer>(out var sr))
                {
                    sr.sprite = arrowSprite;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                    if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
                }

                if (root.TryGetComponent<CircleCollider2D>(out var col))
                {
                    col.isTrigger = true;
                    col.radius = colliderRadius;
                }

                if (root.TryGetComponent<MinionProjectile>(out var proj))
                {
                    var so = new SerializedObject(proj);
                    so.FindProperty("_impactVfxPrefab").objectReferenceValue = impactVfxPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                return PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material ResolveSpriteMaterial()
        {
            var baseProj = AssetDatabase.LoadAssetAtPath<GameObject>(BASE_ENEMY_PROJ);
            if (baseProj != null && baseProj.TryGetComponent<SpriteRenderer>(out var sr) && sr.sharedMaterial != null)
            {
                return sr.sharedMaterial;
            }
            return null;
        }

        private static int WireMinion(string assetFile, GameObject prefab, Sprite icon, GameObject projectilePrefab)
        {
            string path = $"{SO_ROOT}/{assetFile}";
            var data = AssetDatabase.LoadAssetAtPath<MinionDataSO>(path);
            if (data == null)
            {
                Debug.LogWarning($"[MinionVisualSync] Missing MinionDataSO: {path}");
                return 0;
            }

            var so = new SerializedObject(data);
            if (prefab != null) so.FindProperty("_prefab").objectReferenceValue = prefab;
            if (icon != null) so.FindProperty("_icon").objectReferenceValue = icon;
            if (projectilePrefab != null) so.FindProperty("_projectilePrefab").objectReferenceValue = projectilePrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return 1;
        }

        private static void WireUpgradeCardIcon(string assetPath, Sprite icon)
        {
            var card = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(assetPath);
            if (card == null || icon == null) return;
            var so = new SerializedObject(card);
            var prop = so.FindProperty("_icon");
            if (prop != null)
            {
                prop.objectReferenceValue = icon;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(card);
            }
        }
    }
}
#endif
