using System.Collections.Generic;
using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Enemies.Attacks;

namespace Project_D.Enemies
{
    public enum EnemyClassification
    {
        Normal = 0,
        Elite = 1,
        MiniBoss = 2,
        Boss = 3
    }

    /// <summary>
    /// Dữ liệu thân quái (Chỉ số cơ bản + danh sách đòn tấn công OOP gắn rời từ EnemyAttackSO).
    /// </summary>
    [CreateAssetMenu(fileName = "New_Enemy_Data", menuName = "Project_D/Enemies/Enemy Data")]
    public class EnemyDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _enemyName = "New Enemy";
        [SerializeField] private EnemyClassification _classification = EnemyClassification.Normal;
        [SerializeField] private GameObject _prefab;

        [Header("Base Stats")]
        [SerializeField] private int _maxHealth = 40;
        [SerializeField] private float _moveSpeed = 3f;
        [Range(0f, 1f)]
        [Tooltip("Khả năng kháng đẩy lùi (0 = bị đẩy bình thường, 1 = miễn nhiễm hoàn toàn).")]
        [SerializeField] private float _knockbackResistance = 0f;
        [SerializeField] private int _expReward = 15;
        [SerializeField] private int _soulReward = 2;

        [Header("Contact & Spawn Grace")]
        [Tooltip("Cho phép quái gây sát thương trực tiếp khi chạm thân (nên tắt nếu quái chỉ dùng đòn đánh có cảnh báo).")]
        [SerializeField] private bool _hasContactDamage = true;
        [SerializeField] private int _contactDamage = 5;
        [Tooltip("Khoảng thời gian tối thiểu giữa 2 lần gây sát thương chạm thân (giây).")]
        [SerializeField] private float _attackInterval = 1.0f;
        [Tooltip("Thời gian miễn gây sát thương ngay sau khi vừa spawn để tránh đánh úp người chơi (giây).")]
        [SerializeField] private float _spawnAttackGrace = 0.45f;

        [Header("Modular Attacks (Gắn đòn tấn công OOP)")]
        [Tooltip("Danh sách các đòn tấn công quái có thể sử dụng (Chém, Phép rơi, Bắn đạn, Dậm đất, Triệu hồi...).")]
        [SerializeField] private EnemyAttackSO[] _attacks;
        [Tooltip("Cự ly giữ khoảng cách mong muốn khi có tầm nhìn thông thoáng (0 = luôn áp sát cận chiến).")]
        [SerializeField] private float _preferredKeepDistance = 0f;

        [Header("Shared Passive Abilities (Nội Tại Dùng Chung)")]
        [SerializeField] private PassiveAbilitySO[] _passiveAbilities;

        [Header("Loot Settings")]
        [SerializeField] private GameObject _expGemPrefab;

        public string EnemyName => _enemyName;
        public EnemyClassification Classification => _classification;
        public GameObject Prefab => _prefab;
        public int MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float KnockbackResistance => Mathf.Clamp01(_knockbackResistance);
        public int ExpReward => _expReward;
        public int SoulReward => _soulReward;

        public bool HasContactDamage => _hasContactDamage;
        public int ContactDamage => _contactDamage;
        public float AttackInterval => _attackInterval > 0f ? _attackInterval : 1.0f;
        public float SpawnAttackGrace => _spawnAttackGrace >= 0f ? _spawnAttackGrace : 0.45f;

        public IReadOnlyList<EnemyAttackSO> Attacks => _attacks;
        public IReadOnlyList<PassiveAbilitySO> PassiveAbilities => _passiveAbilities;
        public float PreferredKeepDistance => Mathf.Max(0f, _preferredKeepDistance);
        public GameObject ExpGemPrefab => _expGemPrefab;

        public bool IsBoss => _classification == EnemyClassification.Boss;
        public bool IsMiniBoss => _classification == EnemyClassification.MiniBoss;
        public bool IsBossOrMiniBoss => _classification == EnemyClassification.Boss || _classification == EnemyClassification.MiniBoss;

        public void ConfigureRuntime(
            string enemyName,
            EnemyClassification classification,
            GameObject prefab,
            int maxHealth,
            float moveSpeed,
            float keepDistance,
            EnemyAttackSO[] attacks,
            bool hasContactDamage = false,
            int contactDamage = 5)
        {
            _enemyName = enemyName;
            _classification = classification;
            _prefab = prefab;
            _maxHealth = Mathf.Max(1, maxHealth);
            _moveSpeed = Mathf.Max(0f, moveSpeed);
            _preferredKeepDistance = Mathf.Max(0f, keepDistance);
            _attacks = attacks;
            _hasContactDamage = hasContactDamage;
            _contactDamage = contactDamage;
            _spawnAttackGrace = 0.25f;
        }
    }
}
