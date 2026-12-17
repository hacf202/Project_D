#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Minions;
using Project_D.Player.Data;
using Project_D.Sandbox;
using Project_D.Upgrades;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Tạo sẵn bộ PassiveAbilitySO dùng chung (Stat/Berserk, Pulse, Thorns/Shield, OnHit Crit, OnKill/Death),
    /// gắn mẫu cho Tướng Chính, Lính, Quái, Thẻ nâng cấp và đồng bộ Sandbox.
    /// </summary>
    public static class AbilitySyncEditor
    {
        private const string ABILITY_DIR = "Assets/_Project/ScriptableObjects/Abilities";
        private const string UPGRADE_DIR = "Assets/_Project/ScriptableObjects/Upgrades";
        private const string HERO_RES_DIR = "Assets/_Project/Resources/Heroes";
        private const string MINION_DIR = "Assets/_Project/ScriptableObjects/Minions";
        private const string ENEMY_DIR = "Assets/_Project/ScriptableObjects/Enemies";
        private const string VFX_DIR = "Assets/_Project/Prefabs/VFX/EnemyAttacks";
        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string UPGRADE_MGR_PREFAB_PATH = "Assets/_Project/Prefabs/Core/UpgradeManager.prefab";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";

        [MenuItem("Project_D/Combat/Sync Shared Passive Abilities", false, 18)]
        public static void SyncFromMenu()
        {
            SyncAll(logSummary: true);
        }

        public static void SyncAll(bool logSummary)
        {
            EnsureDir(ABILITY_DIR);
            EnsureDir(UPGRADE_DIR);

            var vfxExplode = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_SuicideExplosion.prefab");
            var vfxNova = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_NovaBurst360_Muzzle.prefab");
            var vfxSlash = AssetDatabase.LoadAssetAtPath<GameObject>($"{VFX_DIR}/VFX_SkeletonSlash.prefab");

            // 1. Tạo 6 PassiveAbilitySO chuẩn dùng chung
            var critAbility = CreateOnHitAbility(
                $"{ABILITY_DIR}/Ability_CritPrecision.asset",
                "crit_precision", "Xạ Kích Chuẩn Xác",
                "25% tỷ lệ Chí Mạng (x1.75 sát thương) và mỗi đòn thứ 3 thiêu đốt mục tiêu.",
                0.25f, 1.75f, 3, 0f, 0f, null,
                new CombatEffectConfig(CombatEffectType.Burn, 8f, 2.0f, 0.5f));

            var vampAbility = CreateStatAbility(
                $"{ABILITY_DIR}/Ability_VampiricBerserk.asset",
                "vampiric_berserk", "Huyết Kiếm Cuồng Nộ",
                "Hút 10% sát thương thành máu, +2 HP/s; dưới 40% máu tăng +25% Tốc đánh & +20% DMG.",
                0, 0f, 0.05f, 0f, 0f, 1f, 0, 0.10f, 2f,
                0.40f, 0.20f, 0.25f, 0.10f);

            var frostAura = CreatePulseAbility(
                $"{ABILITY_DIR}/Ability_FrostArcaneAura.asset",
                "frost_arcane_aura", "Hàn Khí Cổ Ngữ",
                "Mỗi 2.5 giây tỏa vòng băng 3.2m gây sát thương và làm chậm 30% kẻ địch.",
                PeriodicPulseKind.DamageAndStatusEnemies, 2.5f, 3.2f, 8, 0.45f, 0f,
                vfxNova, 0.7f,
                new CombatEffectConfig(CombatEffectType.Slow, 0.30f, 2.0f));

            var guardianShield = CreateThornsShieldAbility(
                $"{ABILITY_DIR}/Ability_GuardianBarrier.asset",
                "guardian_barrier", "Khiên Gai Hộ Mệnh",
                "Tạo lá chắn 45 HP (+5% MaxHP) tự hồi mỗi 10s và phản 25% + 6 sát thương khi bị đánh.",
                45, 0.05f, 10f, 0.25f, 6, 0f, vfxSlash, 0.65f, null);

            var bloodlust = CreateKillDeathAbility(
                $"{ABILITY_DIR}/Ability_BloodlustHarvest.asset",
                "bloodlust_harvest", "Khát Máu Săn Mồi",
                "Hạ gục kẻ địch hồi 4% máu tối đa và cộng dồn +4% sát thương (tối đa 10 tầng).",
                10, 0.04f, 0.04f, 10,
                false, 0.35f, null,
                0f, 0, 0f, null, null);

            var secondWind = CreateKillDeathAbility(
                $"{ABILITY_DIR}/Ability_SecondWindAura.asset",
                "second_wind", "Bất Tử Tái Sinh",
                "Chặn đòn kết liễu 1 lần, hồi lại 40% máu và phát nổ đẩy lùi xung quanh.",
                0, 0f, 0f, 0,
                true, 0.40f, vfxNova,
                2.5f, 25, 1.0f, vfxExplode,
                new CombatEffectConfig(CombatEffectType.Knockback, 5.5f, 0.2f));

            var volatileDeath = CreateKillDeathAbility(
                $"{ABILITY_DIR}/Ability_VolatileDeath.asset",
                "volatile_death", "Tử Nổ Cảm Tử",
                "Khi bị hạ gục, phát nổ bán kính 2.1m gây sát thương thiêu đốt xung quanh.",
                0, 0f, 0f, 0,
                false, 0f, null,
                2.1f, 12, 1.15f, vfxExplode,
                new CombatEffectConfig(CombatEffectType.Burn, 6f, 2.0f, 0.5f));

            var teamHeal = CreatePulseAbility(
                $"{ABILITY_DIR}/Ability_AlliedHealPulse.asset",
                "allied_heal_pulse", "Nhịp Hồi Sinh Đội Hình",
                "Mỗi 4 giây hồi 8 + 4% máu tối đa cho bản thân và đồng minh xung quanh (3m).",
                PeriodicPulseKind.HealSelfAndAllies, 4.0f, 3.0f, 8, 0f, 0.04f,
                null, 0.7f, null);

            var quickstepHaste = CreateStatAbility(
                $"{ABILITY_DIR}/Ability_QuickstepHaste.asset",
                "quickstep_haste", "Thân Pháp Nhanh Nhẹn",
                "Tăng +12% Tốc độ di chuyển và +15% Tốc độ đánh.",
                0, 0f, 0f, 0.12f, 0.15f, 1f, 0, 0f, 0f,
                0f, 0f, 0f, 0f);

            var ironWillArmor = CreateStatAbility(
                $"{ABILITY_DIR}/Ability_IronWillArmor.asset",
                "iron_will_armor", "Thiết Giáp Kiên Cường",
                "Giảm 15% sát thương nhận vào, +5 Giáp phẳng và +10% Máu tối đa.",
                0, 0.10f, 0f, 0f, 0f, 0.85f, 5, 0f, 0f,
                0f, 0f, 0f, 0f);

            var arcaneSurge = CreateStatAbility(
                $"{ABILITY_DIR}/Ability_ArcaneSurge.asset",
                "arcane_surge", "Dòng Chảy Cổ Ngữ",
                "Tăng +15% Sát thương, +12% Tốc độ đánh và +2 HP/s hồi phục.",
                0, 0f, 0.15f, 0f, 0.12f, 1f, 0, 0f, 2f,
                0f, 0f, 0f, 0f);

            // 2. Gắn nội tại theo bậc: Tier 1 = 1, Tier 2 = 2, Tier 3 = 3, Tier 4 = 4
            AttachHeroAbilities($"{HERO_RES_DIR}/Hero_Witchhunter.asset",
                new PassiveAbilitySO[] { critAbility }, quickstepHaste, bloodlust, secondWind);
            AttachHeroAbilities($"{HERO_RES_DIR}/Hero_AzureSamurai.asset",
                new PassiveAbilitySO[] { vampAbility }, ironWillArmor, guardianShield, secondWind);
            AttachHeroAbilities($"{HERO_RES_DIR}/Hero_MageHero.asset",
                new PassiveAbilitySO[] { frostAura }, arcaneSurge, teamHeal, secondWind);

            // 3. Gắn nội tại theo bậc cho toàn bộ 4 dòng Lính (Tier 1 = 1, Tier 2 = 2, Tier 3 = 3) & Quái
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_warrior_T1.asset", new PassiveAbilitySO[] { ironWillArmor });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_warrior_T2.asset", new PassiveAbilitySO[] { ironWillArmor, guardianShield });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_warrior_T3.asset", new PassiveAbilitySO[] { ironWillArmor, guardianShield, bloodlust });

            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_archer_T1.asset", new PassiveAbilitySO[] { quickstepHaste });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_archer_T2.asset", new PassiveAbilitySO[] { quickstepHaste, critAbility });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_archer_T3.asset", new PassiveAbilitySO[] { quickstepHaste, critAbility, bloodlust });

            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_frost_mage_T1.asset", new PassiveAbilitySO[] { frostAura });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_frost_mage_T2.asset", new PassiveAbilitySO[] { frostAura, arcaneSurge });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_frost_mage_T3.asset", new PassiveAbilitySO[] { frostAura, arcaneSurge, teamHeal });

            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_catfolk_duelist_T1.asset", new PassiveAbilitySO[] { bloodlust });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_catfolk_duelist_T2.asset", new PassiveAbilitySO[] { bloodlust, quickstepHaste });
            AttachMinionAbilities($"{MINION_DIR}/Minion_minion_catfolk_duelist_T3.asset", new PassiveAbilitySO[] { bloodlust, quickstepHaste, critAbility });

            AttachEnemyAbilities($"{ENEMY_DIR}/Enemy_ShadowBomber.asset", new PassiveAbilitySO[] { volatileDeath });

            // 4. Tạo thẻ nâng cấp GrantAbility
            var cardBloodlust = CreateAbilityCard(
                $"{UPGRADE_DIR}/card_ability_bloodlust_player.asset",
                "ability_bloodlust_player", "Nội Tại: Khát Máu Săn Mồi",
                bloodlust.Description, false, bloodlust);
            var cardShield = CreateAbilityCard(
                $"{UPGRADE_DIR}/card_ability_guardian_shield.asset",
                "ability_guardian_shield", "Nội Tại: Khiên Gai Hộ Mệnh",
                guardianShield.Description, false, guardianShield);
            var cardTeamHeal = CreateAbilityCard(
                $"{UPGRADE_DIR}/card_ability_team_heal_minions.asset",
                "ability_team_heal_minions", "Đội Lính: Nhịp Hồi Sinh",
                "Toàn đội Lính Đồng Minh nhận nội tại: " + teamHeal.Description, true, teamHeal);

            // 5. Gắn UnitAbilityController trên Player.prefab & thêm thẻ vào UpgradeManager + Scenes
            WirePlayerPrefab();
            var cards = new[] { cardBloodlust, cardShield, cardTeamHeal };
            WireUpgradeManagerPrefab(cards);
            UpdateScenes(cards);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log("<color=green><b>[AbilitySync]</b></color> Đã đồng bộ 11 PassiveAbilitySO (T1=1, T2=2, T3=3, T4=4 nội tại cho 3 Tướng + 4 dòng Lính) và cập nhật Sandbox!");
            }
        }

        private static void EnsureDir(string assetDir)
        {
            string full = Path.GetFullPath(assetDir);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void SetCommonMeta(SerializedObject so, string id, string displayName, string desc, float cd)
        {
            so.FindProperty("_abilityId").stringValue = id;
            so.FindProperty("_displayName").stringValue = displayName;
            so.FindProperty("_description").stringValue = desc;
            so.FindProperty("_cooldown").floatValue = cd;
        }

        private static void SetEffectArray(SerializedProperty prop, CombatEffectConfig? eff)
        {
            if (prop == null) return;
            if (!eff.HasValue)
            {
                prop.arraySize = 0;
                return;
            }
            prop.arraySize = 1;
            var el = prop.GetArrayElementAtIndex(0);
            el.FindPropertyRelative("_type").enumValueIndex = (int)eff.Value.Type;
            el.FindPropertyRelative("_magnitude").floatValue = eff.Value.Magnitude;
            el.FindPropertyRelative("_duration").floatValue = eff.Value.Duration;
            el.FindPropertyRelative("_tickInterval").floatValue = eff.Value.TickInterval;
        }

        private static StatModifierAbilitySO CreateStatAbility(
            string path, string id, string name, string desc,
            int flatHp, float hpPct, float dmgPct, float spdPct, float atkSpdPct, float dmgTakenMult, int flatDr,
            float lifesteal, float regen, float berserkRatio, float berserkDmg, float berserkAtkSpd, float berserkMove)
        {
            var a = LoadOrCreate<StatModifierAbilitySO>(path);
            var so = new SerializedObject(a);
            SetCommonMeta(so, id, name, desc, 0f);
            so.FindProperty("_flatMaxHealthBonus").intValue = flatHp;
            so.FindProperty("_maxHealthAddPercent").floatValue = hpPct;
            so.FindProperty("_damageDealtAddPercent").floatValue = dmgPct;
            so.FindProperty("_moveSpeedAddPercent").floatValue = spdPct;
            so.FindProperty("_attackSpeedAddPercent").floatValue = atkSpdPct;
            so.FindProperty("_damageTakenMultiplier").floatValue = dmgTakenMult;
            so.FindProperty("_flatDamageReduction").intValue = flatDr;
            so.FindProperty("_lifestealFraction").floatValue = lifesteal;
            so.FindProperty("_healthRegenPerSecond").floatValue = regen;
            so.FindProperty("_activateBelowHealthRatio").floatValue = berserkRatio;
            so.FindProperty("_berserkDamageAddPercent").floatValue = berserkDmg;
            so.FindProperty("_berserkAttackSpeedAddPercent").floatValue = berserkAtkSpd;
            so.FindProperty("_berserkMoveSpeedAddPercent").floatValue = berserkMove;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        private static PeriodicPulseAbilitySO CreatePulseAbility(
            string path, string id, string name, string desc,
            PeriodicPulseKind kind, float interval, float radius, int flatAmt, float baseDmgMult, float maxHpPctHeal,
            GameObject vfx, float vfxScale, CombatEffectConfig? eff)
        {
            var a = LoadOrCreate<PeriodicPulseAbilitySO>(path);
            var so = new SerializedObject(a);
            SetCommonMeta(so, id, name, desc, 0f);
            so.FindProperty("_pulseKind").enumValueIndex = (int)kind;
            so.FindProperty("_interval").floatValue = interval;
            so.FindProperty("_radius").floatValue = radius;
            so.FindProperty("_flatAmount").intValue = flatAmt;
            so.FindProperty("_baseDamageMultiplier").floatValue = baseDmgMult;
            so.FindProperty("_targetMaxHpPercentHeal").floatValue = maxHpPctHeal;
            so.FindProperty("_pulseVfxPrefab").objectReferenceValue = vfx;
            so.FindProperty("_pulseVfxScale").floatValue = vfxScale;
            SetEffectArray(so.FindProperty("_effects"), eff);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        private static ThornsAndShieldAbilitySO CreateThornsShieldAbility(
            string path, string id, string name, string desc,
            int shieldAmt, float shieldPct, float refreshInt, float reflectPct, int flatReflect, float novaRad,
            GameObject vfx, float vfxScale, CombatEffectConfig? eff)
        {
            var a = LoadOrCreate<ThornsAndShieldAbilitySO>(path);
            var so = new SerializedObject(a);
            SetCommonMeta(so, id, name, desc, 0.25f);
            so.FindProperty("_shieldAmount").intValue = shieldAmt;
            so.FindProperty("_shieldMaxHpPercent").floatValue = shieldPct;
            so.FindProperty("_shieldRefreshInterval").floatValue = refreshInt;
            so.FindProperty("_reflectDamagePercent").floatValue = reflectPct;
            so.FindProperty("_flatReflectDamage").intValue = flatReflect;
            so.FindProperty("_retaliateNovaRadius").floatValue = novaRad;
            so.FindProperty("_retaliateVfxPrefab").objectReferenceValue = vfx;
            so.FindProperty("_retaliateVfxScale").floatValue = vfxScale;
            SetEffectArray(so.FindProperty("_retaliateEffects"), eff);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        private static OnHitStatusAbilitySO CreateOnHitAbility(
            string path, string id, string name, string desc,
            float critChance, float critMult, int everyN, float splashRad, float splashRatio, GameObject vfx, CombatEffectConfig? eff)
        {
            var a = LoadOrCreate<OnHitStatusAbilitySO>(path);
            var so = new SerializedObject(a);
            SetCommonMeta(so, id, name, desc, 0.1f);
            so.FindProperty("_critChance").floatValue = critChance;
            so.FindProperty("_critMultiplier").floatValue = critMult;
            so.FindProperty("_everyNthHit").intValue = everyN;
            so.FindProperty("_procSplashRadius").floatValue = splashRad;
            so.FindProperty("_procSplashDamageRatio").floatValue = splashRatio;
            so.FindProperty("_procVfxPrefab").objectReferenceValue = vfx;
            SetEffectArray(so.FindProperty("_onHitEffects"), eff);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        private static OnKillOrDeathAbilitySO CreateKillDeathAbility(
            string path, string id, string name, string desc,
            int flatHealKill, float pctHealKill, float stackDmgPerKill, int maxStacks,
            bool reviveOnce, float reviveHpPct, GameObject reviveVfx,
            float deathRad, int deathDmg, float deathMult, GameObject deathVfx, CombatEffectConfig? eff)
        {
            var a = LoadOrCreate<OnKillOrDeathAbilitySO>(path);
            var so = new SerializedObject(a);
            SetCommonMeta(so, id, name, desc, 0f);
            so.FindProperty("_flatHealOnKill").intValue = flatHealKill;
            so.FindProperty("_maxHpPercentHealOnKill").floatValue = pctHealKill;
            so.FindProperty("_damageStackPercentPerKill").floatValue = stackDmgPerKill;
            so.FindProperty("_maxKillStacks").intValue = maxStacks;
            so.FindProperty("_reviveOnce").boolValue = reviveOnce;
            so.FindProperty("_reviveHealthPercent").floatValue = reviveHpPct;
            so.FindProperty("_reviveVfxPrefab").objectReferenceValue = reviveVfx;
            so.FindProperty("_deathExplosionRadius").floatValue = deathRad;
            so.FindProperty("_deathExplosionDamage").intValue = deathDmg;
            so.FindProperty("_deathBaseDamageMultiplier").floatValue = deathMult;
            so.FindProperty("_deathExplosionVfxPrefab").objectReferenceValue = deathVfx;
            SetEffectArray(so.FindProperty("_deathEffects"), eff);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        private static void AttachHeroAbilities(string path, PassiveAbilitySO[] start, PassiveAbilitySO tier2Unlock, PassiveAbilitySO tier3Unlock, PassiveAbilitySO tier4Unlock)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(path);
            if (hero == null) return;
            var so = new SerializedObject(hero);
            var prop = so.FindProperty("_startingAbilities");
            if (prop != null)
            {
                prop.arraySize = start.Length;
                for (int i = 0; i < start.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = start[i];
            }
            var stagesProp = so.FindProperty("_evolutionStages");
            if (stagesProp != null)
            {
                for (int i = 0; i < stagesProp.arraySize; i++)
                {
                    var el = stagesProp.GetArrayElementAtIndex(i);
                    int t = el.FindPropertyRelative("TargetTier").intValue;
                    if (t == 2) el.FindPropertyRelative("UnlockPassiveAbility").objectReferenceValue = tier2Unlock;
                    else if (t == 3) el.FindPropertyRelative("UnlockPassiveAbility").objectReferenceValue = tier3Unlock;
                    else if (t == 4) el.FindPropertyRelative("UnlockPassiveAbility").objectReferenceValue = tier4Unlock;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hero);
        }

        private static void AttachMinionAbilities(string path, PassiveAbilitySO[] abilities)
        {
            var m = AssetDatabase.LoadAssetAtPath<MinionDataSO>(path);
            if (m == null) return;
            var so = new SerializedObject(m);
            var prop = so.FindProperty("_passiveAbilities");
            if (prop != null)
            {
                prop.arraySize = abilities.Length;
                for (int i = 0; i < abilities.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = abilities[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(m);
        }

        private static void AttachEnemyAbilities(string path, PassiveAbilitySO[] abilities)
        {
            var e = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path);
            if (e == null) return;
            var so = new SerializedObject(e);
            var prop = so.FindProperty("_passiveAbilities");
            if (prop != null)
            {
                prop.arraySize = abilities.Length;
                for (int i = 0; i < abilities.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = abilities[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(e);
        }

        private static UpgradeDataSO CreateAbilityCard(string path, string id, string title, string desc, bool toMinions, PassiveAbilitySO ability)
        {
            var card = LoadOrCreate<UpgradeDataSO>(path);
            var so = new SerializedObject(card);
            so.FindProperty("_upgradeId").stringValue = id;
            so.FindProperty("_title").stringValue = title;
            so.FindProperty("_description").stringValue = desc;
            var typeProp = so.FindProperty("_type");
            string[] names = typeProp.enumNames;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] == UpgradeType.GrantAbility.ToString())
                {
                    typeProp.enumValueIndex = i;
                    break;
                }
            }
            so.FindProperty("_abilityData").objectReferenceValue = ability;
            so.FindProperty("_grantAbilityToMinionsInstead").boolValue = toMinions;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            return card;
        }

        private static void WirePlayerPrefab()
        {
            if (!File.Exists(PLAYER_PREFAB_PATH)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB_PATH);
            try
            {
                if (root.GetComponent<UnitAbilityController>() == null)
                {
                    root.AddComponent<UnitAbilityController>();
                }
                PrefabUtility.SaveAsPrefabAsset(root, PLAYER_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireUpgradeManagerPrefab(UpgradeDataSO[] cards)
        {
            if (!File.Exists(UPGRADE_MGR_PREFAB_PATH)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(UPGRADE_MGR_PREFAB_PATH);
            try
            {
                if (root.TryGetComponent<UpgradeManager>(out var um)) AddCardsIfMissing(um, cards);
                PrefabUtility.SaveAsPrefabAsset(root, UPGRADE_MGR_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddCardsIfMissing(UpgradeManager um, UpgradeDataSO[] cards)
        {
            if (um == null || cards == null) return;
            var so = new SerializedObject(um);
            var prop = so.FindProperty("_availableUpgrades");
            if (prop == null) return;

            var existing = new HashSet<UpgradeDataSO>();
            for (int i = 0; i < prop.arraySize; i++)
            {
                var u = prop.GetArrayElementAtIndex(i).objectReferenceValue as UpgradeDataSO;
                if (u != null) existing.Add(u);
            }
            foreach (var c in cards)
            {
                if (c != null && !existing.Contains(c))
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = c;
                    existing.Add(c);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(um);
        }

        private static void UpdateScenes(UpgradeDataSO[] cards)
        {
            string prev = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                if (File.Exists(INGAME_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(INGAME_SCENE_PATH, OpenSceneMode.Single);
                    var um = UnityEngine.Object.FindAnyObjectByType<UpgradeManager>(FindObjectsInactive.Include);
                    AddCardsIfMissing(um, cards);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                if (File.Exists(SANDBOX_SCENE_PATH))
                {
                    var scene = EditorSceneManager.OpenScene(SANDBOX_SCENE_PATH, OpenSceneMode.Single);
                    var sandbox = UnityEngine.Object.FindAnyObjectByType<CombatTestSandboxController>(FindObjectsInactive.Include);
                    if (sandbox != null)
                    {
                        var so = new SerializedObject(sandbox);
                        var abProp = so.FindProperty("_passiveAbilities");
                        if (abProp != null)
                        {
                            string[] guids = AssetDatabase.FindAssets("t:PassiveAbilitySO", new[] { ABILITY_DIR });
                            abProp.arraySize = guids.Length;
                            for (int i = 0; i < guids.Length; i++)
                            {
                                abProp.GetArrayElementAtIndex(i).objectReferenceValue =
                                    AssetDatabase.LoadAssetAtPath<PassiveAbilitySO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                            }
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(sandbox);
                        }
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(prev) && File.Exists(prev))
                    EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);
            }
        }
    }
}
#endif
