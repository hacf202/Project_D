using System;
using UnityEngine;
using TMPro;
using Project_D.Core;
using Project_D.Dungeon.Run;
using Project_D.Player;

namespace Project_D.Dungeon.Room
{
    [RequireComponent(typeof(Collider2D))]
    public class RoomPortal : MonoBehaviour
    {
        [Header("Portal Visuals")]
        [SerializeField] private SpriteRenderer _portalRenderer;
        [SerializeField] private SpriteRenderer _mistTintRenderer;
        [SerializeField] private ParticleSystem _chargeParticles;
        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private TMP_Text _symbolText;
        [SerializeField] private TMP_Text _labelText;

        [Header("Portal Animation & Sparkles")]
        [SerializeField] private float _mistShimmerSpeed = 3f;
        [SerializeField] private float _idleSparkleRate = 4f;
        [SerializeField] private float _chargeMinSparkleRate = 16f;
        [SerializeField] private float _chargeMaxSparkleRate = 48f;

        [Header("Teleport Standstill Settings")]
        [Tooltip("Thời gian người chơi cần đứng yên liên tục trong cổng để kích hoạt dịch chuyển (giây, khuyến nghị 0.75s - 1.0s)")]
        [SerializeField, Range(0.5f, 2.0f)] private float _standstillDuration = 0.85f;
        [Tooltip("Vận tốc tối đa của Player để tính là đang 'đứng yên'")]
        [SerializeField] private float _velocityThreshold = 0.2f;
        [Tooltip("Hiển thị hướng dẫn và thanh tiến trình trên nhãn cổng")]
        [SerializeField] private bool _showProgressVisual = true;

        private RunNodeData _targetNode;
        private bool _isActivated = false;
        private Vector3 _initialScale;
        private Collider2D _col;
        private SimpleSpriteStripAnimator[] _stripAnimators;
        private SimpleSpriteStripAnimator _portalAnimator;
        private SimpleSpriteStripAnimator _mistAnimator;
        private Sprite[] _defaultPortalFrames;
        private Sprite[] _defaultMistFrames;
        private Color _themeColor = Color.cyan;
        private bool _hasSparkleModules;
        private ParticleSystem.EmissionModule _sparkleEmission;
        private ParticleSystem.MainModule _sparkleMain;
        private ParticleSystem.MinMaxGradient _idleSparkleGradient;
        private ParticleSystem.MinMaxGradient _chargeSparkleGradient;
        private float _lastAppliedRate = -1f;

        // Trạng thái người chơi đứng trong cổng
        private bool _isPlayerInside = false;
        private PlayerController _playerController;
        private Rigidbody2D _playerRb;
        private float _standstillTimer = 0f;
        private string _defaultTitle = "";
        private string _defaultLabelText = "";

        public RunNodeData TargetNode => _targetNode;
        public float StandstillDuration => _standstillDuration;
        public float CurrentStandstillTimer => _standstillTimer;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _col.isTrigger = true;
            _initialScale = transform.localScale;

            if (_portalRenderer == null)
            {
                _portalRenderer = GetComponent<SpriteRenderer>();
            }
            if (_mistTintRenderer == null)
            {
                var mistTr = transform.Find("MistOverlay");
                if (mistTr != null) _mistTintRenderer = mistTr.GetComponent<SpriteRenderer>();
            }
            if (_chargeParticles == null)
            {
                var sparkleTr = transform.Find("ChargeSparkles");
                if (sparkleTr != null) _chargeParticles = sparkleTr.GetComponent<ParticleSystem>();
            }
            if (_portalRenderer != null)
            {
                _portalRenderer.enabled = true;
            }
            if (_mistTintRenderer != null)
            {
                _mistTintRenderer.enabled = true;
            }
            _stripAnimators = GetComponentsInChildren<SimpleSpriteStripAnimator>(true);
            CacheDefaultAnimators();
            CacheSparkleModules();

            if (_symbolText == null || _labelText == null)
            {
                var texts = GetComponentsInChildren<TMP_Text>(true);
                foreach (var t in texts)
                {
                    if (t.name.IndexOf("Symbol", StringComparison.OrdinalIgnoreCase) >= 0 && _symbolText == null)
                        _symbolText = t;
                    else if (t.name.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0 && _labelText == null)
                        _labelText = t;
                }
            }
        }

