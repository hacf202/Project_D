using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project_D.Meta
{
    public interface IMetaStorage
    {
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        string GetString(string key, string defaultValue);
        void SetString(string key, string value);
        void DeleteKey(string key);
        void Save();
    }

    public sealed class PlayerPrefsMetaStorage : IMetaStorage
    {
        public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(key, defaultValue);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void Save() => PlayerPrefs.Save();
    }

    [DefaultExecutionOrder(-900)]
    public class MetaProgressionManager : MonoBehaviour
    {
        public const string PREF_GOLD = "Meta_Gold";
        public const string PREF_OWNED = "Meta_OwnedEquipment";
        public const string PREF_EQUIP_PREFIX = "Meta_Equipped_";
        public const string PREF_SELECTED_HERO = "Meta_SelectedHeroId";
        public const string DEFAULT_HERO_ID = "witchhunter";
        public const string DEFAULT_DATABASE_RESOURCE_PATH = "Equipment/EquipmentDatabase";

        private static MetaProgressionManager _instance;
        private static bool _isApplicationQuitting = false;

        public static bool HasInstance => _instance != null && !_isApplicationQuitting;

        public static MetaProgressionManager Instance
        {
            get
            {
                if (_isApplicationQuitting) return null;

                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<MetaProgressionManager>(FindObjectsInactive.Include);
                    if (_instance == null && Application.isPlaying)
                    {
                        var go = new GameObject("[MetaProgressionManager]");
                        _instance = go.AddComponent<MetaProgressionManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        [Header("Database")]
        [SerializeField] private EquipmentDatabaseSO _database;

        [Header("Runtime State (Read Only)")]
        [SerializeField] private int _gold;
        [SerializeField] private string _selectedHeroId = DEFAULT_HERO_ID;

        private IMetaStorage _storage = new PlayerPrefsMetaStorage();
        private readonly HashSet<string> _ownedIds = new HashSet<string>();
        private readonly Dictionary<EquipmentSlot, string> _equippedIds = new Dictionary<EquipmentSlot, string>();
        private bool _isLoaded = false;

        public static event Action<int> OnGoldChanged;
        public static event Action OnInventoryChanged;
        public static event Action OnEquipmentChanged;
        public static event Action<string> OnSelectedHeroChanged;

        public int Gold => _gold;
        public string SelectedHeroId => string.IsNullOrEmpty(_selectedHeroId) ? DEFAULT_HERO_ID : _selectedHeroId;
        public EquipmentDatabaseSO Database => _database;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticFlags()
        {
            _isApplicationQuitting = false;
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            EnsureDatabaseLoaded();
            LoadState();
        }

        private void OnApplicationQuit()
        {
            _isApplicationQuitting = true;
            SaveState();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public void InitializeForTests(EquipmentDatabaseSO database, IMetaStorage storage)
        {
            _database = database;
            _storage = storage ?? new PlayerPrefsMetaStorage();
            _isLoaded = false;
            LoadState();
        }

        private void EnsureDatabaseLoaded()
        {
            if (_database == null)
            {
                _database = Resources.Load<EquipmentDatabaseSO>(DEFAULT_DATABASE_RESOURCE_PATH);
            }
        }

        public void LoadState()
        {
            EnsureDatabaseLoaded();

            _gold = Mathf.Max(0, _storage.GetInt(PREF_GOLD, 0));
            string savedHero = _storage.GetString(PREF_SELECTED_HERO, DEFAULT_HERO_ID);
            _selectedHeroId = string.IsNullOrEmpty(savedHero) ? DEFAULT_HERO_ID : savedHero.Trim().ToLowerInvariant();

            _ownedIds.Clear();
            string ownedRaw = _storage.GetString(PREF_OWNED, string.Empty);
            if (!string.IsNullOrEmpty(ownedRaw))
            {
                string[] parts = ownedRaw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = MigrateLegacyItemId(parts[i].Trim());
                    if (!string.IsNullOrEmpty(id))
                    {
                        _ownedIds.Add(id);
                    }
                }
            }

            _equippedIds.Clear();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                string equippedId = MigrateLegacyItemId(_storage.GetString(PREF_EQUIP_PREFIX + slot, string.Empty));
                if (!string.IsNullOrEmpty(equippedId) && _ownedIds.Contains(equippedId))
                {
                    _equippedIds[slot] = equippedId;
                }
            }

            _isLoaded = true;
        }

        private static string MigrateLegacyItemId(string id)
        {
            if (id == "equip_sword") return "equip_sword_common";
            if (id == "equip_armor") return "equip_armor_common";
            if (id == "equip_boots") return "equip_boots_common";
            return id;
        }

        public void SaveState()
        {
            if (!_isLoaded) return;

            _storage.SetInt(PREF_GOLD, _gold);
            _storage.SetString(PREF_SELECTED_HERO, SelectedHeroId);
            _storage.SetString(PREF_OWNED, string.Join(",", _ownedIds));

            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                string key = PREF_EQUIP_PREFIX + slot;
                if (_equippedIds.TryGetValue(slot, out string itemId) && !string.IsNullOrEmpty(itemId))
                {
                    _storage.SetString(key, itemId);
                }
                else
                {
                    _storage.DeleteKey(key);
                }
            }

            _storage.Save();
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;

            _gold += amount;
            SaveState();
            Debug.Log($"<color=yellow>[GOLD +{amount}]</color> Tổng Gold hiện có: {_gold}");
            OnGoldChanged?.Invoke(_gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) return false;
            if (amount == 0) return true;
            if (_gold < amount) return false;

            _gold -= amount;
            SaveState();
            Debug.Log($"<color=orange>[GOLD -{amount}]</color> Còn lại: {_gold}");
            OnGoldChanged?.Invoke(_gold);
            return true;
        }

        public void SelectHero(string heroId)
        {
            string normalized = string.IsNullOrEmpty(heroId) ? DEFAULT_HERO_ID : heroId.Trim().ToLowerInvariant();
            if (_selectedHeroId == normalized) return;

            _selectedHeroId = normalized;
            SaveState();
            Debug.Log($"<color=cyan>[HERO SELECT]</color> Đã chọn Tướng Chính: {_selectedHeroId}");
            OnSelectedHeroChanged?.Invoke(_selectedHeroId);
        }

        public bool IsOwned(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _ownedIds.Contains(itemId);
        }

        public bool IsOwned(EquipmentDataSO item)
        {
            return item != null && IsOwned(item.ItemId);
        }

        public bool IsEquipped(EquipmentDataSO item)
        {
            if (item == null) return false;
            return _equippedIds.TryGetValue(item.Slot, out string equippedId) && equippedId == item.ItemId;
        }

        public EquipmentDataSO GetEquipped(EquipmentSlot slot)
        {
            EnsureDatabaseLoaded();
            if (_database == null) return null;

            if (_equippedIds.TryGetValue(slot, out string itemId))
            {
                return _database.GetById(itemId);
            }
            return null;
        }

        public List<EquipmentDataSO> GetOwnedItems()
        {
            EnsureDatabaseLoaded();
            var result = new List<EquipmentDataSO>();
            if (_database == null) return result;

            var all = _database.Items;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && _ownedIds.Contains(all[i].ItemId))
                {
                    result.Add(all[i]);
                }
            }

            // Sắp xếp bậc cao nhất lên đầu (Legendary -> Epic -> Rare -> Common), sau đó theo Slot
            result.Sort((a, b) =>
            {
                int rarityCmp = ((int)b.Rarity).CompareTo((int)a.Rarity);
                if (rarityCmp != 0) return rarityCmp;
                return ((int)a.Slot).CompareTo((int)b.Slot);
            });

            return result;
        }

        public List<EquipmentDataSO> GetItemsByRarity(EquipmentRarity rarity)
        {
            EnsureDatabaseLoaded();
            var result = new List<EquipmentDataSO>();
            if (_database == null) return result;

            var all = _database.Items;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].Rarity == rarity)
                {
                    result.Add(all[i]);
                }
            }

            result.Sort((a, b) => ((int)a.Slot).CompareTo((int)b.Slot));
            return result;
        }

        public bool IsUnlockedForPurchase(EquipmentDataSO item)
        {
            if (item == null) return false;
            if (string.IsNullOrEmpty(item.RequiredPreviousItemId)) return true;
            return IsOwned(item.RequiredPreviousItemId);
        }

        public EquipmentDataSO GetRequiredItem(EquipmentDataSO item)
        {
            EnsureDatabaseLoaded();
            if (item == null || string.IsNullOrEmpty(item.RequiredPreviousItemId) || _database == null)
            {
                return null;
            }
            return _database.GetById(item.RequiredPreviousItemId);
        }

        public bool TryBuyEquipment(EquipmentDataSO item)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId)) return false;
            if (IsOwned(item.ItemId)) return false;
            if (!IsUnlockedForPurchase(item)) return false;
            if (!TrySpendGold(item.PriceGold)) return false;

            _ownedIds.Add(item.ItemId);
            SaveState();

            Debug.Log($"<color=green>[SHOP]</color> Đã mua trang bị: {item.DisplayName} [{EquipmentRarityHelper.GetDisplayName(item.Rarity)}] (-{item.PriceGold} Gold)");
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool Equip(EquipmentDataSO item)
        {
            if (item == null || !IsOwned(item.ItemId)) return false;
            if (IsEquipped(item)) return true;

            _equippedIds[item.Slot] = item.ItemId;
            SaveState();

            Debug.Log($"<color=cyan>[EQUIP]</color> Đã mặc: {item.DisplayName} ({item.Slot})");
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            if (!_equippedIds.ContainsKey(slot)) return false;

            _equippedIds.Remove(slot);
            SaveState();

            Debug.Log($"<color=cyan>[UNEQUIP]</color> Đã tháo ô: {slot}");
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public int GetTotalDamageBonus()
        {
            int total = 0;
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                var item = GetEquipped(slot);
                if (item != null) total += item.FlatDamageBonus;
            }
            return total;
        }

        public float GetTotalMaxHealthPercent()
        {
            float total = 0f;
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                var item = GetEquipped(slot);
                if (item != null) total += item.MaxHealthPercentBonus;
            }
            return total;
        }

        public float GetTotalMoveSpeedPercent()
        {
            float total = 0f;
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                var item = GetEquipped(slot);
                if (item != null) total += item.MoveSpeedPercentBonus;
            }
            return total;
        }

        [ContextMenu("Debug: +100 Gold")]
        public void DebugAdd100Gold()
        {
            AddGold(100);
        }

        [ContextMenu("Debug: Reset Meta Data")]
        public void DebugResetMetaData()
        {
            _gold = 0;
            _ownedIds.Clear();
            _equippedIds.Clear();
            SaveState();
            OnGoldChanged?.Invoke(_gold);
            OnInventoryChanged?.Invoke();
            OnEquipmentChanged?.Invoke();
            Debug.Log("<color=yellow>[META RESET]</color> Đã xóa toàn bộ Gold và Trang bị.");
        }
    }
}
