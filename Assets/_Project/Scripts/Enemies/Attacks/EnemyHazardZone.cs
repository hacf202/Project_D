using UnityEngine;
using Project_D.Core;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Vùng phép mặt đất tồn tại theo thời gian (ví dụ: mưa độc, vùng lửa thiêu đốt).
    /// Tự vẽ viền + vòng phủ bằng LineRenderer, tái sử dụng qua PoolManager hoặc tự hủy sạch sẽ.
    /// </summary>
    public class EnemyHazardZone : MonoBehaviour
    {
        private const int CIRCLE_SEGMENTS = 32;
        private static Material _sharedLineMat;

        private LineRenderer _borderRing;
        private LineRenderer _innerPulseRing;
        private SpriteRenderer _zoneSpriteRenderer;
        private SimpleSpriteStripAnimator _zoneAnimator;
        private Vector3 _baseSpriteScale = Vector3.one;

        private GameObject _prefabOrigin;
        private float _radius = 2f;
        private int _damagePerTick = 5;
        private float _remainingDuration;
        private float _tickInterval = 0.5f;
        private float _tickTimer;
        private Color _zoneColor = new Color(0.4f, 0.9f, 0.25f, 1f);
        private CombatEffectConfig[] _effects;
        private CombatFaction _targetFaction = CombatFaction.PlayerAlly;
        private bool _isActive;

        private static Material GetLineMaterial()
        {
            if (_sharedLineMat == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ??
                                Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null) _sharedLineMat = new Material(shader);
            }
            return _sharedLineMat;
        }

        private void Awake()
        {
            _borderRing = CreateRing("Hazard_Border", -5);
            _innerPulseRing = CreateRing("Hazard_InnerPulse", -5);
            _zoneSpriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();
            _zoneAnimator = GetComponent<SimpleSpriteStripAnimator>() ?? GetComponentInChildren<SimpleSpriteStripAnimator>();
            if (_zoneSpriteRenderer != null)
            {
                _baseSpriteScale = _zoneSpriteRenderer.transform.localScale;
            }
        }

        private LineRenderer CreateRing(string childName, int sortingOrder)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = sortingOrder;
            lr.positionCount = CIRCLE_SEGMENTS;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = GetLineMaterial();
            return lr;
        }

        public void Initialize(GameObject prefabOrigin, Vector3 position, float radius, int damagePerTick,
            float duration, float tickInterval, Color zoneColor, CombatEffectConfig[] effects,
            CombatFaction targetFaction = CombatFaction.PlayerAlly)
        {
            _prefabOrigin = prefabOrigin;
            transform.position = position;
            _radius = Mathf.Max(0.4f, radius);
            _damagePerTick = Mathf.Max(1, damagePerTick);
            _remainingDuration = Mathf.Max(0.1f, duration);
            _tickInterval = Mathf.Max(0.15f, tickInterval);
            _tickTimer = 0f; // Gây tick đầu tiên ngay khi vùng phép giáng xuống
            _zoneColor = zoneColor;
            _effects = effects;
            _targetFaction = targetFaction;
            _isActive = true;

            if (_zoneAnimator != null)
            {
                _zoneAnimator.ResetPlayback();
            }
            if (_zoneSpriteRenderer != null)
            {
                // Pool sprite has exact centered circle outer radius = 19px @ PPU=16 -> 1.1875m at scale=1
                float s = _radius / 1.1875f;
                _zoneSpriteRenderer.transform.localScale = new Vector3(_baseSpriteScale.x * s, _baseSpriteScale.y * s, 1f);
                if (_borderRing != null) _borderRing.enabled = false;
                if (_innerPulseRing != null) _innerPulseRing.enabled = false;
            }

            DrawVisual(1f);
        }

        private void OnDisable()
        {
            _isActive = false;
        }

        private void Update()
        {
            if (!_isActive) return;

            float dt = Time.deltaTime;
            _remainingDuration -= dt;
            _tickTimer -= dt;

            if (_tickTimer <= 0f)
            {
                _tickTimer += _tickInterval;
                CombatStatusUtility.DealAoEDamage(transform.position, _radius, _damagePerTick, _effects, targetFaction: _targetFaction);
            }

            float fadeAlpha = Mathf.Clamp01(_remainingDuration / 0.35f);
            DrawVisual(fadeAlpha);

            if (_remainingDuration <= 0f)
            {
                Despawn();
            }
        }

        private void DrawVisual(float alphaMult)
        {
            if (_zoneSpriteRenderer != null)
            {
                Color c = _zoneSpriteRenderer.color;
                _zoneSpriteRenderer.color = new Color(c.r, c.g, c.b, alphaMult * 0.85f);
                return;
            }

            if (_borderRing == null || _innerPulseRing == null) return;
            _borderRing.enabled = true;
            _innerPulseRing.enabled = true;

            float pulse = 0.72f + 0.22f * Mathf.Sin(Time.time * 6f);
            Color outerCol = new Color(_zoneColor.r, _zoneColor.g, _zoneColor.b, 0.9f * alphaMult);
            Color innerCol = new Color(_zoneColor.r, _zoneColor.g, _zoneColor.b, 0.45f * alphaMult);

            _borderRing.startWidth = 0.08f;
            _borderRing.endWidth = 0.08f;
            _borderRing.startColor = outerCol;
            _borderRing.endColor = outerCol;

            _innerPulseRing.startWidth = 0.14f;
            _innerPulseRing.endWidth = 0.14f;
            _innerPulseRing.startColor = innerCol;
            _innerPulseRing.endColor = innerCol;

            Vector3 center = transform.position;
            float innerRadius = _radius * pulse;
            float step = Mathf.PI * 2f / CIRCLE_SEGMENTS;

            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
            {
                float a = i * step;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                _borderRing.SetPosition(i, new Vector3(center.x + cos * _radius, center.y + sin * _radius, -0.03f));
                _innerPulseRing.SetPosition(i, new Vector3(center.x + cos * innerRadius, center.y + sin * innerRadius, -0.03f));
            }
        }

        private void Despawn()
        {
            _isActive = false;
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
