#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Project_D.Combat;
using Project_D.Core;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Minions;

namespace Project_D.Enemies.Editor
{
    /// <summary>
    /// Slices the 4 monster animation packs (SkeletonSwarmer, RangedCultist, ShadowBomber, Goblin),
    /// replaces placeholder enemy prefabs, creates EnemyDataSOs wired to AttackSOs,
    /// and applies suitable attack effects to Player weapons and Minion tiers.
    /// </summary>
    public static class EnemyVisualSyncEditor
    {
        private const string ENEMY_ART_ROOT = "Assets/_Project/Art/Characters/Enemies";
        private const string ENEMY_PREFAB_ROOT = "Assets/_Project/Prefabs/Enemies";
        private const string ENEMY_SO_ROOT = "Assets/_Project/ScriptableObjects/Enemies";
        private const string ATTACK_SO_ROOT = "Assets/_Project/ScriptableObjects/EnemyAttacks";
        private const string WEAPON_SO_ROOT = "Assets/_Project/ScriptableObjects/Weapons";
        private const string MINION_SO_ROOT = "Assets/_Project/ScriptableObjects/Minions";
        private const string VFX_PREFAB_ROOT = "Assets/_Project/Prefabs/VFX/EnemyAttacks";
        private const string EXP_GEM_PREFAB = "Assets/_Project/Prefabs/Pickups/ExpGem.prefab";
        private const float PPU = 16f;

