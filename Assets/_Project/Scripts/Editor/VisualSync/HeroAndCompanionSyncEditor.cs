#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Project_D.Combat;
using Project_D.Core;
using Project_D.Enemies.Attacks;
using Project_D.Minions;
using Project_D.Player;
using Project_D.Player.Data;
using Project_D.Sandbox;
using Project_D.UI;
using Project_D.Upgrades;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Đồng bộ trọn bộ 3 Tướng Chính (Witchhunter, AzureSamurai, MageHero T1-T3 + Tier 4 Aura),
    /// 2 dòng Đồng Minh mới (FrostMage, CatfolkDuelist T1-T3), vũ khí/skill dùng chung,
    /// cơ chế khóa tối đa 2 dòng lính (Max T3) và nối Prefab + Lobby/InGame/Sandbox scenes.
    /// </summary>
    public static class HeroAndCompanionSyncEditor
    {
        private const float PPU = 16f;
        private const string HERO_ART_ROOT = "Assets/_Project/Art/Characters/Heroes";
        private const string MINION_ART_ROOT = "Assets/_Project/Art/Characters/Minions";
        private const string HERO_RES_DIR = "Assets/_Project/Resources/Heroes";
        private const string HERO_DB_PATH = HERO_RES_DIR + "/HeroDatabase.asset";

        private const string PLAYER_SO_DIR = "Assets/_Project/ScriptableObjects/Player";
        private const string WEAPON_SO_DIR = "Assets/_Project/ScriptableObjects/Weapons";
        private const string ATTACK_SO_DIR = "Assets/_Project/ScriptableObjects/EnemyAttacks";
        private const string MINION_SO_DIR = "Assets/_Project/ScriptableObjects/Minions";
        private const string RECIPE_SO_DIR = MINION_SO_DIR + "/Recipes";
        private const string UPGRADE_SO_DIR = "Assets/_Project/ScriptableObjects/Upgrades";
        private const string HERO_PROJ_DIR = "Assets/_Project/Prefabs/Projectiles/Heroes";
        private const string MINION_PREFAB_DIR = "Assets/_Project/Prefabs/Minions";
        private const string VFX_DIR = "Assets/_Project/Prefabs/VFX/EnemyAttacks";

        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
        private const string UPGRADE_MGR_PREFAB_PATH = "Assets/_Project/Prefabs/Core/UpgradeManager.prefab";
        private const string MINION_DB_SO_PATH = MINION_SO_DIR + "/MinionDatabase.asset";
        private const string MINION_DB_RES_PATH = "Assets/_Project/Resources/MinionDatabase.asset";

        private const string LOBBY_SCENE_PATH = "Assets/Scenes/Lobby.unity";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";

        private readonly struct UnitPack
        {
            public readonly Sprite[] Idle;
            public readonly Sprite[] Walk;
            public readonly Sprite[] Attack;
            public readonly Sprite[] Die;

            public UnitPack(Sprite[] idle, Sprite[] walk, Sprite[] attack, Sprite[] die)
            {
                Idle = idle;
                Walk = walk;
                Attack = attack;
                Die = die;
            }

            public Sprite Icon => Idle != null && Idle.Length > 0 ? Idle[0] : null;
        }

        [MenuItem("Project_D/Heroes & Companions/Sync All Heroes, Companions & Scenes", false, 5)]
        public static void SyncAllFromMenu()
        {
            SyncAll(logSummary: true);
        }

        public static void SyncAll(bool logSummary)
        {
            EnsureFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Slice sprites for 3 Main Heroes & 2 New Companions
            var witchT1 = ImportUnitPack($"{HERO_ART_ROOT}/Witchhunter/Tier1", "Witchhunter", 0.42f);
            var witchT2 = ImportUnitPack($"{HERO_ART_ROOT}/Witchhunter/Tier2", "WitchhunterInquisitorT2", 0.44f);
            var witchT3 = ImportUnitPack($"{HERO_ART_ROOT}/Witchhunter/Tier3", "WitchhunterInquisitorT3", 0.44f);

            var samuraiT1 = ImportUnitPack($"{HERO_ART_ROOT}/AzureSamurai/Tier1", "AzureSamurai", 0.46f);
            var samuraiT2 = ImportUnitPack($"{HERO_ART_ROOT}/AzureSamurai/Tier2", "AzureSamuraiT2", 0.46f);
            var samuraiT3 = ImportUnitPack($"{HERO_ART_ROOT}/AzureSamurai/Tier3", "AzureSamuraiT3", 0.46f);
            var waveSpriteT1 = ImportSingleSprite($"{HERO_ART_ROOT}/AzureSamurai/Tier1/AzureSamurai_slash_wave.png");
            var waveSpriteT2 = ImportSingleSprite($"{HERO_ART_ROOT}/AzureSamurai/Tier2/AzureSamuraiT2_slash_wave.png");
            var waveSpriteT3 = ImportSingleSprite($"{HERO_ART_ROOT}/AzureSamurai/Tier3/AzureSamuraiT3_slash_wave.png");

            var mageT1 = ImportUnitPack($"{HERO_ART_ROOT}/MageHero/Tier1", "mage", 0.48f);
            var mageT2 = ImportUnitPack($"{HERO_ART_ROOT}/MageHero/Tier2", "MageHeroT2", 0.48f);
            var mageT3 = ImportUnitPack($"{HERO_ART_ROOT}/MageHero/Tier3", "MageHeroT3", 0.48f);
            var orbSpriteT1 = ImportSingleSprite($"{HERO_ART_ROOT}/MageHero/Tier1/mage_orb.png");
            var orbSpriteT2 = ImportSingleSprite($"{HERO_ART_ROOT}/MageHero/Tier2/MageHeroT2_orb.png");
            var orbSpriteT3 = ImportSingleSprite($"{HERO_ART_ROOT}/MageHero/Tier3/MageHeroT3_orb.png");

            var frostT1 = ImportUnitPack($"{MINION_ART_ROOT}/FrostMage/Tier1", "FrostMage", 0.5f);
            var frostT2 = ImportUnitPack($"{MINION_ART_ROOT}/FrostMage/Tier2", "FrostMageT2", 0.5f);
            var frostT3 = ImportUnitPack($"{MINION_ART_ROOT}/FrostMage/Tier3", "FrostMageT3", 0.5f);

            var catT1 = ImportUnitPack($"{MINION_ART_ROOT}/CatfolkDuelist/Tier1", "CatfolkDuelist", 0.5f);
            var catT2 = ImportUnitPack($"{MINION_ART_ROOT}/CatfolkDuelist/Tier2", "CatfolkDuelistT2", 0.5f);
            var catT3 = ImportUnitPack($"{MINION_ART_ROOT}/CatfolkDuelist/Tier3", "CatfolkDuelistT3", 0.5f);

            // 2. Build Projectiles
            Material spriteMat = ResolveSpriteMaterial();
            var impBolt = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_SingleBolt_Impact.prefab");
            var impTriple = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_TripleSpreadShot_Impact.prefab");
            var vfxHeavyCleave = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_HeavyCleave.prefab");
            var vfxSlash = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_SkeletonSlash.prefab");
            var vfxMeteor = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_MeteorDrop.prefab");
            var vfxNova = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_NovaBurst360_Muzzle.prefab");
            var vfxGroundSlam = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_GroundSlam.prefab");

            string basePlayerProj = "Assets/_Project/Prefabs/Projectiles/Projectile_Basic.prefab";
            string baseSharedProj = "Assets/_Project/Prefabs/Projectiles/Projectile_SingleBolt.prefab";

            var projOrbT1 = BuildStaticProjectile(basePlayerProj, $"{HERO_PROJ_DIR}/Projectile_Hero_Orb_T1.prefab", orbSpriteT1, impBolt, 0.24f, 0.72f, spriteMat, isSharedEnemyProj: false);
            var projOrbT2 = BuildStaticProjectile(basePlayerProj, $"{HERO_PROJ_DIR}/Projectile_Hero_Orb_T2.prefab", orbSpriteT2, impBolt, 0.28f, 0.80f, spriteMat, isSharedEnemyProj: false);
            var projOrbT3 = BuildStaticProjectile(basePlayerProj, $"{HERO_PROJ_DIR}/Projectile_Hero_Orb_T3.prefab", orbSpriteT3, impTriple, 0.32f, 0.88f, spriteMat, isSharedEnemyProj: false);

            var projWaveT1 = BuildStaticProjectile(baseSharedProj, $"{HERO_PROJ_DIR}/Projectile_Hero_SlashWave_T1.prefab", waveSpriteT1, impBolt, 0.42f, 0.92f, spriteMat, isSharedEnemyProj: true);
            var projWaveT3 = BuildStaticProjectile(baseSharedProj, $"{HERO_PROJ_DIR}/Projectile_Hero_SlashWave_T3.prefab", waveSpriteT3 != null ? waveSpriteT3 : waveSpriteT2, impTriple, 0.50f, 1.05f, spriteMat, isSharedEnemyProj: true);

            var frostProjT1 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/Projectile_SingleBolt.prefab");
            var frostProjT3 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/Projectile_TripleSpreadShot.prefab");

            // 3. Build Shared Attack SOs for Hero Skills, Samurai Melee, & Frost Mage Slow Bolts
            var sharedTripleProj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/Projectile_TripleSpreadShot.prefab");
            var sharedNovaProj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/Projectile_NovaBurst360.prefab");

            var skillWitchBase = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/HeroSkill_Witchhunter_Barrage.asset",
                "Mưa Đạn Phán Quyết", 8.5f, 6.5f, 0.14f, 1.25f, 5, 34f, false, 11f, sharedTripleProj, impTriple, 0.65f, null);
            var skillWitchAwakened = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/HeroSkill_Witchhunter_Tempest.asset",
                "Bão Đạn Thức Tỉnh", 9.5f, 5.0f, 0.12f, 1.65f, 8, 56f, false, 12.5f, sharedNovaProj != null ? sharedNovaProj : sharedTripleProj, impTriple, 0.72f, null);

            var atkSamuraiT1 = CreateOrUpdateMeleeAttack($"{ATTACK_SO_DIR}/WeaponAtk_Samurai_Slash_T1.asset",
                "Trảm Kiếm Lam", 2.4f, 0.85f, 0.14f, 1.15f, 2.3f, 130f, vfxSlash, 0.85f,
                new CombatEffectConfig(CombatEffectType.Slow, 0.15f, 1.0f));
            var atkSamuraiT2 = CreateOrUpdateMeleeAttack($"{ATTACK_SO_DIR}/WeaponAtk_Samurai_Slash_T2.asset",
                "Liên Trảm Thanh Lam", 2.7f, 0.72f, 0.12f, 1.35f, 2.6f, 145f, vfxHeavyCleave != null ? vfxHeavyCleave : vfxSlash, 0.92f,
                new CombatEffectConfig(CombatEffectType.Slow, 0.2f, 1.2f));
            var atkSamuraiT3 = CreateOrUpdateMeleeAttack($"{ATTACK_SO_DIR}/WeaponAtk_Samurai_Slash_T3.asset",
                "Thiên Lam Kiếm Khí", 3.1f, 0.62f, 0.11f, 1.6f, 3.0f, 165f, vfxHeavyCleave != null ? vfxHeavyCleave : vfxSlash, 1.05f,
                new CombatEffectConfig(CombatEffectType.Slow, 0.25f, 1.5f));

            var skillSamuraiWave = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/HeroSkill_Samurai_Wave.asset",
                "Kiếm Khí Nguyệt Trảm", 8.0f, 5.5f, 0.15f, 1.55f, 1, 0f, false, 10.5f, projWaveT1, impBolt, 0.7f,
                new CombatEffectConfig(CombatEffectType.Knockback, 4.5f, 0.18f));
            var skillSamuraiTriple = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/HeroSkill_Samurai_TripleWave.asset",
                "Tam Tuyệt Nguyệt Trảm", 9.0f, 4.2f, 0.12f, 1.9f, 3, 36f, false, 12f, projWaveT3, impTriple, 0.8f,
                new CombatEffectConfig(CombatEffectType.Knockback, 5.5f, 0.22f));

            var skillMageMeteor = CreateOrUpdateZoneAttack($"{ATTACK_SO_DIR}/HeroSkill_Mage_Meteor.asset",
                "Thiên Thạch Cổ Ngữ", 8.5f, 7.0f, 0.35f, 1.75f, 2.3f, vfxMeteor, 1.0f, new Color(0.58f, 0.45f, 1f, 0.9f));
            var skillMageNova = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/HeroSkill_Mage_Nova.asset",
                "Bão Cầu Thức Tỉnh", 9.0f, 5.2f, 0.18f, 1.95f, 10, 360f, true, 9.5f, sharedNovaProj != null ? sharedNovaProj : sharedTripleProj, vfxNova != null ? vfxNova : impTriple, 0.85f,
                new CombatEffectConfig(CombatEffectType.Burn, 10f, 2.5f, 0.5f));

            var slowChillT1 = new CombatEffectConfig(CombatEffectType.Slow, 0.32f, 2.2f);
            var slowChillT2 = new CombatEffectConfig(CombatEffectType.Slow, 0.40f, 2.6f);
            var slowChillT3 = new CombatEffectConfig(CombatEffectType.Slow, 0.48f, 3.0f);

            var atkFrostT1 = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/Attack_FrostMage_ChillBolt_T1.asset",
                "Tia Băng Giá", 6.2f, 1.45f, 0.22f, 1.0f, 1, 0f, false, 8.5f, frostProjT1, impBolt, 0.55f, slowChillT1);
            var atkFrostT2 = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/Attack_FrostMage_ChillBolt_T2.asset",
                "Song Tia Băng Giá", 6.8f, 1.25f, 0.20f, 1.15f, 2, 18f, false, 9.5f, frostProjT1, impBolt, 0.60f, slowChillT2);
            var atkFrostT3 = CreateOrUpdateVolleyAttack($"{ATTACK_SO_DIR}/Attack_FrostMage_ChillBolt_T3.asset",
                "Chùm Băng Vĩnh Cửu", 7.4f, 1.10f, 0.18f, 1.25f, 3, 28f, false, 10.5f, frostProjT3 != null ? frostProjT3 : frostProjT1, impTriple, 0.68f, slowChillT3);

            // 4. Create/Update Weapons for 3 Heroes (Tier 1..3)
            var pistolT1 = AssetDatabase.LoadAssetAtPath<WeaponDataSO>($"{WEAPON_SO_DIR}/Pistol_Data.asset");
            var pistolT2 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_Witchhunter_T2.asset", "Súng Thẩm Phán (T2)",
                witchT2.Icon, 22, 0f, pistolT1 != null ? pistolT1.ProjectilePrefab : projOrbT1, 2.5f, 8.8f, 2, 14f, null);
            var pistolT3 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_Witchhunter_T3.asset", "Hỏa Ngục Liên Thanh (T3)",
                witchT3.Icon, 30, 0f, pistolT1 != null ? pistolT1.ProjectilePrefab : projOrbT1, 3.1f, 9.5f, 3, 22f, null);

            var weaponSamuraiT1 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_Samurai_T1.asset", "Lam Kiếm (T1)",
                samuraiT1.Icon, 26, 0f, null, 1.5f, 2.5f, 1, 0f, atkSamuraiT1);
            var weaponSamuraiT2 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_Samurai_T2.asset", "Thanh Lam Kiếm (T2)",
                samuraiT2.Icon, 36, 0f, null, 1.7f, 2.8f, 1, 0f, atkSamuraiT2);
            var weaponSamuraiT3 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_Samurai_T3.asset", "Thần Lam Đoạt Mệnh (T3)",
                samuraiT3.Icon, 48, 0f, null, 1.9f, 3.2f, 1, 0f, atkSamuraiT3);

            var weaponMageT1 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_MageHero_T1.asset", "Trượng Huyền Cầu (T1)",
                mageT1.Icon, 20, 0f, projOrbT1, 1.65f, 8.5f, 1, 0f, null);
            var weaponMageT2 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_MageHero_T2.asset", "Trượng Sao Băng (T2)",
                mageT2.Icon, 28, 0f, projOrbT2, 1.9f, 9.0f, 2, 16f, null);
            var weaponMageT3 = CreateOrUpdateWeapon($"{WEAPON_SO_DIR}/Weapon_MageHero_T3.asset", "Thiên Giới Cổ Trượng (T3)",
                mageT3.Icon, 38, 0f, projOrbT3, 2.2f, 9.8f, 3, 26f, null);

            // 5. PlayerDataSO profiles
            var pWitch = CreateOrUpdatePlayerData($"{PLAYER_SO_DIR}/PlayerData_Witchhunter.asset", "witchhunter", "Witchhunter",
                "Xạ thủ linh hoạt, tốc độ bắn cao và dọn quái tầm xa vượt trội.", witchT1.Icon, 960, 5.25f, 4.4f, 0f, 2, 1.12f, 0);
            var pSamurai = CreateOrUpdatePlayerData($"{PLAYER_SO_DIR}/PlayerData_AzureSamurai.asset", "azure_samurai", "Azure Samurai",
                "Kiếm sĩ cận chiến máu trâu, tốc chạy cao, chém quét diện rộng và phóng kiếm khí.", samuraiT1.Icon, 1220, 5.6f, 3.6f, 2f, 8, 1.05f, 0);
            var pMage = CreateOrUpdatePlayerData($"{PLAYER_SO_DIR}/PlayerData_MageHero.asset", "mage_hero", "Arcane Mage",
                "Pháp sư triệu hồi cường hóa đội lính đồng minh và gọi thiên thạch cổ ngữ.", mageT1.Icon, 880, 4.85f, 4.2f, 1f, 4, 1.0f, 0);

            // 6. HeroDataSO x3 + HeroDatabaseSO
            var heroWitch = CreateOrUpdateHeroData(
                $"{HERO_RES_DIR}/Hero_Witchhunter.asset", "witchhunter", "Witchhunter", "Xạ Thủ Phán Quyết",
                "Thợ săn tầm xa chuyên trị bão đạn nhanh. Tiến hóa theo Cấp độ và Số quái tiêu diệt.",
                new Color(0.94f, 0.74f, 0.28f), new Color(1f, 0.84f, 0.25f, 0.82f),
                pWitch, 10f, -0.07f, pistolT1, skillWitchBase, 6.5f,
                "Nhịp Săn Tốc Độ", "+12% Tốc độ bắn gốc và +0.9m tầm hút ngọc.", 0f, 0f, 0f,
                witchT1, witchT2, witchT3,
                new[]
                {
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 2, StageTitle = "Thợ Săn Lành Nghề",
                        ConditionSummary = "Đạt Lv.3 và hạ 20 quái",
                        RequiredLevel = 3, RequiredKills = 20,
                        BonusMaxHealth = 160, BonusDamage = 8, BonusFireRate = 0.20f, BonusMoveSpeed = 0.08f,
                        OverrideWeapon = pistolT2
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 3, StageTitle = "Phán Quyết Giả",
                        ConditionSummary = "Đạt Lv.6 và hạ 55 quái",
                        RequiredLevel = 6, RequiredKills = 55,
                        BonusMaxHealth = 260, BonusDamage = 14, BonusFireRate = 0.25f, BonusMoveSpeed = 0.10f,
                        OverrideWeapon = pistolT3
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 4, StageTitle = "Thiên Sứ Phán Quyết",
                        ConditionSummary = "Đạt Lv.9, hạ 100 quái và tới Tầng 3",
                        RequiredLevel = 9, RequiredKills = 100, RequiredFloor = 3,
                        BonusMaxHealth = 420, BonusDamage = 24, BonusFireRate = 0.35f, BonusMoveSpeed = 0.12f, BonusMinionDamagePercent = 0.15f,
                        UnlockSpecialSkill = skillWitchAwakened, SpecialSkillCooldownOverride = 5.0f
                    }
                });

            var heroSamurai = CreateOrUpdateHeroData(
                $"{HERO_RES_DIR}/Hero_AzureSamurai.asset", "azure_samurai", "Azure Samurai", "Kiếm Sĩ Thanh Lam",
                "Đấu sĩ cận chiến tốc độ cao với nhát chém quét rộng và kiếm khí đẩy lùi.",
                new Color(0.28f, 0.72f, 0.98f), new Color(0.26f, 0.80f, 1f, 0.85f),
                pSamurai, 10f, -0.05f, weaponSamuraiT1, skillSamuraiWave, 5.5f,
                "Hộ Thân Kiếm Ý", "Khởi đầu với máu cao (+260 HP so với chuẩn), +2 HP/s hồi phục.", 0.05f, 0f, 0f,
                samuraiT1, samuraiT2, samuraiT3,
                new[]
                {
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 2, StageTitle = "Kiếm Khách Lãng Du",
                        ConditionSummary = "Tới Tầng 2 và hạ 18 quái",
                        RequiredFloor = 2, RequiredKills = 18,
                        BonusMaxHealth = 220, BonusDamage = 10, BonusMoveSpeed = 0.10f,
                        OverrideWeapon = weaponSamuraiT2
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 3, StageTitle = "Thanh Lam Kiếm Tôn",
                        ConditionSummary = "Tới Tầng 4 và hạ 45 quái",
                        RequiredFloor = 4, RequiredKills = 45,
                        BonusMaxHealth = 320, BonusDamage = 18, BonusMoveSpeed = 0.12f, BonusMinionDamagePercent = 0.15f,
                        OverrideWeapon = weaponSamuraiT3
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 4, StageTitle = "Thiên Lam Kiếm Thánh",
                        ConditionSummary = "Tới Tầng 6, hạ 85 quái và có 1 lính T3",
                        RequiredFloor = 6, RequiredKills = 85, RequiredTier3CompanionCount = 1,
                        BonusMaxHealth = 520, BonusDamage = 30, BonusFireRate = 0.25f, BonusMoveSpeed = 0.15f, BonusMinionDamagePercent = 0.20f,
                        UnlockSpecialSkill = skillSamuraiTriple, SpecialSkillCooldownOverride = 4.2f
                    }
                });

            var heroMage = CreateOrUpdateHeroData(
                $"{HERO_RES_DIR}/Hero_MageHero.asset", "mage_hero", "Arcane Mage", "Đại Pháp Sư Cổ Ngữ",
                "Pháp sư chỉ huy đội lính cực mạnh, triệu hồi thiên thạch và thức tỉnh bão cầu 360°.",
                new Color(0.76f, 0.45f, 0.98f), new Color(0.84f, 0.48f, 1f, 0.85f),
                pMage, 9f, -0.05f, weaponMageT1, skillMageMeteor, 7.0f,
                "Hiệu Triệu Cổ Ngữ", "Tăng +20% Sát thương, +15% Tốc đánh và +20% Máu cho toàn đội Lính.", 0.20f, 0.15f, 0.20f,
                mageT1, mageT2, mageT3,
                new[]
                {
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 2, StageTitle = "Học Giả Tinh Tú",
                        ConditionSummary = "Thu thập 40 Soul và có ít nhất 1 lính",
                        RequiredTotalSouls = 40, RequiredCompanionCount = 1,
                        BonusMaxHealth = 140, BonusDamage = 10, BonusPickupRadius = 1.0f, BonusMinionDamagePercent = 0.12f,
                        OverrideWeapon = weaponMageT2
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 3, StageTitle = "Đại Pháp Sư",
                        ConditionSummary = "Thu thập 110 Soul, Tầng 3 và có 2 lính",
                        RequiredTotalSouls = 110, RequiredFloor = 3, RequiredCompanionCount = 2,
                        BonusMaxHealth = 220, BonusDamage = 18, BonusFireRate = 0.22f, BonusMinionDamagePercent = 0.18f,
                        OverrideWeapon = weaponMageT3
                    },
                    new HeroTierEvolutionStage
                    {
                        TargetTier = 4, StageTitle = "Chủ Tể Cổ Ngữ",
                        ConditionSummary = "Thu thập 220 Soul, Tầng 5 và có 3 lính",
                        RequiredTotalSouls = 220, RequiredFloor = 5, RequiredCompanionCount = 3,
                        BonusMaxHealth = 360, BonusDamage = 28, BonusFireRate = 0.35f, BonusMinionDamagePercent = 0.25f,
                        UnlockSpecialSkill = skillMageNova, SpecialSkillCooldownOverride = 5.2f
                    }
                });

            SaveHeroDatabase(new[] { heroWitch, heroSamurai, heroMage });

            // 7. Create 2 New Companion Lines (FrostMage + CatfolkDuelist T1-T3 ONLY) & tag existing Warrior/Archer CompanionLineId
            TagExistingCompanionLine("Minion_minion_warrior_T1.asset", "warrior");
            TagExistingCompanionLine("Minion_minion_warrior_T2.asset", "warrior");
            TagExistingCompanionLine("Minion_minion_warrior_T3.asset", "warrior");
            TagExistingCompanionLine("Minion_minion_archer_T1.asset", "archer");
            TagExistingCompanionLine("Minion_minion_archer_T2.asset", "archer");
            TagExistingCompanionLine("Minion_minion_archer_T3.asset", "archer");

            string archerBasePrefab = $"{MINION_PREFAB_DIR}/Minion_Archer.prefab";
            string warriorBasePrefab = $"{MINION_PREFAB_DIR}/Minion_Warrior.prefab";

            var fmPrefab1 = CreateMinionPrefab(archerBasePrefab, $"{MINION_PREFAB_DIR}/Minion_FrostMage_T1.prefab", frostT1, 0.30f, 0.42f);
            var fmPrefab2 = CreateMinionPrefab(archerBasePrefab, $"{MINION_PREFAB_DIR}/Minion_FrostMage_T2.prefab", frostT2, 0.34f, 0.48f);
            var fmPrefab3 = CreateMinionPrefab(archerBasePrefab, $"{MINION_PREFAB_DIR}/Minion_FrostMage_T3.prefab", frostT3, 0.38f, 0.54f);

            var cdPrefab1 = CreateMinionPrefab(warriorBasePrefab, $"{MINION_PREFAB_DIR}/Minion_CatfolkDuelist_T1.prefab", catT1, 0.32f, 0.44f);
            var cdPrefab2 = CreateMinionPrefab(warriorBasePrefab, $"{MINION_PREFAB_DIR}/Minion_CatfolkDuelist_T2.prefab", catT2, 0.36f, 0.50f);
            var cdPrefab3 = CreateMinionPrefab(warriorBasePrefab, $"{MINION_PREFAB_DIR}/Minion_CatfolkDuelist_T3.prefab", catT3, 0.40f, 0.56f);

            var fmData1 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_frost_mage_T1.asset",
                "minion_frost_mage_t1", "frost_mage", "Pháp Sư Băng (T1)",
                "Đồng minh tầm xa bắn tia băng làm chậm quái.", MinionClass.Mage, MinionTier.Tier1,
                frostT1.Icon, 95, 16, 6.2f, 1.15f, 4.4f, 8.5f, 0.3f, AttackMethod.RangedProjectile, atkFrostT1, null, vfxSlash, 0.75f, 0.1f, fmPrefab1);

            var fmData2 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_frost_mage_T2.asset",
                "minion_frost_mage_t2", "frost_mage", "Đại Pháp Sư Băng (T2)",
                "Bắn song tia băng làm chậm sâu đội hình quái.", MinionClass.Mage, MinionTier.Tier2,
                frostT2.Icon, 175, 26, 6.8f, 1.30f, 4.6f, 9.0f, 0.5f, AttackMethod.RangedProjectile, atkFrostT2, null, vfxSlash, 0.85f, 0.1f, fmPrefab2);

            var fmData3 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_frost_mage_T3.asset",
                "minion_frost_mage_t3", "frost_mage", "Băng Thần Hộ Vệ (T3)",
                "Bậc tối đa đồng minh: bắn chùm 3 tia băng khóa tốc quái.", MinionClass.Mage, MinionTier.Tier3,
                frostT3.Icon, 300, 42, 7.4f, 1.45f, 4.8f, 9.5f, 0.8f, AttackMethod.RangedProjectile, atkFrostT3, null, vfxSlash, 0.95f, 0.1f, fmPrefab3);

            var cdData1 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_catfolk_duelist_T1.asset",
                "minion_catfolk_duelist_t1", "catfolk_duelist", "Mèo Song Kiếm (T1)",
                "Đồng minh cận chiến cơ động, áp sát và chém cực nhanh.", MinionClass.Warrior, MinionTier.Tier1,
                catT1.Icon, 125, 18, 1.45f, 1.85f, 5.8f, 8.0f, 0.8f, AttackMethod.Melee, null, null, vfxSlash, 0.65f, 0.08f, cdPrefab1);

            var cdData2 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_catfolk_duelist_T2.asset",
                "minion_catfolk_duelist_t2", "catfolk_duelist", "Ảnh Miêu Kiếm Sĩ (T2)",
                "Tốc độ chém và áp sát vượt trội, dọn quái đơn lẻ.", MinionClass.Warrior, MinionTier.Tier2,
                catT2.Icon, 225, 32, 1.65f, 2.25f, 6.3f, 8.8f, 1.2f, AttackMethod.Melee, null, null, vfxHeavyCleave != null ? vfxHeavyCleave : vfxSlash, 0.72f, 0.08f, cdPrefab2);

            var cdData3 = CreateOrUpdateMinionData($"{MINION_SO_DIR}/Minion_minion_catfolk_duelist_T3.asset",
                "minion_catfolk_duelist_t3", "catfolk_duelist", "Hoàng Kim Miêu Tôn (T3)",
                "Bậc tối đa đồng minh: sát thủ cận chiến tốc độ siêu thanh.", MinionClass.Warrior, MinionTier.Tier3,
                catT3.Icon, 390, 52, 1.9f, 2.75f, 6.8f, 9.5f, 1.5f, AttackMethod.Melee, null, null, vfxGroundSlam != null ? vfxGroundSlam : vfxSlash, 0.80f, 0.08f, cdPrefab3);

            // 8. Recipes (T1 -> T2 -> T3 ONLY)
            CreateOrUpdateRecipe($"{RECIPE_SO_DIR}/recipe_frost_mage_t1_to_t2.asset", "Hợp Thể Pháp Sư Băng T2", fmData1, 3, fmData2);
            CreateOrUpdateRecipe($"{RECIPE_SO_DIR}/recipe_frost_mage_t2_to_t3.asset", "Hợp Thể Băng Thần T3", fmData2, 3, fmData3);
            CreateOrUpdateRecipe($"{RECIPE_SO_DIR}/recipe_catfolk_t1_to_t2.asset", "Hợp Thể Mèo Kiếm T2", cdData1, 3, cdData2);
            CreateOrUpdateRecipe($"{RECIPE_SO_DIR}/recipe_catfolk_t2_to_t3.asset", "Hợp Thể Hoàng Kim Miêu T3", cdData2, 3, cdData3);

            // 9. Summon Upgrade Cards
            var cardFrost = CreateOrUpdateSummonCard($"{UPGRADE_SO_DIR}/card_summon_frost_mage_t1.asset",
                "summon_frost_mage_t1", "Triệu Hồi Pháp Sư Băng",
                "Triệu hồi 1 Pháp Sư Băng bắn tia làm chậm (Chiếm 1/2 dòng đồng minh).", frostT1.Icon, fmData1);
            var cardCatfolk = CreateOrUpdateSummonCard($"{UPGRADE_SO_DIR}/card_summon_catfolk_duelist_t1.asset",
                "summon_catfolk_duelist_t1", "Triệu Hồi Mèo Song Kiếm",
                "Triệu hồi 1 Mèo Song Kiếm tốc chiến cận chiến (Chiếm 1/2 dòng đồng minh).", catT1.Icon, cdData1);

            // 10. Rebuild both MinionDatabases (strip T4 recipes, add new T1-T3 minions & recipes)
            PopulateMinionDatabase(MINION_DB_SO_PATH);
            PopulateMinionDatabase(MINION_DB_RES_PATH);

            // 11. Wire Player.prefab, GameCanvas.prefab, UpgradeManager.prefab & Scenes
            WirePlayerPrefab();
            WireGameCanvasPrefab();
            WireUpgradeManagerPrefab(new[] { cardFrost, cardCatfolk });
            UpdateScenes(new[] { cardFrost, cardCatfolk });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log("<color=green><b>[HeroAndCompanionSync]</b></color> Đã đồng bộ 3 Tướng Chính (Tier 1-4), 2 Đồng Minh mới (FrostMage & CatfolkDuelist Max T3), khóa 2 dòng lính và cập nhật Lobby / InGame / Sandbox!");
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder(HERO_RES_DIR);
            EnsureFolder(PLAYER_SO_DIR);
            EnsureFolder(WEAPON_SO_DIR);
            EnsureFolder(ATTACK_SO_DIR);
            EnsureFolder(MINION_SO_DIR);
            EnsureFolder(RECIPE_SO_DIR);
            EnsureFolder(UPGRADE_SO_DIR);
            EnsureFolder(HERO_PROJ_DIR);
            EnsureFolder(MINION_PREFAB_DIR);
        }

        private static void EnsureFolder(string assetFolder)
        {
            string full = Path.GetFullPath(assetFolder);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        private static UnitPack ImportUnitPack(string folder, string prefix, float pivotX)
        {
            return new UnitPack(
                SliceStrip($"{folder}/{prefix}_idle_strip.png", 32, 4, pivotX),
                SliceStrip($"{folder}/{prefix}_walk_strip.png", 32, 4, pivotX),
                SliceStrip($"{folder}/{prefix}_attack_strip.png", 32, 5, pivotX),
                SliceStrip($"{folder}/{prefix}_die_strip.png", 32, 4, pivotX));
        }

        private static Sprite[] SliceStrip(string assetPath, int cellSize, int frameCount, float pivotX)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[HeroAndCompanionSync] Missing strip: {assetPath}");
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
                    pivot = new Vector2(pivotX, 0.34f)
                };
            }
            importer.spritesheet = metas;