        private void OnDisable()
        {
            ResetStandstill();
        }

        // Cấu hình Cổng theo dữ liệu của Node tầng kế tiếp
        public void SetupPortal(RunNodeData nodeData, PortalVisualConfigSO visualConfig = null)
        {
            _targetNode = nodeData;
            _isActivated = true;
            _standstillTimer = 0f;
            _isPlayerInside = false;
            gameObject.SetActive(true);

            if (_col != null) _col.enabled = true;
            if (_portalRenderer != null) _portalRenderer.enabled = true;
            if (_mistTintRenderer != null) _mistTintRenderer.enabled = true;

            if (_stripAnimators == null || _stripAnimators.Length == 0)
            {
                _stripAnimators = GetComponentsInChildren<SimpleSpriteStripAnimator>(true);
            }
            if (_stripAnimators != null)
            {
                for (int i = 0; i < _stripAnimators.Length; i++)
                {
                    if (_stripAnimators[i] != null) _stripAnimators[i].ResetPlayback();
                }
            }

            if (_targetNode == null) return;

            NodeVisualEntry visual = visualConfig != null ? visualConfig.GetVisualForType(_targetNode.NodeType) : null;
            ApplyGateStyle(visual);
            Color themeColor = visual != null ? visual.ThemeColor : _targetNode.NodeColor;
            _themeColor = themeColor;
            transform.localScale = _initialScale;

            // 1. Tô màu Cổng theo loại phòng (giữ nguyên màu đá gốc và chỉ nhuộm sương cổng)
            if (_mistTintRenderer != null)
            {
                if (_portalRenderer != null) _portalRenderer.color = Color.white;
                _mistTintRenderer.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.85f);
            }
            else if (_portalRenderer != null)
            {
                _portalRenderer.color = themeColor;
            }

            ConfigureSparkleVisuals(themeColor);

            // 2. Gán Icon riêng biệt hoặc Ký tự đại diện
            if (visual != null && visual.CustomIcon != null && _iconRenderer != null)
            {
                _iconRenderer.sprite = visual.CustomIcon;
                _iconRenderer.gameObject.SetActive(true);
                if (_symbolText != null) _symbolText.gameObject.SetActive(false);
            }
            else if (_symbolText != null)
            {
                _symbolText.text = visual != null ? visual.Symbol : "GATE";
                _symbolText.enableAutoSizing = true;
                _symbolText.fontSizeMin = 2f;
                _symbolText.fontSizeMax = 7f;
                _symbolText.gameObject.SetActive(true);
                if (_iconRenderer != null) _iconRenderer.gameObject.SetActive(false);
            }

            // 3. Hiển thị nhãn tên phòng và lưu text gốc
            string title = visual != null ? visual.Title : _targetNode.DisplayName;
            _defaultTitle = title;
            _defaultLabelText = $"Tầng {_targetNode.FloorNumber}\n{title}";

            if (_labelText != null)
            {
                _labelText.text = _defaultLabelText;
                _labelText.color = themeColor;
            }