        [InitializeOnLoadMethod]
        private static void AutoSyncIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying) return;
                string goblinPrefab = $"{ENEMY_PREFAB_ROOT}/Goblin.prefab";
                string skelData = $"{ENEMY_SO_ROOT}/Enemy_SkeletonSwarmer.asset";
                if (!File.Exists(goblinPrefab) || !File.Exists(skelData))
                {
                    SyncEnemiesAndCombatEffects(logSummary: true);
                }
            };
        }

        [MenuItem("Project_D/Enemies/Sync Monster Sprites & Apply Combat Effects", false, 20)]
        public static void SyncFromMenu()
        {
            SyncEnemiesAndCombatEffects(logSummary: true);
        }

        public static void SyncEnemiesAndCombatEffects(bool logSummary)
        {
            EnsureFolder(ENEMY_SO_ROOT);
            EnsureFolder(WEAPON_SO_ROOT);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!File.Exists($"{VFX_PREFAB_ROOT}/VFX_SkeletonSlash.prefab"))
            {
                EnemyAttackVfxSyncEditor.SyncAllAttackVfx(logSummary: false);
            }

            // 1. Slice & Replace 4 Monster Packs
            var skelFrames = ImportPack($"{ENEMY_ART_ROOT}/SkeletonSwarmer", "SkeletonSwarmer");
            var cultFrames = ImportPack($"{ENEMY_ART_ROOT}/RangedCultist", "RangedCultist");
            var bombFrames = ImportPack($"{ENEMY_ART_ROOT}/ShadowBomber", "ShadowBomber");
            var gobFrames = ImportPack($"{ENEMY_ART_ROOT}/Goblin", "Goblin");

            string skelPrefabPath = $"{ENEMY_PREFAB_ROOT}/SkeletonSwarmer.prefab";
            string cultPrefabPath = $"{ENEMY_PREFAB_ROOT}/RangedCultist.prefab";
            string bombPrefabPath = $"{ENEMY_PREFAB_ROOT}/ShadowBomber.prefab";
            string gobPrefabPath = $"{ENEMY_PREFAB_ROOT}/Goblin.prefab";

            var skelPrefab = ApplyVisualsToEnemyPrefab(skelPrefabPath, skelFrames, new Vector2(0f, -0.10f), 0.32f, new Vector2(0f, -0.05f), 0.45f);
            var cultPrefab = ApplyVisualsToEnemyPrefab(cultPrefabPath, cultFrames, new Vector2(0f, -0.08f), 0.34f, new Vector2(0f, 0.01f), 0.48f);
            var bombPrefab = ApplyVisualsToEnemyPrefab(bombPrefabPath, bombFrames, new Vector2(0f, -0.10f), 0.28f, new Vector2(0f, -0.05f), 0.40f);
            var gobPrefab = CloneAndApplyEnemyPrefab(skelPrefabPath, gobPrefabPath, gobFrames, new Vector2(0f, -0.10f), 0.34f, new Vector2(0f, -0.05f), 0.46f);

            // 2. Create/Update EnemyDataSOs wired to prefabs, ExpGem, and AttackSOs
            var atkSlash = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_SkeletonSlash.asset");
            var atkCleave = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_HeavyCleave.asset");
            var atkBolt = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_SingleBolt.asset");
            var atkPoison = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_PoisonRainZone.asset");
            var atkSuicide = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_SuicideExplosion.asset");
            var atkGroundSlam = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_GroundSlam.asset");
            var atkMeteor = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_MeteorDrop.asset");
            var atkNova = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_NovaBurst360.asset");
            var atkSummon = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>($"{ATTACK_SO_ROOT}/Attack_SummonAllies.asset");
            var expGem = AssetDatabase.LoadAssetAtPath<GameObject>(EXP_GEM_PREFAB);

            var soSkel = CreateOrUpdateEnemyData("Enemy_SkeletonSwarmer.asset", "Skeleton Swarmer", skelPrefab, expGem,
                hp: 45, speed: 3.6f, hasContact: false, contactDmg: 7, keepDist: 0f,
                attacks: atkSlash != null ? new[] { atkSlash } : Array.Empty<EnemyAttackSO>());
            var soGoblin = CreateOrUpdateEnemyData("Enemy_Goblin.asset", "Goblin Raider", gobPrefab, expGem,
                hp: 65, speed: 3.2f, hasContact: false, contactDmg: 9, keepDist: 0f,
                attacks: atkCleave != null ? new[] { atkCleave } : Array.Empty<EnemyAttackSO>());
            var soCultist = CreateOrUpdateEnemyData("Enemy_RangedCultist.asset", "Ranged Cultist", cultPrefab, expGem,
                hp: 50, speed: 2.6f, hasContact: false, contactDmg: 8, keepDist: 4.5f,
                attacks: CollectNonNull(atkBolt, atkPoison));
            var soBomber = CreateOrUpdateEnemyData("Enemy_ShadowBomber.asset", "Shadow Bomber", bombPrefab, expGem,
                hp: 35, speed: 4.2f, hasContact: false, contactDmg: 12, keepDist: 0f,
                attacks: atkSuicide != null ? new[] { atkSuicide } : Array.Empty<EnemyAttackSO>());

            AssignEnemyDataToPrefab(skelPrefabPath, soSkel);
            AssignEnemyDataToPrefab(cultPrefabPath, soCultist);
            AssignEnemyDataToPrefab(bombPrefabPath, soBomber);
            AssignEnemyDataToPrefab(gobPrefabPath, soGoblin);

            // Populate Attack_SummonAllies._summonPool if empty
            if (atkSummon != null)
            {
                var summonSo = new SerializedObject(atkSummon);
                var poolProp = summonSo.FindProperty("_summonPool");
                if (poolProp != null && poolProp.arraySize == 0)
                {
                    var pool = CollectNonNull(soSkel, soGoblin);
                    poolProp.arraySize = pool.Length;
                    for (int i = 0; i < pool.Length; i++)
                    {
                        poolProp.GetArrayElementAtIndex(i).objectReferenceValue = pool[i];
                    }
                    summonSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(atkSummon);
                }
            }

            // 3. Apply suitable attack effects to Player (Pistol_Data + bonus Weapons)
            var vfxMuzzle = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_PREFAB_ROOT}/VFX_NovaBurst360_Muzzle.prefab");
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponDataSO>($"{WEAPON_SO_ROOT}/Pistol_Data.asset");
            if (pistol != null)
            {
                var pSo = new SerializedObject(pistol);
                pSo.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxMuzzle;
                pSo.FindProperty("_attackVfxScale").floatValue = 0.30f;
                pSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pistol);
            }

            CreateOrUpdateWeaponPreset("Weapon_ArcaneBolt.asset", "Arcane Bolt Staff", 12, 1.5f, 7.0f, atkBolt);
            CreateOrUpdateWeaponPreset("Weapon_HeavyCleave.asset", "Frost Cleave Greatsword", 22, 1.0f, 2.5f, atkCleave);
            CreateOrUpdateWeaponPreset("Weapon_MeteorStaff.asset", "Meteor Tome", 30, 0.8f, 8.5f, atkMeteor);

            // 4. Apply suitable SharedAttack effects to Tier 4 Minions (T1-T3 keep fast AttackMethod + VFX)
            WireMinionSharedAttack("Minion_minion_warrior_T4.asset", atkGroundSlam);
            WireMinionSharedAttack("Minion_minion_archer_T4.asset", atkNova);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log("[EnemyVisualSync] Replaced 4 monster packs (SkeletonSwarmer, RangedCultist, ShadowBomber, Goblin), created EnemyDataSOs, and applied Player/Minion attack effects.");
            }
        }

        private readonly struct AnimPack
        {
            public readonly Sprite[] Idle, Walk, Attack, Die;
            public AnimPack(Sprite[] idle, Sprite[] walk, Sprite[] attack, Sprite[] die)
            {
                Idle = idle; Walk = walk; Attack = attack; Die = die;
            }
        }

        private static AnimPack ImportPack(string folder, string prefix)
        {
            return new AnimPack(
                SliceStrip($"{folder}/{prefix}_idle_strip.png", 32, 4),
                SliceStrip($"{folder}/{prefix}_walk_strip.png", 32, 4),
                SliceStrip($"{folder}/{prefix}_attack_strip.png", 32, 5),
                SliceStrip($"{folder}/{prefix}_die_strip.png", 32, 4));
        }

        private static Sprite[] SliceStrip(string assetPath, int cellSize, int frameCount)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[EnemyVisualSync] Missing strip: {assetPath}");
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

        private static int ExtractTrailingIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static GameObject CloneAndApplyEnemyPrefab(
            string sourcePath,
            string targetPath,
            AnimPack pack,
            Vector2 solidOffset,
            float solidRadius,
            Vector2 hurtOffset,
            float hurtRadius)
        {
            if (!File.Exists(targetPath) && File.Exists(sourcePath))
            {
                AssetDatabase.CopyAsset(sourcePath, targetPath);
            }
            return ApplyVisualsToEnemyPrefab(targetPath, pack, solidOffset, solidRadius, hurtOffset, hurtRadius);
        }

        private static GameObject ApplyVisualsToEnemyPrefab(
            string prefabPath,
            AnimPack pack,
            Vector2 solidOffset,
            float solidRadius,
            Vector2 hurtOffset,
            float hurtRadius)
        {
            if (!File.Exists(prefabPath)) return null;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.localScale = Vector3.one;
                if (root.TryGetComponent<SpriteRenderer>(out var sr))
                {
                    sr.sprite = pack.Idle.Length > 0 ? pack.Idle[0] : null;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                }
                var anim = root.GetComponent<UnitStateSpriteAnimator>() ?? root.AddComponent<UnitStateSpriteAnimator>();
                anim.Configure(pack.Idle, pack.Walk, pack.Attack, pack.Die, 5f, 6f, 10f, 10f);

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

        private static void AssignEnemyDataToPrefab(string prefabPath, EnemyDataSO data)
        {
            if (!File.Exists(prefabPath) || data == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.TryGetComponent<EnemyController>(out var ctrl))
                {
                    var so = new SerializedObject(ctrl);
                    so.FindProperty("_data").objectReferenceValue = data;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static EnemyDataSO CreateOrUpdateEnemyData(
            string fileName,
            string enemyName,
            GameObject prefab,
            GameObject expGemPrefab,
            int hp,
            float speed,
            bool hasContact,
            int contactDmg,
            float keepDist,
            EnemyAttackSO[] attacks)
        {
            string path = $"{ENEMY_SO_ROOT}/{fileName}";
            var data = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyDataSO>();
                AssetDatabase.CreateAsset(data, path);
            }

            var so = new SerializedObject(data);
            so.FindProperty("_enemyName").stringValue = enemyName;
            so.FindProperty("_prefab").objectReferenceValue = prefab;
            so.FindProperty("_maxHealth").intValue = hp;
            so.FindProperty("_moveSpeed").floatValue = speed;
            so.FindProperty("_hasContactDamage").boolValue = hasContact;
            so.FindProperty("_contactDamage").intValue = contactDmg;
            so.FindProperty("_preferredKeepDistance").floatValue = keepDist;
            if (expGemPrefab != null) so.FindProperty("_expGemPrefab").objectReferenceValue = expGemPrefab;

            var atkProp = so.FindProperty("_attacks");
            atkProp.arraySize = attacks.Length;
            for (int i = 0; i < attacks.Length; i++)
            {
                atkProp.GetArrayElementAtIndex(i).objectReferenceValue = attacks[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void CreateOrUpdateWeaponPreset(
            string fileName,
            string weaponName,
            int damage,
            float fireRate,
            float range,
            EnemyAttackSO sharedAttack)
        {
            if (sharedAttack == null) return;
            string path = $"{WEAPON_SO_ROOT}/{fileName}";
            var data = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponDataSO>();
                AssetDatabase.CreateAsset(data, path);
            }
            var so = new SerializedObject(data);
            so.FindProperty("_weaponName").stringValue = weaponName;
            so.FindProperty("_damage").intValue = damage;
            so.FindProperty("_fireRate").floatValue = fireRate;
            so.FindProperty("_range").floatValue = range;
            so.FindProperty("_sharedAttack").objectReferenceValue = sharedAttack;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        private static void WireMinionSharedAttack(string fileName, EnemyAttackSO sharedAttack)
        {
            if (sharedAttack == null) return;
            var data = AssetDatabase.LoadAssetAtPath<MinionDataSO>($"{MINION_SO_ROOT}/{fileName}");
            if (data == null) return;
            var so = new SerializedObject(data);
            so.FindProperty("_sharedAttack").objectReferenceValue = sharedAttack;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        private static T[] CollectNonNull<T>(params T[] items) where T : UnityEngine.Object
        {
            var list = new List<T>();
            foreach (var item in items)
            {
                if (item != null) list.Add(item);
            }
            return list.ToArray();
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
