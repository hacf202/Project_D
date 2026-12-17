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
    /// Automatically slices the 15 VFX PNG strips (PPU=16, Point),
    /// generates/updates VFX & Projectile prefabs, and wires Enemy AttackSOs, Player WeaponDataSO, and MinionDataSOs.
    /// </summary>
    public static class EnemyAttackVfxSyncEditor
    {
        private const string ART_ROOT = "Assets/_Project/Art/VFX/EnemyAttacks";
        private const string VFX_PREFAB_ROOT = "Assets/_Project/Prefabs/VFX/EnemyAttacks";
        private const string PROJ_PREFAB_ROOT = "Assets/_Project/Prefabs/Projectiles";
        private const string MINION_PREFAB_ROOT = "Assets/_Project/Prefabs/Minions";
        private const string SO_ROOT = "Assets/_Project/ScriptableObjects/EnemyAttacks";
        private const string MINION_SO_ROOT = "Assets/_Project/ScriptableObjects/Minions";
        private const string BASE_ENEMY_PROJECTILE_PREFAB = "Assets/_Project/Prefabs/Projectiles/EnemyProjectile.prefab";
        private const string PLAYER_BASIC_PROJECTILE_PREFAB = "Assets/_Project/Prefabs/Projectiles/Projectile_Basic.prefab";
        private const string MINION_BASE_PROJECTILE_PREFAB = "Assets/_Project/Prefabs/Minions/MinionProjectile.prefab";
        private const float PPU = 16f;

        private readonly struct StripSpec
        {
            public readonly string AssetPath;
            public readonly int CellSize;
            public readonly int FrameCount;
            public readonly float Fps;
            public readonly bool Loop;

            public StripSpec(string relPath, int cellSize, int frameCount, float fps, bool loop)
            {
                AssetPath = $"{ART_ROOT}/{relPath}";
                CellSize = cellSize;
                FrameCount = frameCount;
                Fps = fps;
                Loop = loop;
            }
        }

        [InitializeOnLoadMethod]
        private static void AutoSyncIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying) return;
                string enemySentinel = $"{VFX_PREFAB_ROOT}/VFX_SkeletonSlash.prefab";
                string minionSentinel = $"{MINION_PREFAB_ROOT}/MinionProjectile_NovaOrb.prefab";
                if (!File.Exists(enemySentinel) || !File.Exists(minionSentinel))
                {
                    SyncAllAttackVfx(logSummary: true);
                }
            };
        }

        [MenuItem("Project_D/Art/Sync All Combat VFX (Enemies, Player, Minions)", false, 50)]
        public static void SyncFromMenu()
        {
            SyncAllAttackVfx(logSummary: true);
        }

        public static void SyncAllAttackVfx(bool logSummary)
        {
            EnsureFolder(VFX_PREFAB_ROOT);
            EnsureFolder(PROJ_PREFAB_ROOT);
            EnsureFolder(MINION_PREFAB_ROOT);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material spriteMaterial = ResolveSpriteMaterial();

            // 1. Slice all 15 strips cleanly (32x32 or 48x48, PPU=16, Point, Pivot Center)
            var skelSlashSpec = new StripSpec("Attack_SkeletonSlash/Attack_SkeletonSlash_strip.png", 32, 5, 25f, false);
            var heavyCleaveSpec = new StripSpec("Attack_HeavyCleave/Attack_HeavyCleave_strip.png", 48, 6, 24f, false);
            var meteorTeleSpec = new StripSpec("Attack_MeteorDrop/Attack_MeteorDrop_telegraph_strip.png", 48, 4, 8f, true);
            var meteorMainSpec = new StripSpec("Attack_MeteorDrop/Attack_MeteorDrop_strip.png", 48, 7, 12f, false);
            var poisonTeleSpec = new StripSpec("Attack_PoisonRainZone/Attack_PoisonRainZone_telegraph_strip.png", 48, 4, 8f, false);
            var poisonMainSpec = new StripSpec("Attack_PoisonRainZone/Attack_PoisonRainZone_strip.png", 48, 6, 8f, true);
            var singleBoltSpec = new StripSpec("Attack_SingleBolt/Attack_SingleBolt_strip.png", 32, 4, 12f, true);
            var singleImpSpec = new StripSpec("Attack_SingleBolt/Attack_SingleBolt_impact_strip.png", 32, 4, 14f, false);
            var tripleDartSpec = new StripSpec("Attack_TripleSpreadShot/Attack_TripleSpreadShot_strip.png", 32, 4, 12f, true);
            var tripleImpSpec = new StripSpec("Attack_TripleSpreadShot/Attack_TripleSpreadShot_impact_strip.png", 32, 4, 14f, false);
            var novaOrbSpec = new StripSpec("Attack_NovaBurst360/Attack_NovaBurst360_strip.png", 32, 4, 12f, true);
            var novaMuzzleSpec = new StripSpec("Attack_NovaBurst360/Attack_NovaBurst360_muzzle_strip.png", 48, 5, 14f, false);
            var groundSlamSpec = new StripSpec("Attack_GroundSlam/Attack_GroundSlam_strip.png", 48, 6, 12f, false);
            var suicideExpSpec = new StripSpec("Attack_SuicideExplosion/Attack_SuicideExplosion_strip.png", 48, 6, 14f, false);
            var summonSpec = new StripSpec("Attack_SummonAllies/Attack_SummonAllies_strip.png", 48, 6, 10f, false);

            var allSpecs = new[]
            {
                skelSlashSpec, heavyCleaveSpec, meteorTeleSpec, meteorMainSpec,
                poisonTeleSpec, poisonMainSpec, singleBoltSpec, singleImpSpec,
                tripleDartSpec, tripleImpSpec, novaOrbSpec, novaMuzzleSpec,
                groundSlamSpec, suicideExpSpec, summonSpec
            };

            foreach (var spec in allSpecs)
            {
                ConfigureStripSprite(spec);
            }

            // 2. Build/Update VFX One-Shot & Zone Prefabs
            // Sàn & vùng cảnh báo (-8..-4) luôn nằm dưới tường/nhân vật (5); chiêu trên không/chém nằm ở (5) để Y-Sort cùng tường
            var vfxSkelSlash = CreateOrUpdateOneShotPrefab("VFX_SkeletonSlash", skelSlashSpec, 5, spriteMaterial);
            var vfxHeavyCleave = CreateOrUpdateOneShotPrefab("VFX_HeavyCleave", heavyCleaveSpec, 5, spriteMaterial);
            var vfxMeteorTele = CreateOrUpdateOneShotPrefab("VFX_MeteorDrop_Telegraph", meteorTeleSpec, -7, spriteMaterial);
            var vfxMeteorMain = CreateOrUpdateOneShotPrefab("VFX_MeteorDrop", meteorMainSpec, 5, spriteMaterial);
            var vfxPoisonTele = CreateOrUpdateOneShotPrefab("VFX_PoisonRainZone_Telegraph", poisonTeleSpec, -7, spriteMaterial);
            var vfxPoisonZone = CreateOrUpdateHazardZonePrefab("VFX_PoisonRainZone", poisonMainSpec, -5, spriteMaterial);
            var vfxSingleImp = CreateOrUpdateOneShotPrefab("VFX_SingleBolt_Impact", singleImpSpec, 5, spriteMaterial);
            var vfxTripleImp = CreateOrUpdateOneShotPrefab("VFX_TripleSpreadShot_Impact", tripleImpSpec, 5, spriteMaterial);
            var vfxNovaMuzzle = CreateOrUpdateOneShotPrefab("VFX_NovaBurst360_Muzzle", novaMuzzleSpec, 5, spriteMaterial);
            var vfxGroundSlam = CreateOrUpdateOneShotPrefab("VFX_GroundSlam", groundSlamSpec, -4, spriteMaterial);
            var vfxSuicideExp = CreateOrUpdateOneShotPrefab("VFX_SuicideExplosion", suicideExpSpec, 5, spriteMaterial);
            var vfxSummon = CreateOrUpdateOneShotPrefab("VFX_SummonAllies", summonSpec, 5, spriteMaterial);

            // 3. Build/Update Enemy Projectile Prefabs (compact 0.58x visual scale)
            var projSingleBolt = CreateOrUpdateEnemyProjectilePrefab("Projectile_SingleBolt", singleBoltSpec, vfxSingleImp, 0.34f, 0.58f, spriteMaterial);
            var projTripleShot = CreateOrUpdateEnemyProjectilePrefab("Projectile_TripleSpreadShot", tripleDartSpec, vfxTripleImp, 0.34f, 0.58f, spriteMaterial);
            var projNova360 = CreateOrUpdateEnemyProjectilePrefab("Projectile_NovaBurst360", novaOrbSpec, null, 0.38f, 0.58f, spriteMaterial);

            // 4. Wire all 10 Enemy Attack_*.asset ScriptableObjects (1.0f multiplier -> exact 1:1 _aoeRadius visual match)
            int wiredEnemies = 0;
            wiredEnemies += WireAttackAsset("Attack_SkeletonSlash.asset", so =>
            {
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxSkelSlash;
                so.FindProperty("_executeVfxScale").floatValue = 0.55f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0.04f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });
            wiredEnemies += WireAttackAsset("Attack_HeavyCleave.asset", so =>
            {
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxHeavyCleave;
                so.FindProperty("_executeVfxScale").floatValue = 0.46f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0.083f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });
            wiredEnemies += WireAttackAsset("Attack_MeteorDrop.asset", so =>
            {
                so.FindProperty("_windupVfxPrefab").objectReferenceValue = vfxMeteorTele;
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxMeteorMain;
                so.FindProperty("_executeVfxScale").floatValue = 1.0f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0.18f;
                so.FindProperty("_showDangerTelegraph").boolValue = true;
                so.FindProperty("_telegraphColor").colorValue = new Color(1f, 0.18f, 0.14f, 1f);
            });
            wiredEnemies += WireAttackAsset("Attack_PoisonRainZone.asset", so =>
            {
                so.FindProperty("_windupVfxPrefab").objectReferenceValue = vfxPoisonTele;
                so.FindProperty("_hazardZonePrefab").objectReferenceValue = vfxPoisonZone;
                so.FindProperty("_damageDelaySeconds").floatValue = 0f;
                so.FindProperty("_showDangerTelegraph").boolValue = true;
                so.FindProperty("_telegraphColor").colorValue = new Color(1f, 0.18f, 0.14f, 1f);
            });
            wiredEnemies += WireAttackAsset("Attack_SingleBolt.asset", so =>
            {
                so.FindProperty("_projectilePrefab").objectReferenceValue = projSingleBolt;
                so.FindProperty("_damageDelaySeconds").floatValue = 0f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });
            wiredEnemies += WireAttackAsset("Attack_TripleSpreadShot.asset", so =>
            {
                so.FindProperty("_projectilePrefab").objectReferenceValue = projTripleShot;
                so.FindProperty("_damageDelaySeconds").floatValue = 0f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });
            wiredEnemies += WireAttackAsset("Attack_NovaBurst360.asset", so =>
            {
                so.FindProperty("_projectilePrefab").objectReferenceValue = projNova360;
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxNovaMuzzle;
                so.FindProperty("_executeVfxScale").floatValue = 0.72f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });
            wiredEnemies += WireAttackAsset("Attack_GroundSlam.asset", so =>
            {
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxGroundSlam;
                so.FindProperty("_executeVfxScale").floatValue = 1.0f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0.12f;
                so.FindProperty("_showDangerTelegraph").boolValue = true;
                so.FindProperty("_telegraphColor").colorValue = new Color(1f, 0.18f, 0.14f, 1f);
            });
            wiredEnemies += WireAttackAsset("Attack_SuicideExplosion.asset", so =>
            {
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxSuicideExp;
                so.FindProperty("_executeVfxScale").floatValue = 1.0f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0.10f;
                so.FindProperty("_showDangerTelegraph").boolValue = true;
                so.FindProperty("_telegraphColor").colorValue = new Color(1f, 0.18f, 0.14f, 1f);
            });
            wiredEnemies += WireAttackAsset("Attack_SummonAllies.asset", so =>
            {
                so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfxSummon;
                so.FindProperty("_executeVfxScale").floatValue = 1.0f;
                so.FindProperty("_damageDelaySeconds").floatValue = 0f;
                so.FindProperty("_showDangerTelegraph").boolValue = false;
            });

            // 5. Update Player Basic Projectile in-place (compact 0.58x visual scale, preserving GUID)
            bool playerUpdated = UpdatePlayerProjectileInPlace(
                PLAYER_BASIC_PROJECTILE_PREFAB,
                tripleDartSpec,
                vfxTripleImp,
                0.34f,
                0.58f,
                spriteMaterial);

            // 6. Create Tier-evolved spell projectile prefab for T4 NovaOrb (T1-T3 Elven arrows are managed by MinionVisualSyncEditor)
            var minionProjNova = UpdateOrCreateMinionProjectilePrefab(
                $"{MINION_PREFAB_ROOT}/MinionProjectile_NovaOrb.prefab",
                novaOrbSpec,
                null,
                0.38f,
                0.58f,
                spriteMaterial);

            // 7. Wire Warrior & Archer Attack VFX prefabs (without overwriting T1-T3 Elven arrow projectiles)
            int wiredMinions = 0;
            wiredMinions += WireMinionAsset("Minion_minion_warrior_T1.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxSkelSlash;
                so.FindProperty("_attackVfxScale").floatValue = 0.52f;
                so.FindProperty("_attackImpactDelay").floatValue = 0.04f;
            });
            wiredMinions += WireMinionAsset("Minion_minion_warrior_T2.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxSkelSlash;
                so.FindProperty("_attackVfxScale").floatValue = 0.58f;
                so.FindProperty("_attackImpactDelay").floatValue = 0.04f;
            });
            wiredMinions += WireMinionAsset("Minion_minion_warrior_T3.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxHeavyCleave;
                so.FindProperty("_attackVfxScale").floatValue = 0.48f;
                so.FindProperty("_attackImpactDelay").floatValue = 0.083f;
            });
            wiredMinions += WireMinionAsset("Minion_minion_warrior_T4.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxGroundSlam;
                so.FindProperty("_attackVfxScale").floatValue = 1.0f;
                so.FindProperty("_attackImpactDelay").floatValue = 0.12f;
            });
            wiredMinions += WireMinionAsset("Minion_minion_archer_T1.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = null;
            });
            wiredMinions += WireMinionAsset("Minion_minion_archer_T2.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = null;
            });
            wiredMinions += WireMinionAsset("Minion_minion_archer_T3.asset", so =>
            {
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = null;
            });
            wiredMinions += WireMinionAsset("Minion_minion_archer_T4.asset", so =>
            {
                so.FindProperty("_projectilePrefab").objectReferenceValue = minionProjNova;
                so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxNovaMuzzle;
                so.FindProperty("_attackVfxScale").floatValue = 0.65f;
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log($"[CombatVfxSync] Synced {allSpecs.Length} VFX strips | Enemies: {wiredEnemies}/10 | PlayerProj: {playerUpdated} | Minions: {wiredMinions}/8.");
            }
        }

        private static Material ResolveSpriteMaterial()
        {
            var baseProj = AssetDatabase.LoadAssetAtPath<GameObject>(BASE_ENEMY_PROJECTILE_PREFAB);
            if (baseProj != null && baseProj.TryGetComponent<SpriteRenderer>(out var sr) && sr.sharedMaterial != null)
            {
                return sr.sharedMaterial;
            }
            return null;
        }

        private static void ConfigureStripSprite(StripSpec spec)
        {
            var importer = AssetImporter.GetAtPath(spec.AssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[CombatVfxSync] Missing texture at {spec.AssetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            string baseName = Path.GetFileNameWithoutExtension(spec.AssetPath);
#pragma warning disable 0618
            var metas = new SpriteMetaData[spec.FrameCount];
            for (int i = 0; i < spec.FrameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * spec.CellSize, 0, spec.CellSize, spec.CellSize),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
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
            list.Sort((a, b) => ExtractTrailingIndex(a.name).CompareTo(ExtractTrailingIndex(b.name)));
            return list.ToArray();
        }

        private static int ExtractTrailingIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static GameObject CreateOrUpdateOneShotPrefab(string prefabName, StripSpec spec, int sortingOrder, Material spriteMaterial)
        {
            string prefabPath = $"{VFX_PREFAB_ROOT}/{prefabName}.prefab";
            Sprite[] frames = LoadStripSprites(spec.AssetPath);

            var go = new GameObject(prefabName, typeof(SpriteRenderer), typeof(SimpleSpriteStripAnimator), typeof(SpriteVfxOneShot));
            ConfigureSpriteRenderer(go.GetComponent<SpriteRenderer>(), frames, sortingOrder, spriteMaterial);
            go.GetComponent<SimpleSpriteStripAnimator>().Configure(frames, spec.Fps, spec.Loop);

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateOrUpdateHazardZonePrefab(string prefabName, StripSpec spec, int sortingOrder, Material spriteMaterial)
        {
            string prefabPath = $"{VFX_PREFAB_ROOT}/{prefabName}.prefab";
            Sprite[] frames = LoadStripSprites(spec.AssetPath);

            var go = new GameObject(prefabName, typeof(SpriteRenderer), typeof(SimpleSpriteStripAnimator), typeof(EnemyHazardZone));
            ConfigureSpriteRenderer(go.GetComponent<SpriteRenderer>(), frames, sortingOrder, spriteMaterial);
            go.GetComponent<SimpleSpriteStripAnimator>().Configure(frames, spec.Fps, spec.Loop);

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateOrUpdateEnemyProjectilePrefab(
            string prefabName,
            StripSpec spec,
            GameObject impactVfxPrefab,
            float colliderRadius,
            float visualScale,
            Material spriteMaterial)
        {
            string prefabPath = $"{PROJ_PREFAB_ROOT}/{prefabName}.prefab";
            Sprite[] frames = LoadStripSprites(spec.AssetPath);

            var go = new GameObject(
                prefabName,
                typeof(SpriteRenderer),
                typeof(SimpleSpriteStripAnimator),
                typeof(CircleCollider2D),
                typeof(Rigidbody2D),
                typeof(EnemyProjectile));

            go.transform.localScale = new Vector3(visualScale, visualScale, 1f);
            ConfigureSpriteRenderer(go.GetComponent<SpriteRenderer>(), frames, 5, spriteMaterial);
            go.GetComponent<SimpleSpriteStripAnimator>().Configure(frames, spec.Fps, spec.Loop);

            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = colliderRadius;

            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var proj = go.GetComponent<EnemyProjectile>();
            var so = new SerializedObject(proj);
            so.FindProperty("_impactVfxPrefab").objectReferenceValue = impactVfxPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static bool UpdatePlayerProjectileInPlace(
            string prefabPath,
            StripSpec spec,
            GameObject impactVfxPrefab,
            float colliderRadius,
            float visualScale,
            Material spriteMaterial)
        {
            if (!File.Exists(prefabPath)) return false;

            Sprite[] frames = LoadStripSprites(spec.AssetPath);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.localScale = new Vector3(visualScale, visualScale, 1f);

                var sr = root.GetComponent<SpriteRenderer>() ?? root.AddComponent<SpriteRenderer>();
                ConfigureSpriteRenderer(sr, frames, 5, spriteMaterial);

                var anim = root.GetComponent<SimpleSpriteStripAnimator>() ?? root.AddComponent<SimpleSpriteStripAnimator>();
                anim.Configure(frames, spec.Fps, spec.Loop);

                if (root.TryGetComponent<CircleCollider2D>(out var col))
                {
                    col.isTrigger = true;
                    col.radius = colliderRadius;
                }

                if (root.TryGetComponent<Projectile>(out var proj))
                {
                    var so = new SerializedObject(proj);
                    so.FindProperty("_impactVfxPrefab").objectReferenceValue = impactVfxPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject UpdateOrCreateMinionProjectilePrefab(
            string prefabPath,
            StripSpec spec,
            GameObject impactVfxPrefab,
            float colliderRadius,
            float visualScale,
            Material spriteMaterial)
        {
            Sprite[] frames = LoadStripSprites(spec.AssetPath);

            if (File.Exists(prefabPath))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    root.transform.localScale = new Vector3(visualScale, visualScale, 1f);

                    var sr = root.GetComponent<SpriteRenderer>() ?? root.AddComponent<SpriteRenderer>();
                    ConfigureSpriteRenderer(sr, frames, 5, spriteMaterial);

                    var anim = root.GetComponent<SimpleSpriteStripAnimator>() ?? root.AddComponent<SimpleSpriteStripAnimator>();
                    anim.Configure(frames, spec.Fps, spec.Loop);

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

                    return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
            var go = new GameObject(
                prefabName,
                typeof(SpriteRenderer),
                typeof(SimpleSpriteStripAnimator),
                typeof(CircleCollider2D),
                typeof(Rigidbody2D),
                typeof(MinionProjectile));

            go.transform.localScale = new Vector3(visualScale, visualScale, 1f);
            ConfigureSpriteRenderer(go.GetComponent<SpriteRenderer>(), frames, 5, spriteMaterial);
            go.GetComponent<SimpleSpriteStripAnimator>().Configure(frames, spec.Fps, spec.Loop);

            var newCol = go.GetComponent<CircleCollider2D>();
            newCol.isTrigger = true;
            newCol.radius = colliderRadius;

            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var newProj = go.GetComponent<MinionProjectile>();
            var newSo = new SerializedObject(newProj);
            newSo.FindProperty("_impactVfxPrefab").objectReferenceValue = impactVfxPrefab;
            newSo.ApplyModifiedPropertiesWithoutUndo();

            var saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return saved;
        }

        private static void ConfigureSpriteRenderer(SpriteRenderer sr, Sprite[] frames, int sortingOrder, Material spriteMaterial)
        {
            sr.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            sr.color = Color.white;
            sr.sortingOrder = sortingOrder;
            if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        }

        private static int WireAttackAsset(string fileName, Action<SerializedObject> apply)
        {
            string assetPath = $"{SO_ROOT}/{fileName}";
            var asset = AssetDatabase.LoadAssetAtPath<EnemyAttackSO>(assetPath);
            if (asset == null)
            {
                Debug.LogWarning($"[CombatVfxSync] Missing AttackSO: {assetPath}");
                return 0;
            }
            var so = new SerializedObject(asset);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return 1;
        }

        private static int WireMinionAsset(string fileName, Action<SerializedObject> apply)
        {
            string assetPath = $"{MINION_SO_ROOT}/{fileName}";
            var asset = AssetDatabase.LoadAssetAtPath<MinionDataSO>(assetPath);
            if (asset == null)
            {
                Debug.LogWarning($"[CombatVfxSync] Missing MinionDataSO: {assetPath}");
                return 0;
            }
            var so = new SerializedObject(asset);
            apply(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return 1;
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
