using System.Collections.Generic;
using UnityEngine;
using Project_D.Dungeon.Room;

namespace Project_D.Enemies
{
    /// <summary>
    /// Hiển thị cảnh báo đòn đánh (Tia ngắm bắn xa hoặc Vòng tròn AoE) dưới chân quái/mục tiêu
    /// giúp người chơi đọc trước đòn và né tránh công bằng. Dùng lại LineRenderer, không sinh rác GC.
    /// </summary>
    public class EnemyTelegraphIndicator : MonoBehaviour
    {
        private const int CIRCLE_SEGMENTS = 32;
        private const int MAX_AIM_RAYS = 8;

        private static Material _sharedLineMaterial;
        private static Sprite _sharedDiskSprite;

        private readonly List<LineRenderer> _rayRenderers = new List<LineRenderer>(MAX_AIM_RAYS);
        private LineRenderer _outerCircle;
        private LineRenderer _innerFillCircle;
        private SpriteRenderer _dangerFillRenderer;
        private LineRenderer _coneOutline;
        private LineRenderer _coneCharge;

        private static Material GetLineMaterial()
        {
            if (_sharedLineMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null)
                {
                    _sharedLineMaterial = new Material(shader);
                }
            }
            return _sharedLineMaterial;
        }

        private LineRenderer CreateLineRenderer(string goName, int sortingOrder, bool loop)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = sortingOrder;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = GetLineMaterial();
            lr.enabled = false;
            return lr;
        }

        private void EnsureRayPool(int count)
        {
            while (_rayRenderers.Count < count && _rayRenderers.Count < MAX_AIM_RAYS)
            {
                _rayRenderers.Add(CreateLineRenderer($"AimRay_{_rayRenderers.Count}", -6, false));
            }
        }

        private static Sprite GetDangerDiskSprite()
        {
            if (_sharedDiskSprite != null) return _sharedDiskSprite;

            const int SIZE = 64;
            var tex = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false)
            {
                name = "RuntimeDangerZoneDisk",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            float half = (SIZE - 1) * 0.5f;
            float invHalf = 1f / half;
            var pixels = new Color32[SIZE * SIZE];

            for (int y = 0; y < SIZE; y++)
            {
                float dy = (y - half) * invHalf;
                for (int x = 0; x < SIZE; x++)
                {
                    float dx = (x - half) * invHalf;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1f)
                    {
                        pixels[y * SIZE + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    // Soft center -> stronger rim tint with crisp anti-aliased outer edge
                    float edgeFade = Mathf.Clamp01((1f - dist) * 16f);
                    float rimBoost = Mathf.Lerp(0.55f, 1.0f, dist * dist);
                    byte a = (byte)Mathf.RoundToInt(255f * edgeFade * rimBoost);
                    pixels[y * SIZE + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _sharedDiskSprite = Sprite.Create(tex, new Rect(0, 0, SIZE, SIZE), new Vector2(0.5f, 0.5f), SIZE);
            _sharedDiskSprite.hideFlags = HideFlags.HideAndDontSave;
            return _sharedDiskSprite;
        }

        private void EnsureCircleRenderers()
        {
            if (_outerCircle == null)
            {
                _outerCircle = CreateLineRenderer("AoE_OuterRing", -7, true);
                _outerCircle.positionCount = CIRCLE_SEGMENTS;
            }
            if (_innerFillCircle == null)
            {
                _innerFillCircle = CreateLineRenderer("AoE_ChargeRing", -7, true);
                _innerFillCircle.positionCount = CIRCLE_SEGMENTS;
            }
            if (_dangerFillRenderer == null)
            {
                var fillGO = new GameObject("AoE_DangerFill");
                fillGO.transform.SetParent(transform, false);
                _dangerFillRenderer = fillGO.AddComponent<SpriteRenderer>();
                _dangerFillRenderer.sprite = GetDangerDiskSprite();
                _dangerFillRenderer.sortingOrder = -8;
                _dangerFillRenderer.enabled = false;
            }
        }

        private void EnsureConeRenderers()
        {
            const int CONE_POINTS = 14; // origin + 12 arc points + origin
            if (_coneOutline == null)
            {
                _coneOutline = CreateLineRenderer("Cone_Outline", -7, true);
                _coneOutline.positionCount = CONE_POINTS;
            }
            if (_coneCharge == null)
            {
                _coneCharge = CreateLineRenderer("Cone_Charge", -7, true);
                _coneCharge.positionCount = CONE_POINTS;
            }
        }

        /// <summary>
        /// Vẽ một hoặc nhiều tia ngắm đỏ từ vị trí quái theo danh sách góc (độ), tự cắt tại mép tường.
        /// </summary>
        public void ShowAimRays(Vector3 origin, float[] anglesDeg, float maxLength, Color baseColor, float progress01)
        {
            if (anglesDeg == null || anglesDeg.Length == 0)
            {
                Hide();
                return;
            }

            HideCircles();
            HideCones();
            int rayCount = Mathf.Min(anglesDeg.Length, MAX_AIM_RAYS);
            EnsureRayPool(rayCount);

            float width = Mathf.Lerp(0.05f, 0.14f, progress01);
            float pulse = (progress01 > 0.7f && Mathf.FloorToInt(progress01 * 24f) % 2 == 0) ? 1f : 0.78f;
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Lerp(0.45f, 0.95f, progress01) * pulse);

            for (int i = 0; i < _rayRenderers.Count; i++)
            {
                var lr = _rayRenderers[i];
                if (i >= rayCount)
                {
                    lr.enabled = false;
                    continue;
                }

                float rad = anglesDeg[i] * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                float rayDist = maxLength;
                RaycastHit2D wallHit = Physics2D.Raycast(origin, dir, maxLength, RoomBoundaryValidator.ObstacleMask);
                if (wallHit.collider != null)
                {
                    rayDist = Mathf.Max(0.3f, wallHit.distance);
                }

                Vector3 startPos = new Vector3(origin.x, origin.y, -0.05f);
                Vector3 endPos = new Vector3(origin.x + dir.x * rayDist, origin.y + dir.y * rayDist, -0.05f);

                lr.enabled = true;
                lr.positionCount = 2;
                lr.startWidth = width;
                lr.endWidth = width * 0.6f;
                lr.startColor = c;
                lr.endColor = new Color(c.r, c.g, c.b, c.a * 0.45f);
                lr.SetPosition(0, startPos);
                lr.SetPosition(1, endPos);
            }
        }

        /// <summary>
        /// Vẽ vùng đỏ cảnh báo nhấp nháy khớp 1:1 với bán kính AoE thật, kèm vòng trong nở dần theo tiến độ ra đòn.
        /// </summary>
        public void ShowAoERing(Vector3 center, float radius, Color baseColor, float progress01)
        {
            HideRays();
            HideCones();
            EnsureCircleRenderers();

            float clampedProgress = Mathf.Clamp01(progress01);
            // Tần suất nhấp nháy tăng dần ở nửa cuối thời gian cảnh báo để người chơi kịp nhận biết và né
            float flashWave = 0.5f + 0.5f * Mathf.Sin(clampedProgress * Mathf.PI * 10f);
            float urgentFlash = clampedProgress > 0.55f ? (0.65f + 0.35f * flashWave) : (0.55f + 0.45f * flashWave);
            Color warnRed = Color.Lerp(new Color(1f, 0.14f, 0.12f, 1f), baseColor, 0.25f);

            float fillAlpha = Mathf.Lerp(0.18f, 0.42f, flashWave) * Mathf.Lerp(0.8f, 1.15f, clampedProgress);
            if (_dangerFillRenderer != null)
            {
                _dangerFillRenderer.enabled = true;
                _dangerFillRenderer.transform.position = new Vector3(center.x, center.y, -0.02f);
                float diameter = Mathf.Max(0.2f, radius * 2f);
                _dangerFillRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
                _dangerFillRenderer.color = new Color(warnRed.r, warnRed.g, warnRed.b, Mathf.Clamp(fillAlpha, 0.12f, 0.5f));
            }

            Color outerCol = new Color(warnRed.r, warnRed.g, warnRed.b, Mathf.Lerp(0.55f, 1.0f, urgentFlash));
            Color innerCol = new Color(1f, 0.38f, 0.2f, Mathf.Lerp(0.45f, 0.98f, clampedProgress));

            _outerCircle.enabled = true;
            _outerCircle.startWidth = Mathf.Lerp(0.07f, 0.11f, flashWave);
            _outerCircle.endWidth = _outerCircle.startWidth;
            _outerCircle.startColor = outerCol;
            _outerCircle.endColor = outerCol;

            _innerFillCircle.enabled = true;
            _innerFillCircle.startWidth = 0.12f;
            _innerFillCircle.endWidth = 0.12f;
            _innerFillCircle.startColor = innerCol;
            _innerFillCircle.endColor = innerCol;

            float innerRadius = Mathf.Max(0.08f, radius * clampedProgress);
            float step = Mathf.PI * 2f / CIRCLE_SEGMENTS;
            for (int i = 0; i < CIRCLE_SEGMENTS; i++)
            {
                float a = i * step;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                _outerCircle.SetPosition(i, new Vector3(center.x + cos * radius, center.y + sin * radius, -0.04f));
                _innerFillCircle.SetPosition(i, new Vector3(center.x + cos * innerRadius, center.y + sin * innerRadius, -0.04f));
            }
        }

        /// <summary>
        /// Vẽ vùng cảnh báo hình quạt chém cận chiến (Melee Arc) với khung ngoài cố định và quạt trong nở dần.
        /// </summary>
        public void ShowAimCone(Vector3 origin, float centerAngleDeg, float arcAngleDeg, float radius, Color baseColor, float progress01)
        {
            HideRays();
            HideCircles();
            EnsureConeRenderers();

            float clampedProgress = Mathf.Clamp01(progress01);
            Color outerCol = new Color(baseColor.r, baseColor.g, baseColor.b, 0.9f);
            Color innerCol = new Color(baseColor.r, baseColor.g * 0.65f, baseColor.b * 0.35f, Mathf.Lerp(0.35f, 0.95f, clampedProgress));

            _coneOutline.enabled = true;
            _coneOutline.startWidth = 0.08f;
            _coneOutline.endWidth = 0.08f;
            _coneOutline.startColor = outerCol;
            _coneOutline.endColor = outerCol;

            _coneCharge.enabled = true;
            _coneCharge.startWidth = 0.12f;
            _coneCharge.endWidth = 0.12f;
            _coneCharge.startColor = innerCol;
            _coneCharge.endColor = innerCol;

            float halfArc = Mathf.Clamp(arcAngleDeg * 0.5f, 5f, 175f);
            float startDeg = centerAngleDeg - halfArc;
            float endDeg = centerAngleDeg + halfArc;
            const int ARC_STEPS = 12;
            float innerRadius = Mathf.Max(0.15f, radius * clampedProgress);
            Vector3 anchoredOrigin = new Vector3(origin.x, origin.y, -0.04f);

            _coneOutline.SetPosition(0, anchoredOrigin);
            _coneCharge.SetPosition(0, anchoredOrigin);

            for (int i = 0; i <= ARC_STEPS; i++)
            {
                float t = (float)i / ARC_STEPS;
                float rad = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);
                _coneOutline.SetPosition(i + 1, new Vector3(origin.x + cos * radius, origin.y + sin * radius, -0.04f));
                _coneCharge.SetPosition(i + 1, new Vector3(origin.x + cos * innerRadius, origin.y + sin * innerRadius, -0.04f));
            }
        }

        public void Hide()
        {
            HideRays();
            HideCircles();
            HideCones();
        }

        private void HideRays()
        {
            for (int i = 0; i < _rayRenderers.Count; i++)
            {
                if (_rayRenderers[i] != null) _rayRenderers[i].enabled = false;
            }
        }

        private void HideCircles()
        {
            if (_outerCircle != null) _outerCircle.enabled = false;
            if (_innerFillCircle != null) _innerFillCircle.enabled = false;
            if (_dangerFillRenderer != null) _dangerFillRenderer.enabled = false;
        }

        private void HideCones()
        {
            if (_coneOutline != null) _coneOutline.enabled = false;
            if (_coneCharge != null) _coneCharge.enabled = false;
        }

        private void OnDisable()
        {
            Hide();
        }
    }
}
