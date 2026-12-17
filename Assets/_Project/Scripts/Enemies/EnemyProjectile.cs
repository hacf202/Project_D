using UnityEngine;
using Project_D.Core;
using Project_D.Player;
using Project_D.Minions;
using Project_D.Dungeon.Room;
using Project_D.Combat.Abilities;
using Project_D.Enemies.Attacks;

namespace Project_D.Enemies
{
    public class EnemyProjectile : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float _speed = 5f;
        [SerializeField] private float _lifeTime = 4.0f;

        [Header("Visual Effects")]
        [SerializeField] private GameObject _impactVfxPrefab;

        private GameObject _prefabOrigin;
        private SpriteRenderer _spriteRenderer;
        private SimpleSpriteStripAnimator _stripAnimator;
        private float _currentLifeTime;
        private int _damage = 8;
        private CombatEffectConfig[] _effects;
        private CombatFaction _targetFaction = CombatFaction.PlayerAlly;
        private UnitAbilityController _casterAbilities;
        private bool _isDespawned;

        public int Damage => _damage;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _stripAnimator = GetComponent<SimpleSpriteStripAnimator>();
            if (_spriteRenderer != null && _spriteRenderer.sortingOrder != 5)
            {
                // Đồng nhất layer với tường/nhân vật để Y-Sort quyết định trước-sau chính xác
                _spriteRenderer.sortingOrder = 5;
            }
        }

        public void Initialize(GameObject prefabOrigin, int damage, float speed = 5f,
            CombatEffectConfig[] effects = null, CombatFaction targetFaction = CombatFaction.PlayerAlly,
            UnitAbilityController casterAbilities = null)
        {
            _prefabOrigin = prefabOrigin;
            _damage = damage;
            if (speed > 0f) _speed = speed;
            _effects = effects;
            _targetFaction = targetFaction;
            _casterAbilities = casterAbilities;
            _isDespawned = false;
            _currentLifeTime = 0f;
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

            // Đạn tự động bay thẳng theo hướng mặt (Vector3.right theo trục xoay)
            transform.Translate(Vector3.right * (_speed * Time.deltaTime));

            // Hủy đạn nếu vượt ra ngoài ranh giới phòng
            if (RoomBoundaryValidator.TryGetRoomBounds(out Rect roomBounds) && !roomBounds.Contains(transform.position))
            {
                Despawn();
                return;
            }

            _currentLifeTime += Time.deltaTime;
            if (_currentLifeTime >= _lifeTime)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isDespawned) return;

            if (CombatStatusUtility.DealDamageToTarget(other.gameObject, transform.position, _damage, _effects, _targetFaction, _casterAbilities))
            {
                _isDespawned = true;
                SpawnImpactVfx();
                Despawn();
            }
            // Va chạm vào tường hoặc chướng ngại vật (hỗ trợ cả "Obstacle" và "Obstacle ")
            else if ((RoomBoundaryValidator.ObstacleMask.value & (1 << other.gameObject.layer)) != 0)
            {
                _isDespawned = true;
                SpawnImpactVfx();
                Despawn();
            }
        }

        private void SpawnImpactVfx()
        {
            SpriteVfxOneShot.Spawn(_impactVfxPrefab, transform.position, Quaternion.identity, 0.65f);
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