            Debug.Log($"<color=cyan>[PORTAL OPEN]</color> Đã mở cổng sang: Tầng {_targetNode.FloorNumber} - {_targetNode.DisplayName}");
        }

        private void Update()
        {
            if (!_isActivated || _targetNode == null) return;

            bool isCharging = false;
            float progress = 0f;

            // 1. Xử lý cơ chế đứng yên trong cổng
            if (_isPlayerInside && _playerController != null)
            {
                if (!_playerController.gameObject.activeInHierarchy)
                {
                    ResetStandstill();
                    return;
                }

                // Tiêu chí đứng yên: Không có input di chuyển và vận tốc thực tế <= ngưỡng
                bool isMoving = _playerController.IsMoving;
                if (!isMoving && _playerRb != null)
                {
                    isMoving = _playerRb.linearVelocity.magnitude > _velocityThreshold;
                }

                if (!isMoving)
                {
                    // Người chơi đang đứng yên -> Tích lũy thời gian và tăng hạt lấp lánh
                    isCharging = true;
                    _standstillTimer += Time.deltaTime;
                    progress = Mathf.Clamp01(_standstillTimer / _standstillDuration);

                    if (_showProgressVisual && _labelText != null)
                    {
                        int totalBars = 6;
                        int filledBars = Mathf.RoundToInt(progress * totalBars);
                        string barVisual = new string('■', filledBars) + new string('□', totalBars - filledBars);
                        float remaining = Mathf.Max(0f, _standstillDuration - _standstillTimer);
                        _labelText.text = $"Tầng {_targetNode.FloorNumber} - {_defaultTitle}\n<color=#00FFAA>[{barVisual}] {remaining:0.0}s</color>";
                    }

                    if (_standstillTimer >= _standstillDuration)
                    {
                        EnterPortal();
                        return;
                    }
                }
                else
                {
                    // Người chơi đang di chuyển trong cổng -> Reset bộ đếm và nhắc nhở đứng yên
                    if (_standstillTimer > 0f)
                    {
                        _standstillTimer = 0f;
                    }

                    if (_showProgressVisual && _labelText != null)
                    {
                        _labelText.text = $"Tầng {_targetNode.FloorNumber} - {_defaultTitle}\n<color=#FFCC00>Đứng yên để qua tầng</color>";
                    }
                }
            }

            // 2. Giữ nguyên khung đá cố định (không co giật scale); chỉ lấp lánh sương & hạt particle
            UpdateMistAndSparkles(isCharging, progress);
        }

        private void CacheDefaultAnimators()
        {
            if (_portalAnimator == null)
            {
                _portalAnimator = _portalRenderer != null
                    ? _portalRenderer.GetComponent<SimpleSpriteStripAnimator>()
                    : GetComponent<SimpleSpriteStripAnimator>();
            }
            if (_mistAnimator == null && _mistTintRenderer != null)
            {
                _mistAnimator = _mistTintRenderer.GetComponent<SimpleSpriteStripAnimator>();
            }
            if (_defaultPortalFrames == null && _portalAnimator != null && _portalAnimator.Frames != null && _portalAnimator.Frames.Length > 0)
            {
                _defaultPortalFrames = _portalAnimator.Frames;
            }
            if (_defaultMistFrames == null && _mistAnimator != null && _mistAnimator.Frames != null && _mistAnimator.Frames.Length > 0)
            {
                _defaultMistFrames = _mistAnimator.Frames;
            }
        }

        private void ApplyGateStyle(NodeVisualEntry visual)
        {
            CacheDefaultAnimators();

            Sprite[] idleFrames = (visual != null && visual.GateIdleFrames != null && visual.GateIdleFrames.Length > 0)
                ? visual.GateIdleFrames
                : _defaultPortalFrames;
            if (_portalAnimator != null && idleFrames != null && idleFrames.Length > 0)
            {
                float fps = idleFrames == _defaultPortalFrames ? 5f : 6f;
                _portalAnimator.Configure(idleFrames, fps, true);
            }

            Sprite[] mistFrames = (visual != null && visual.GateMistFrames != null && visual.GateMistFrames.Length > 0)
                ? visual.GateMistFrames
                : _defaultMistFrames;
            if (_mistAnimator != null && mistFrames != null && mistFrames.Length > 0)
            {
                float fps = mistFrames == _defaultMistFrames ? 5f : 6f;
                _mistAnimator.Configure(mistFrames, fps, true);
            }
        }

        private void CacheSparkleModules()
        {
            if (_chargeParticles == null)
            {
                _hasSparkleModules = false;
                return;
            }
            _sparkleEmission = _chargeParticles.emission;
            _sparkleMain = _chargeParticles.main;
            _hasSparkleModules = true;
        }

        private void ConfigureSparkleVisuals(Color themeColor)
        {
            if (!_hasSparkleModules) CacheSparkleModules();
            if (!_hasSparkleModules) return;

            Color brightTint = Color.Lerp(themeColor, Color.white, 0.35f);
            Color warmSparkle = Color.Lerp(themeColor, new Color(1f, 0.96f, 0.78f, 1f), 0.65f);
            _idleSparkleGradient = new ParticleSystem.MinMaxGradient(brightTint, Color.white);
            _chargeSparkleGradient = new ParticleSystem.MinMaxGradient(warmSparkle, Color.white);

            _sparkleMain.startColor = _idleSparkleGradient;
            _sparkleMain.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            _sparkleEmission.rateOverTimeMultiplier = _idleSparkleRate;
            _lastAppliedRate = _idleSparkleRate;

            if (!_chargeParticles.isPlaying)
            {
                _chargeParticles.Play();
            }
        }

        private void UpdateMistAndSparkles(bool isCharging, float progress)
        {
            if (_mistTintRenderer != null)
            {
                float shimmer = Mathf.Sin(Time.time * _mistShimmerSpeed) * 0.04f;
                float alpha = isCharging ? Mathf.Lerp(0.86f, 1f, progress) : Mathf.Clamp01(0.85f + shimmer);
                _mistTintRenderer.color = new Color(_themeColor.r, _themeColor.g, _themeColor.b, alpha);
            }

            if (!_hasSparkleModules) return;

            float targetRate = isCharging
                ? Mathf.Lerp(_chargeMinSparkleRate, _chargeMaxSparkleRate, progress)
                : _idleSparkleRate;

            if (Mathf.Abs(targetRate - _lastAppliedRate) > 0.25f)
            {
                _sparkleEmission.rateOverTimeMultiplier = targetRate;
                _lastAppliedRate = targetRate;

                if (isCharging)
                {
                    _sparkleMain.startColor = _chargeSparkleGradient;
                    float minSpd = Mathf.Lerp(0.65f, 1.25f, progress);
                    float maxSpd = Mathf.Lerp(1.05f, 1.85f, progress);
                    _sparkleMain.startSpeed = new ParticleSystem.MinMaxCurve(minSpd, maxSpd);
                }
                else
                {
                    _sparkleMain.startColor = _idleSparkleGradient;
                    _sparkleMain.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryRegisterPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!_isPlayerInside)
            {
                TryRegisterPlayer(other);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.isTrigger) return;
            if (_playerController != null && other.gameObject == _playerController.gameObject)
            {
                ResetStandstill();
            }
        }

        private void TryRegisterPlayer(Collider2D other)
        {
            if (!_isActivated || _targetNode == null) return;
            // Bỏ qua các Trigger con của Player (như PlayerMagnet vòng hút EXP) để không dịch chuyển từ xa
            if (other.isTrigger) return;

            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                _playerController = pc;
                _playerRb = pc.GetComponent<Rigidbody2D>();
                _isPlayerInside = true;
                _standstillTimer = 0f;
            }
        }

        private void ResetStandstill()
        {
            _isPlayerInside = false;
            _playerController = null;
            _playerRb = null;
            _standstillTimer = 0f;

            if (_labelText != null && !string.IsNullOrEmpty(_defaultLabelText))
            {
                _labelText.text = _defaultLabelText;
            }

            UpdateMistAndSparkles(false, 0f);
        }

        private void EnterPortal()
        {
            if (!_isActivated || _targetNode == null) return;

            // Khóa cổng để không kích hoạt trùng lặp
            _isActivated = false;
            _isPlayerInside = false;
            if (_col != null) _col.enabled = false;

            if (_chargeParticles != null)
            {
                _chargeParticles.Emit(24);
            }

            if (_labelText != null)
            {
                _labelText.text = $"<color=#00FFAA>Đang dịch chuyển...</color>";
            }

            Debug.Log($"<color=green><b>[PORTAL ENTERED]</b></color> Người chơi đã đứng yên và kích hoạt cổng: {_targetNode.DisplayName}!");

            // Chuyển tầng trong RunManager
            if (RunManager.Instance != null)
            {
                RunManager.Instance.AdvanceToNode(_targetNode.Id);
            }
        }

        public void ClosePortal()
        {
            ResetStandstill();
            _isActivated = false;
            if (_col != null) _col.enabled = false;
            if (_chargeParticles != null)
            {
                _chargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            gameObject.SetActive(false);
        }
    }
}