#pragma warning restore 0618
            importer.SaveAndReimport();

            var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>(frameCount);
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
            if (importer == null) return null;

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

        private static Material ResolveSpriteMaterial()
        {
            var baseProj = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/EnemyProjectile.prefab");
            if (baseProj != null && baseProj.TryGetComponent<SpriteRenderer>(out var sr)) return sr.sharedMaterial;
            return null;
        }

        private static GameObject BuildStaticProjectile(
            string basePrefabPath,
            string targetPath,
            Sprite sprite,
            GameObject impactVfx,
            float colliderRadius,
            float scale,
            Material mat,
            bool isSharedEnemyProj)
        {
            if (!File.Exists(basePrefabPath)) return null;
            if (!File.Exists(targetPath)) AssetDatabase.CopyAsset(basePrefabPath, targetPath);

            GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
            try
            {
                root.transform.localScale = new Vector3(scale, scale, 1f);
                if (root.TryGetComponent<SimpleSpriteStripAnimator>(out var anim))
                {
                    UnityEngine.Object.DestroyImmediate(anim);
                }
                if (root.TryGetComponent<SpriteRenderer>(out var sr))
                {
                    if (sprite != null) sr.sprite = sprite;
                    sr.color = Color.white;
                    sr.sortingOrder = 6;
                    if (mat != null) sr.sharedMaterial = mat;
                }
                if (root.TryGetComponent<CircleCollider2D>(out var col))
                {
                    col.isTrigger = true;
                    col.radius = colliderRadius;
                }
                if (!isSharedEnemyProj && root.TryGetComponent<Projectile>(out var p))
                {
                    var so = new SerializedObject(p);
                    var vfxProp = so.FindProperty("_impactVfxPrefab");
                    if (vfxProp != null) vfxProp.objectReferenceValue = impactVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                return PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static T LoadOrCreateSO<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static MeleeArcAttackSO CreateOrUpdateMeleeAttack(
            string path, string atkName, float range, float cooldown, float windup, float dmgMult, float radius, float arcAngle,
            GameObject vfx, float vfxScale, CombatEffectConfig effect)
        {
            var atk = LoadOrCreateSO<MeleeArcAttackSO>(path);
            var so = new SerializedObject(atk);
            so.FindProperty("_attackName").stringValue = atkName;
            so.FindProperty("_triggerRange").floatValue = range;
            so.FindProperty("_cooldown").floatValue = cooldown;
            so.FindProperty("_windupDuration").floatValue = windup;
            so.FindProperty("_damageMultiplier").floatValue = dmgMult;
            so.FindProperty("_aoeRadius").floatValue = radius;
            so.FindProperty("_arcAngle").floatValue = arcAngle;
            so.FindProperty("_lockMovementDuringWindup").boolValue = false;
            so.FindProperty("_showDangerTelegraph").boolValue = false;
            so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfx;
            so.FindProperty("_executeVfxScale").floatValue = vfxScale;
            AssignSingleEffect(so.FindProperty("_effects"), effect);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(atk);
            return atk;
        }

        private static ProjectileVolleyAttackSO CreateOrUpdateVolleyAttack(
            string path, string atkName, float range, float cooldown, float windup, float dmgMult,
            int count, float spread, bool full360, float speed, GameObject projPrefab, GameObject vfx, float vfxScale,
            CombatEffectConfig? effect)
        {
            var atk = LoadOrCreateSO<ProjectileVolleyAttackSO>(path);
            var so = new SerializedObject(atk);
            so.FindProperty("_attackName").stringValue = atkName;
            so.FindProperty("_triggerRange").floatValue = range;
            so.FindProperty("_cooldown").floatValue = cooldown;
            so.FindProperty("_windupDuration").floatValue = windup;
            so.FindProperty("_damageMultiplier").floatValue = dmgMult;
            so.FindProperty("_lockMovementDuringWindup").boolValue = false;
            so.FindProperty("_showDangerTelegraph").boolValue = false;
            so.FindProperty("_projectilePrefab").objectReferenceValue = projPrefab;
            so.FindProperty("_projectileCount").intValue = count;
            so.FindProperty("_spreadAngle").floatValue = spread;
            so.FindProperty("_fullCircle360").boolValue = full360;
            so.FindProperty("_projectileSpeed").floatValue = speed;
            so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfx;
            so.FindProperty("_executeVfxScale").floatValue = vfxScale;
            if (effect.HasValue) AssignSingleEffect(so.FindProperty("_effects"), effect.Value);
            else so.FindProperty("_effects").ClearArray();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(atk);
            return atk;
        }

        private static GroundZoneSpellAttackSO CreateOrUpdateZoneAttack(
            string path, string atkName, float range, float cooldown, float windup, float dmgMult,
            float radius, GameObject vfx, float vfxScale, Color activeColor)
        {
            var atk = LoadOrCreateSO<GroundZoneSpellAttackSO>(path);
            var so = new SerializedObject(atk);
            so.FindProperty("_attackName").stringValue = atkName;
            so.FindProperty("_triggerRange").floatValue = range;
            so.FindProperty("_cooldown").floatValue = cooldown;
            so.FindProperty("_windupDuration").floatValue = windup;
            so.FindProperty("_damageMultiplier").floatValue = dmgMult;
            so.FindProperty("_aoeRadius").floatValue = radius;
            so.FindProperty("_lockMovementDuringWindup").boolValue = false;
            so.FindProperty("_showDangerTelegraph").boolValue = false;
            so.FindProperty("_executeVfxPrefab").objectReferenceValue = vfx;
            so.FindProperty("_executeVfxScale").floatValue = vfxScale;
            so.FindProperty("_activeZoneColor").colorValue = activeColor;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(atk);
            return atk;
        }

        private static void AssignSingleEffect(SerializedProperty effectsProp, CombatEffectConfig effect)
        {
            effectsProp.arraySize = 1;
            var el = effectsProp.GetArrayElementAtIndex(0);
            el.FindPropertyRelative("_type").enumValueIndex = (int)effect.Type;
            el.FindPropertyRelative("_magnitude").floatValue = effect.Magnitude;
            el.FindPropertyRelative("_duration").floatValue = effect.Duration;
            el.FindPropertyRelative("_tickInterval").floatValue = effect.TickInterval;
        }

        private static WeaponDataSO CreateOrUpdateWeapon(
            string path, string weaponName, Sprite icon, int damage, float knockback,
            GameObject projPrefab, float fireRate, float range, int projectilesPerShot, float spreadAngle, EnemyAttackSO sharedAttack)
        {
            var w = LoadOrCreateSO<WeaponDataSO>(path);
            var so = new SerializedObject(w);
            so.FindProperty("_weaponName").stringValue = weaponName;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_damage").intValue = damage;
            so.FindProperty("_knockbackForce").floatValue = knockback;
            so.FindProperty("_projectilePrefab").objectReferenceValue = projPrefab;
            so.FindProperty("_fireRate").floatValue = fireRate;
            so.FindProperty("_range").floatValue = range;
            so.FindProperty("_projectilesPerShot").intValue = projectilesPerShot;
            so.FindProperty("_spreadAngle").floatValue = spreadAngle;
            so.FindProperty("_sharedAttack").objectReferenceValue = sharedAttack;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(w);
            return w;
        }

        private static PlayerDataSO CreateOrUpdatePlayerData(
            string path, string id, string name, string desc, Sprite portrait,
            int hp, float speed, float pickup, float regen, int dmgBonus, float fireRateMod, int projBonus)
        {
            var p = LoadOrCreateSO<PlayerDataSO>(path);
            var so = new SerializedObject(p);
            so.FindProperty("_characterId").stringValue = id;
            so.FindProperty("_characterName").stringValue = name;
            so.FindProperty("_description").stringValue = desc;
            so.FindProperty("_portrait").objectReferenceValue = portrait;
            so.FindProperty("_baseMaxHealth").intValue = hp;
            so.FindProperty("_baseMoveSpeed").floatValue = speed;
            so.FindProperty("_basePickupRadius").floatValue = pickup;
            so.FindProperty("_baseHealthRegen").floatValue = regen;
            so.FindProperty("_baseDamageBonus").intValue = dmgBonus;
            so.FindProperty("_baseFireRateModifier").floatValue = fireRateMod;
            so.FindProperty("_baseProjectilesBonus").intValue = projBonus;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(p);
            return p;
        }

        private static HeroDataSO CreateOrUpdateHeroData(
            string path, string heroId, string heroName, string roleTitle, string desc,
            Color themeColor, Color auraColor, PlayerDataSO basePlayerData, float walkFps, float pivotOffsetX,
            WeaponDataSO startWeapon, EnemyAttackSO baseSpecial, float specialCd,
            string passiveName, string passiveSummary, float mDmgBonus, float mAtkSpdBonus, float mHpBonus,
            UnitPack t1, UnitPack t2, UnitPack t3, HeroTierEvolutionStage[] stages)
        {
            var h = LoadOrCreateSO<HeroDataSO>(path);
            var so = new SerializedObject(h);
            so.FindProperty("_heroId").stringValue = heroId;
            so.FindProperty("_heroName").stringValue = heroName;
            so.FindProperty("_roleTitle").stringValue = roleTitle;
            so.FindProperty("_description").stringValue = desc;
            so.FindProperty("_themeColor").colorValue = themeColor;
            so.FindProperty("_tier4AuraColor").colorValue = auraColor;
            so.FindProperty("_basePlayerData").objectReferenceValue = basePlayerData;
            so.FindProperty("_walkFps").floatValue = walkFps;
            so.FindProperty("_pivotOffsetX").floatValue = pivotOffsetX;
            so.FindProperty("_startingWeapon").objectReferenceValue = startWeapon;
            so.FindProperty("_baseSpecialSkill").objectReferenceValue = baseSpecial;
            so.FindProperty("_baseSpecialCooldown").floatValue = specialCd;
            so.FindProperty("_passiveName").stringValue = passiveName;
            so.FindProperty("_passiveSummary").stringValue = passiveSummary;
            so.FindProperty("_startingMinionDamageBonus").floatValue = mDmgBonus;
            so.FindProperty("_startingMinionAttackSpeedBonus").floatValue = mAtkSpdBonus;
            so.FindProperty("_startingMinionMaxHealthBonus").floatValue = mHpBonus;

            WriteVisuals(so.FindProperty("_tier1Visuals"), t1);
            WriteVisuals(so.FindProperty("_tier2Visuals"), t2);
            WriteVisuals(so.FindProperty("_tier3Visuals"), t3);

            var stagesProp = so.FindProperty("_evolutionStages");
            stagesProp.arraySize = stages.Length;
            for (int i = 0; i < stages.Length; i++)
            {
                var st = stages[i];
                var el = stagesProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("TargetTier").intValue = st.TargetTier;
                el.FindPropertyRelative("StageTitle").stringValue = st.StageTitle;
                el.FindPropertyRelative("ConditionSummary").stringValue = st.ConditionSummary;
                el.FindPropertyRelative("RequiredLevel").intValue = st.RequiredLevel;
                el.FindPropertyRelative("RequiredKills").intValue = st.RequiredKills;
                el.FindPropertyRelative("RequiredFloor").intValue = st.RequiredFloor;
                el.FindPropertyRelative("RequiredTotalSouls").intValue = st.RequiredTotalSouls;
                el.FindPropertyRelative("RequiredCompanionCount").intValue = st.RequiredCompanionCount;
                el.FindPropertyRelative("RequiredTier3CompanionCount").intValue = st.RequiredTier3CompanionCount;
                el.FindPropertyRelative("BonusMaxHealth").intValue = st.BonusMaxHealth;
                el.FindPropertyRelative("BonusDamage").intValue = st.BonusDamage;
                el.FindPropertyRelative("BonusFireRate").floatValue = st.BonusFireRate;
                el.FindPropertyRelative("BonusMoveSpeed").floatValue = st.BonusMoveSpeed;
                el.FindPropertyRelative("BonusPickupRadius").floatValue = st.BonusPickupRadius;
                el.FindPropertyRelative("BonusMinionDamagePercent").floatValue = st.BonusMinionDamagePercent;
                el.FindPropertyRelative("OverrideWeapon").objectReferenceValue = st.OverrideWeapon;
                el.FindPropertyRelative("UnlockSpecialSkill").objectReferenceValue = st.UnlockSpecialSkill;
                el.FindPropertyRelative("SpecialSkillCooldownOverride").floatValue = st.SpecialSkillCooldownOverride;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(h);
            return h;
        }

        private static void WriteVisuals(SerializedProperty prop, UnitPack pack)
        {
            WriteSpriteArray(prop.FindPropertyRelative("IdleFrames"), pack.Idle);
            WriteSpriteArray(prop.FindPropertyRelative("WalkFrames"), pack.Walk);
            WriteSpriteArray(prop.FindPropertyRelative("AttackFrames"), pack.Attack);
            WriteSpriteArray(prop.FindPropertyRelative("DieFrames"), pack.Die);
        }

        private static void WriteSpriteArray(SerializedProperty arrProp, Sprite[] sprites)
        {
            int len = sprites != null ? sprites.Length : 0;
            arrProp.arraySize = len;
            for (int i = 0; i < len; i++)
            {
                arrProp.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static void SaveHeroDatabase(HeroDataSO[] heroes)
        {
            var db = LoadOrCreateSO<HeroDatabaseSO>(HERO_DB_PATH);
            var so = new SerializedObject(db);
            var listProp = so.FindProperty("_heroes");
            listProp.arraySize = heroes.Length;
            for (int i = 0; i < heroes.Length; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = heroes[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
        }

        private static void TagExistingCompanionLine(string fileName, string lineId)
        {
            var data = AssetDatabase.LoadAssetAtPath<MinionDataSO>($"{MINION_SO_DIR}/{fileName}");
            if (data == null) return;
            var so = new SerializedObject(data);
            var prop = so.FindProperty("_companionLineId");
            if (prop != null) prop.stringValue = lineId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        private static GameObject CreateMinionPrefab(string sourcePath, string targetPath, UnitPack visuals, float solidRadius, float hurtRadius)
        {
            if (!File.Exists(sourcePath)) return null;
            if (!File.Exists(targetPath)) AssetDatabase.CopyAsset(sourcePath, targetPath);

            GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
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
                solidCol.offset = new Vector2(0f, -0.06f);
                solidCol.radius = solidRadius;

                var hurtCol = cols.Length > 1 ? cols[1] : root.AddComponent<CircleCollider2D>();
                hurtCol.isTrigger = true;
                hurtCol.offset = new Vector2(0f, 0.04f);
                hurtCol.radius = hurtRadius;

                return PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static MinionDataSO CreateOrUpdateMinionData(
            string path, string id, string lineId, string minionName, string desc,
            MinionClass minionClass, MinionTier tier, Sprite icon,
            int maxHp, int atkDmg, float atkRange, float atkSpd, float moveSpd, float aggroRange, float knockback,
            AttackMethod method, EnemyAttackSO sharedAtk, GameObject projPrefab, GameObject vfxPrefab, float vfxScale, float impactDelay,
            GameObject prefab)
        {
            var data = LoadOrCreateSO<MinionDataSO>(path);
            var so = new SerializedObject(data);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_companionLineId").stringValue = lineId;
            so.FindProperty("_minionName").stringValue = minionName;
            so.FindProperty("_description").stringValue = desc;
            so.FindProperty("_class").enumValueIndex = (int)minionClass;
            so.FindProperty("_tier").enumValueIndex = GetEnumIndex(so.FindProperty("_tier"), tier.ToString());
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_maxHealth").intValue = maxHp;
            so.FindProperty("_attackDamage").intValue = atkDmg;
            so.FindProperty("_attackRange").floatValue = atkRange;
            so.FindProperty("_attackSpeed").floatValue = atkSpd;
            so.FindProperty("_moveSpeed").floatValue = moveSpd;
            so.FindProperty("_aggroRange").floatValue = aggroRange;
            so.FindProperty("_knockbackForce").floatValue = knockback;
            so.FindProperty("_attackMethod").enumValueIndex = (int)method;
            so.FindProperty("_sharedAttack").objectReferenceValue = sharedAtk;
            so.FindProperty("_projectilePrefab").objectReferenceValue = projPrefab;
            so.FindProperty("_attackVfxPrefab").objectReferenceValue = vfxPrefab;
            so.FindProperty("_attackVfxScale").floatValue = vfxScale;
            so.FindProperty("_attackImpactDelay").floatValue = impactDelay;
            so.FindProperty("_prefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static int GetEnumIndex(SerializedProperty enumProp, string name)
        {
            string[] names = enumProp.enumNames;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] == name) return i;
            }
            return 0;
        }

        private static void CreateOrUpdateRecipe(string path, string recipeName, MinionDataSO inputMinion, int count, MinionDataSO outputMinion)
        {
            var r = LoadOrCreateSO<MergeRecipeSO>(path);
            var so = new SerializedObject(r);
            so.FindProperty("_recipeName").stringValue = recipeName;
            so.FindProperty("_outputMinion").objectReferenceValue = outputMinion;
            so.FindProperty("_requiresSpecialUnlock").boolValue = false;
            var ingProp = so.FindProperty("_ingredients");
            ingProp.arraySize = 1;
            var el = ingProp.GetArrayElementAtIndex(0);
            el.FindPropertyRelative("_minionData").objectReferenceValue = inputMinion;
            el.FindPropertyRelative("_count").intValue = count;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(r);
        }

        private static UpgradeDataSO CreateOrUpdateSummonCard(string path, string id, string title, string desc, Sprite icon, MinionDataSO minionData)
        {
            var card = LoadOrCreateSO<UpgradeDataSO>(path);
            var so = new SerializedObject(card);
            so.FindProperty("_upgradeId").stringValue = id;
            so.FindProperty("_title").stringValue = title;
            so.FindProperty("_description").stringValue = desc;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_type").enumValueIndex = GetEnumIndex(so.FindProperty("_type"), UpgradeType.SummonMinion.ToString());
            so.FindProperty("_value").floatValue = 1f;
            so.FindProperty("_minionData").objectReferenceValue = minionData;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            return card;
        }

        private static void PopulateMinionDatabase(string dbPath)
        {
            var db = AssetDatabase.LoadAssetAtPath<MinionDatabaseSO>(dbPath);
            if (db == null) return;
            db.AutoPopulateDatabase();
            EditorUtility.SetDirty(db);
        }

        private static void WirePlayerPrefab()
        {
            if (!File.Exists(PLAYER_PREFAB_PATH)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB_PATH);
            try
            {
                var ctrl = root.GetComponent<HeroProgressionController>() ?? root.AddComponent<HeroProgressionController>();
                var db = AssetDatabase.LoadAssetAtPath<HeroDatabaseSO>(HERO_DB_PATH);
                var so = new SerializedObject(ctrl);
                so.FindProperty("_heroDatabase").objectReferenceValue = db;
                int enemyMask = LayerMask.GetMask("Enemy");
                if (enemyMask != 0) so.FindProperty("_enemyLayer").intValue = enemyMask;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PLAYER_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireGameCanvasPrefab()
        {
            if (!File.Exists(GAME_CANVAS_PREFAB_PATH)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(GAME_CANVAS_PREFAB_PATH);
            try
            {
                if (root.GetComponent<HeroStatusHUDUI>() == null)
                {
                    root.AddComponent<HeroStatusHUDUI>();
                }
                PrefabUtility.SaveAsPrefabAsset(root, GAME_CANVAS_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireUpgradeManagerPrefab(UpgradeDataSO[] newCards)
        {
            if (!File.Exists(UPGRADE_MGR_PREFAB_PATH)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(UPGRADE_MGR_PREFAB_PATH);
            try
            {
                if (root.TryGetComponent<UpgradeManager>(out var um))
                {
                    AddUpgradeCardsIfMissing(um, newCards);
                }
                PrefabUtility.SaveAsPrefabAsset(root, UPGRADE_MGR_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddUpgradeCardsIfMissing(UpgradeManager um, UpgradeDataSO[] newCards)
        {
            if (um == null || newCards == null) return;
            var so = new SerializedObject(um);
            var listProp = so.FindProperty("_availableUpgrades");
            if (listProp == null) return;

            var existing = new HashSet<UpgradeDataSO>();
            for (int i = 0; i < listProp.arraySize; i++)
            {
                var item = listProp.GetArrayElementAtIndex(i).objectReferenceValue as UpgradeDataSO;
                if (item != null) existing.Add(item);
            }

            foreach (var c in newCards)
            {
                if (c != null && !existing.Contains(c))
                {
                    int idx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(idx);
                    listProp.GetArrayElementAtIndex(idx).objectReferenceValue = c;
                    existing.Add(c);
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(um);
        }

        private static void UpdateScenes(UpgradeDataSO[] newCards)
        {
            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                // 1. Lobby.unity: Attach HeroSelectPanelUI onto primary Canvas
                if (File.Exists(LOBBY_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(LOBBY_SCENE_PATH, OpenSceneMode.Single);
                    var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
                    if (canvas != null && canvas.GetComponentInChildren<HeroSelectPanelUI>(true) == null)
                    {
                        var panel = canvas.gameObject.AddComponent<HeroSelectPanelUI>();
                        var so = new SerializedObject(panel);
                        so.FindProperty("_database").objectReferenceValue = AssetDatabase.LoadAssetAtPath<HeroDatabaseSO>(HERO_DB_PATH);
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }

                // 2. InGame.unity: Add new cards to UpgradeManager + HeroStatusHUDUI on GameCanvas
                if (File.Exists(INGAME_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(INGAME_SCENE_PATH, OpenSceneMode.Single);
                    var um = UnityEngine.Object.FindAnyObjectByType<UpgradeManager>(FindObjectsInactive.Include);
                    AddUpgradeCardsIfMissing(um, newCards);
                    var hud = UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
                    var canvas = hud != null ? hud.GetComponentInParent<Canvas>() : UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
                    if (canvas != null && canvas.GetComponent<HeroStatusHUDUI>() == null)
                    {
                        canvas.gameObject.AddComponent<HeroStatusHUDUI>();
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                // 3. CombatTestSandbox.unity: Refresh catalog + HeroStatusHUDUI
                if (File.Exists(SANDBOX_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(SANDBOX_SCENE_PATH, OpenSceneMode.Single);
                    var sandbox = UnityEngine.Object.FindAnyObjectByType<CombatTestSandboxController>(FindObjectsInactive.Include);
                    if (sandbox != null)
                    {
                        RefreshSandboxCatalog(sandbox);
                    }
                    var hud = UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
                    var canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
                    if (canvas != null && canvas.GetComponent<HeroStatusHUDUI>() == null)
                    {
                        canvas.gameObject.AddComponent<HeroStatusHUDUI>();
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }
        }

        private static void RefreshSandboxCatalog(CombatTestSandboxController sandbox)
        {
            var so = new SerializedObject(sandbox);
            AssignArray<WeaponDataSO>(so, "_weapons", WEAPON_SO_DIR);
            AssignArray<EnemyAttackSO>(so, "_sharedAttacks", ATTACK_SO_DIR);
            AssignArray<MinionDataSO>(so, "_minionDatas", MINION_SO_DIR);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sandbox);
        }

        private static void AssignArray<T>(SerializedObject so, string propName, string folder) where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            var prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = guids.Length;
            for (int i = 0; i < guids.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
            }
        }
    }
}
#endif
