using System;
using UnityEngine;

namespace Project_D.Core
{
    /// <summary>
    /// Plays a pooled sprite-strip VFX once (or for an overridden duration) and returns cleanly to PoolManager.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(SimpleSpriteStripAnimator))]
    public class SpriteVfxOneShot : MonoBehaviour
    {
        [SerializeField] private float _fallbackDuration = 0.5f;

        private SpriteRenderer _spriteRenderer;
        private SimpleSpriteStripAnimator _animator;
        private GameObject _prefabOrigin;
        private float _lifeRemaining;
        private float _impactRemaining;
        private Action _onImpact;
        private bool _active;

        /// <summary>
        /// Spawns and plays a VFX prefab via PoolManager (falling back to Instantiate if PoolManager is absent),
        /// optionally invoking onImpact after impactDelay seconds while the VFX is still active.
        /// </summary>
        public static SpriteVfxOneShot Spawn(
            GameObject prefab,
            Vector3 position,
            Quaternion rotation,
            float scale = 1f,
            bool flipX = false,
            float overrideDuration = -1f,
            Action onImpact = null,
            float impactDelay = 0f)
        {
            if (prefab == null) return null;

            GameObject go = PoolManager.Instance != null
                ? PoolManager.Instance.Get(prefab, position, rotation)
                : Instantiate(prefab, position, rotation);

            if (go == null) return null;

            if (go.TryGetComponent<SpriteVfxOneShot>(out var oneShot))
            {
                oneShot.Play(prefab, scale, flipX, overrideDuration, onImpact, impactDelay);
                return oneShot;
            }

            go.transform.localScale = new Vector3(scale, scale, 1f);
            onImpact?.Invoke();
            return null;
        }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<SimpleSpriteStripAnimator>();
        }

        private void OnDisable()
        {
            _active = false;
            _onImpact = null;
            _impactRemaining = 0f;
        }

        public void Play(
            GameObject prefabOrigin,
            float scale = 1f,
            bool flipX = false,
            float overrideDuration = -1f,
            Action onImpact = null,
            float impactDelay = 0f)
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_animator == null) _animator = GetComponent<SimpleSpriteStripAnimator>();

            _prefabOrigin = prefabOrigin;
            transform.localScale = new Vector3(scale, scale, 1f);
            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = flipX;
            }

            _animator.ResetPlayback();

            float animDur = _animator.TotalDuration;
            _lifeRemaining = overrideDuration > 0f
                ? overrideDuration
                : (animDur > 0.01f ? animDur : _fallbackDuration);
            _active = true;

            _onImpact = onImpact;
            _impactRemaining = Mathf.Max(0f, impactDelay);
            if (_onImpact != null && _impactRemaining <= 0.0001f)
            {
                var cb = _onImpact;
                _onImpact = null;
                cb.Invoke();
            }
        }

        private void Update()
        {
            if (!_active) return;

            float dt = Time.deltaTime;
            if (_onImpact != null)
            {
                _impactRemaining -= dt;
                if (_impactRemaining <= 0f)
                {
                    var cb = _onImpact;
                    _onImpact = null;
                    cb.Invoke();
                }
            }

            _lifeRemaining -= dt;
            if (_lifeRemaining <= 0f)
            {
                Despawn();
            }
        }

        public void Despawn()
        {
            if (!_active && !gameObject.activeSelf) return;
            _active = false;
            _onImpact = null;
            _impactRemaining = 0f;

            if (PoolManager.Instance != null && _prefabOrigin != null)
            {
                PoolManager.Instance.ReturnToPool(_prefabOrigin, gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
