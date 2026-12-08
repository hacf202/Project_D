#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Project_D.Meta;

namespace Project_D.EditorTools
{
    public static class MetaProgressionSelfTestEditor
    {
        private sealed class InMemoryMetaStorage : IMetaStorage
        {
            private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();
            private readonly Dictionary<string, string> _strings = new Dictionary<string, string>();

            public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out int v) ? v : defaultValue;
            public void SetInt(string key, int value) => _ints[key] = value;
            public string GetString(string key, string defaultValue) => _strings.TryGetValue(key, out string v) ? v : defaultValue;
            public void SetString(string key, string value) => _strings[key] = value;
            public void DeleteKey(string key) { _ints.Remove(key); _strings.Remove(key); }
            public void Save() { }
        }

        [MenuItem("Tools/Project_D/Run MetaProgression Unit Tests (4 Scenarios)")]
        public static void RunAllTests()
        {
            var storage = new InMemoryMetaStorage();
            var created = new List<ScriptableObject>();

            EquipmentDataSO MakeItem(string id, string name, EquipmentSlot slot, EquipmentRarity rarity, int price, int dmg, float hp, float spd, string req)
            {
                var item = ScriptableObject.CreateInstance<EquipmentDataSO>();
                item.Configure(id, name, "", slot, null, price, dmg, hp, spd, rarity, req);
                created.Add(item);
                return item;
            }

            var swC = MakeItem("equip_sword_common", "Kiếm Thép", EquipmentSlot.Weapon, EquipmentRarity.Common, 50, 5, 0f, 0f, "");
            var swR = MakeItem("equip_sword_rare", "Kiếm Lam Ngọc", EquipmentSlot.Weapon, EquipmentRarity.Rare, 100, 12, 0f, 0f, "equip_sword_common");
            var swE = MakeItem("equip_sword_epic", "Kiếm Tinh Thể", EquipmentSlot.Weapon, EquipmentRarity.Epic, 200, 25, 0f, 0f, "equip_sword_rare");
            var swL = MakeItem("equip_sword_legendary", "Kiếm Hoàng Kim", EquipmentSlot.Weapon, EquipmentRarity.Legendary, 500, 50, 0f, 0f, "equip_sword_epic");

            var arC = MakeItem("equip_armor_common", "Giáp Sắt", EquipmentSlot.Armor, EquipmentRarity.Common, 50, 0, 0.10f, 0f, "");
            var arR = MakeItem("equip_armor_rare", "Giáp Lam Ngọc", EquipmentSlot.Armor, EquipmentRarity.Rare, 100, 0, 0.25f, 0f, "equip_armor_common");
            var arE = MakeItem("equip_armor_epic", "Giáp Tinh Thể", EquipmentSlot.Armor, EquipmentRarity.Epic, 200, 0, 0.45f, 0f, "equip_armor_rare");
            var arL = MakeItem("equip_armor_legendary", "Giáp Hoàng Kim", EquipmentSlot.Armor, EquipmentRarity.Legendary, 500, 0, 0.80f, 0f, "equip_armor_epic");

            var btC = MakeItem("equip_boots_common", "Giày Chiến", EquipmentSlot.Boots, EquipmentRarity.Common, 50, 0, 0f, 0.15f, "");
            var btR = MakeItem("equip_boots_rare", "Giày Lam Ngọc", EquipmentSlot.Boots, EquipmentRarity.Rare, 100, 0, 0f, 0.25f, "equip_boots_common");
            var btE = MakeItem("equip_boots_epic", "Giày Tinh Thể", EquipmentSlot.Boots, EquipmentRarity.Epic, 200, 0, 0f, 0.40f, "equip_boots_rare");
            var btL = MakeItem("equip_boots_legendary", "Giày Hoàng Kim", EquipmentSlot.Boots, EquipmentRarity.Legendary, 500, 0, 0f, 0.60f, "equip_boots_epic");

            var db = ScriptableObject.CreateInstance<EquipmentDatabaseSO>();
            db.SetItems(new List<EquipmentDataSO> { swC, arC, btC, swR, arR, btR, swE, arE, btE, swL, arL, btL });
            created.Add(db);

            var testGo = new GameObject("[TempMetaTest]") { hideFlags = HideFlags.HideAndDontSave };
            var mgr = testGo.AddComponent<MetaProgressionManager>();

            try
            {
                mgr.InitializeForTests(db, storage);

                // Scenario 1: Sequential lock — having 1000G cannot buy Rare before owning Common
                mgr.AddGold(1000);
                Assert(!mgr.IsUnlockedForPurchase(swR), "Scenario 1: Rare sword must be locked before Common is owned");
                Assert(!mgr.TryBuyEquipment(swR), "Scenario 1: Buying locked Rare sword must fail");
                Assert(mgr.Gold == 1000 && !mgr.IsOwned(swR), "Scenario 1: Gold must remain 1000");

                // Scenario 2: Sequential progression Common (50) -> Rare (100) -> Epic (200) -> Legendary (500) = 850G
                Assert(mgr.TryBuyEquipment(swC), "Scenario 2: Buy Common sword (50G)");
                Assert(mgr.IsUnlockedForPurchase(swR) && mgr.TryBuyEquipment(swR), "Scenario 2: Buy Rare sword (100G)");
                Assert(mgr.IsUnlockedForPurchase(swE) && mgr.TryBuyEquipment(swE), "Scenario 2: Buy Epic sword (200G)");
                Assert(mgr.IsUnlockedForPurchase(swL) && mgr.TryBuyEquipment(swL), "Scenario 2: Buy Legendary sword (500G)");
                Assert(mgr.Gold == 150, $"Scenario 2: Expected 150G remaining, got {mgr.Gold}");
                Assert(!mgr.TryBuyEquipment(swL), "Scenario 2: Duplicate buy must fail");

                // Scenario 3: Buy full Armor & Boots chains and equip Legendary set -> +50 DMG, +80% HP, +60% Speed
                mgr.AddGold(2000); // 2150G
                Assert(mgr.TryBuyEquipment(arC) && mgr.TryBuyEquipment(arR) && mgr.TryBuyEquipment(arE) && mgr.TryBuyEquipment(arL), "Scenario 3: Buy Armor chain");
                Assert(mgr.TryBuyEquipment(btC) && mgr.TryBuyEquipment(btR) && mgr.TryBuyEquipment(btE) && mgr.TryBuyEquipment(btL), "Scenario 3: Buy Boots chain");
                Assert(mgr.Equip(swL) && mgr.Equip(arL) && mgr.Equip(btL), "Scenario 3: Equip full Legendary set");
                Assert(mgr.GetTotalDamageBonus() == 50, $"Scenario 3: Expected +50 DMG, got {mgr.GetTotalDamageBonus()}");
                Assert(Mathf.Approximately(mgr.GetTotalMaxHealthPercent(), 0.80f), "Scenario 3: Expected +80% HP");
                Assert(Mathf.Approximately(mgr.GetTotalMoveSpeedPercent(), 0.60f), "Scenario 3: Expected +60% Speed");

                // Scenario 4: Switch to Rare armor, reload from mock storage, check persistence & Legendary-first sorting
                Assert(mgr.Equip(arR), "Scenario 4: Switch equipped armor to Rare");
                mgr.LoadState();
                Assert(mgr.Gold == 450, $"Scenario 4: Expected persisted gold 450, got {mgr.Gold}");
                Assert(Mathf.Approximately(mgr.GetTotalMaxHealthPercent(), 0.25f), "Scenario 4: Reloaded armor should be +25% HP");
                var ownedSorted = mgr.GetOwnedItems();
                Assert(ownedSorted.Count == 12 && ownedSorted[0].Rarity == EquipmentRarity.Legendary && ownedSorted[ownedSorted.Count - 1].Rarity == EquipmentRarity.Common,
                    "Scenario 4: Owned list must be sorted Legendary -> Common");

                Debug.Log("<color=green><b>[META 4-TIER TESTS PASSED]</b></color> 4 / 4 kịch bản (luật tuần tự, giá 50/100/200/500G, chỉ số bậc Vàng, persistence) đều PASS!");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testGo);
                for (int i = 0; i < created.Count; i++)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[META TEST FAILED] {message}");
        }
    }
}
#endif
