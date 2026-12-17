using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Core;

namespace Project_D.Combat
{
    public class Projectile : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float _speed = 12f;
        [SerializeField] private float _lifeTime = 2f;

        [Header("Visual Effects")]
        [SerializeField] private GameObject _impactVfxPrefab;

        private GameObject _prefabOrigin;
        private SimpleSpriteStripAnimator _stripAnimator;
        private float _currentLifeTime;
        private int _damage = 10;
        private float _knockbackForce = 0f;
        private UnitAbilityController _ownerAbilities;
        private bool _isDespawned = false;

        public int Damage => _damage;
        public float KnockbackForce => _knockbackForce;

        // Khởi tạo đạn với sát thương và lực đẩy lùi (tùy chọn) do Vũ khí (WeaponDataSO) truyền vào
        public void Initialize(GameObject prefabOrigin, int damage, float knockbackForce = 0f, UnitAbilityController ownerAbilities = null)
        {
            _prefabOrigin = prefabOrigin;
            _damage = damage;
            _knockbackForce = knockbackForce;
            _ownerAbilities = ownerAbilities;
            _isDespawned = false;
        }

        private void Awake()
        {
            _stripAnimator = GetComponent<SimpleSpriteStripAnimator>();
        }

        private void OnEnable()
        {
            _currentLifeTime = 0f;
            _isDespawned = false;
            if (_stripAnimator != null) _stripAnimator.ResetPlayback();
        }

        private void Update()
        {
            if (_isDespawned) return;

            // Đạn tự động bay thẳng theo hướng mũi nhọn (trục X - Vector3.right)
            transform.Translate(Vector3.right * (_speed * Time.deltaTime));

            _currentLifeTime += Time.deltaTime;
            if (_currentLifeTime >= _lifeTime)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Chặn đứng va chạm trùng trong cùng một physics frame (ví dụ: quái vật có Dual Colliders)
            if (_isDespawned) return;

            if (other.CompareTag("Enemy"))
            {
                _isDespawned = true;

                // Nếu quái có EnemyController thì trừ máu quái và truyền thêm hướng bay + lực giật lùi
                if (other.TryGetComponent<Project_D.Enemies.EnemyController>(out var enemy))
                {
                    int finalDmg = _ownerAbilities != null ? _ownerAbilities.ModifyOutgoingDamage(_damage, out _) : _damage;
                    GameObject attackerGo = _ownerAbilities != null ? _ownerAbilities.gameObject : null;
                    enemy.TakeDamage(finalDmg, transform.right, _knockbackForce, attackerGo, isReactiveDamage: false);
                    if (_ownerAbilities != null)
                    {
                        _ownerAbilities.NotifyDealtDamage(enemy.gameObject, enemy.transform.position, finalDmg, isReactiveDamage: false);
                        if (enemy.IsDead) _ownerAbilities.NotifyKilledEnemy(enemy.gameObject);
                    }
                }

                SpriteVfxOneShot.Spawn(_impactVfxPrefab, transform.position, Quaternion.identity, 0.65f);
                Despawn();
            }
        }

        private void Despawn()
        {
            _isDespawned = true;

            if (PoolManager.Instance != null && _prefabOrigin != null)
            {
                PoolManager.Instance.ReturnToPool(_prefabOrigin, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
