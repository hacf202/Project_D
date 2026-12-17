using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Dungeon.Run;
using Project_D.Dungeon.Room;
using Project_D.UI;

namespace Project_D.Dungeon.UI
{
    [DefaultExecutionOrder(100)]
    public class RunHUD : MonoBehaviour
    {
        public static RunHUD Instance { get; private set; }

        private const float HUD_SCALE = 1.075f;
        private const float ICON_TEXT_GAP = 11f;

        private const float FLOOR_LEFT_X = 18f;
        private const float FLOOR_TOP_Y = -97f;
        private const float FLOOR_HEIGHT = 49.5f;
        private const float FLOOR_FONT_SIZE = 38.7f;

        private const float ROOM_TOP_Y = -151f;
        private const float ROOM_HEIGHT = 49.5f;
        private const float ROOM_ICON_SIZE = 47.5f;

        private const float SOUL_RIGHT_X = -93f;
        private const float SOUL_TOP_Y = -40f;
        private const float SOUL_HEIGHT = 54f;
        private const float SOUL_ICON_SIZE = 49.5f;
        private const float SOUL_FONT_SIZE = 41f;

        private const float WAVE_PIPS_TOP_Y = -97f;
        private const float WAVE_PIP_SIZE = 43f;
        private const float WAVE_PIP_STEP = 49.5f;

        private const float ENEMY_TOP_Y = -149f;
        private const float ENEMY_HEIGHT = 49.5f;
        private const float ENEMY_ICON_SIZE = 45.2f;
        private const float ENEMY_FONT_SIZE = 38.7f;

        [Header("Icon Configuration")]
        [SerializeField] private HudIconConfigSO _iconConfig;
        [SerializeField] private bool _showRoomTypeIcon = false;
        [SerializeField] private bool _showRoomTypeText = false;
        [SerializeField] private bool _showFloorPrefix = true;
        [SerializeField] private bool _autoApplyLayoutOnAwake = false;

        [Header("Floor & Room Info")]
        [SerializeField] private TMP_Text _floorText;
        [SerializeField] private TMP_Text _roomTypeText;
        [SerializeField] private Image _roomTypeIcon;

        [Header("Souls Currency")]
        [SerializeField] private TMP_Text _soulsText;
        [SerializeField] private Image _soulsIcon;

        [Header("Combat Wave Info")]
        [SerializeField] private GameObject _waveInfoPanel;
        [SerializeField] private TMP_Text _waveProgressText;
        [SerializeField] private RectTransform _wavePipsRoot;
        [SerializeField] private TMP_Text _remainingEnemiesText;
        [SerializeField] private Image _enemyCountIcon;

        [Header("Room Cleared Banner")]
        [SerializeField] private GameObject _roomClearedBanner;
        [SerializeField] private float _bannerDuration = 2.5f;

        private readonly List<Image> _wavePips = new List<Image>();
        private CanvasGroup _roomClearedCg;
        private Coroutine _roomClearedCoroutine;
        private int _lastFloor = -1;
        private int _lastSouls = -1;
        private int _lastWave = -1;
        private int _lastTotalWaves = -1;
        private int _lastRemaining = -1;
        private int _lastTotalInWave = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_roomClearedBanner != null)
            {
                StyleRoomClearedBanner();
                _roomClearedBanner.SetActive(false);
            }
            EnsureHudIconElements();
            if (_autoApplyLayoutOnAwake)
            {
                ApplyCleanHudLayout();
            }
            else
            {
                ScaleExistingHudElements(HUD_SCALE);
            }
            ApplyHudReadabilityStyle();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            RunManager.OnFloorChanged += HandleFloorChanged;
            RunManager.OnSoulsChanged += HandleSoulsChanged;
            RoomController.OnWaveProgressChanged += HandleWaveProgressChanged;
            RoomController.OnRoomCombatStarted += HandleCombatStarted;
            RoomController.OnRoomCleared += HandleRoomCleared;
        }

        private void OnDisable()
        {
            RunManager.OnFloorChanged -= HandleFloorChanged;
            RunManager.OnSoulsChanged -= HandleSoulsChanged;
            RoomController.OnWaveProgressChanged -= HandleWaveProgressChanged;
            RoomController.OnRoomCombatStarted -= HandleCombatStarted;
            RoomController.OnRoomCleared -= HandleRoomCleared;
            if (_roomClearedCoroutine != null)
            {
                StopCoroutine(_roomClearedCoroutine);
                _roomClearedCoroutine = null;
            }
            HudVisualStyleHelper.CompleteBanner(this);
        }

        private void Start()
        {
            SyncFromManagersIfNeeded();
        }

        private void LateUpdate()
        {
            SyncFromManagersIfNeeded();
        }

        private void SyncFromManagersIfNeeded()
        {
            var rm = RunManager.Instance;
            if (rm != null)
            {
                if (rm.CurrentFloor != _lastFloor)
                {
                    HandleFloorChanged(rm.CurrentFloor, rm.CurrentNode);
                }
                if (rm.CurrentSouls != _lastSouls)
                {
                    HandleSoulsChanged(rm.CurrentSouls);
                }
            }

            var rc = RoomController.Instance;
            if (rc != null && rc.TotalEnemiesInCurrentWave > 0)
            {
                if (rc.CurrentWave != _lastWave
                    || rc.TotalWaves != _lastTotalWaves
                    || rc.RemainingEnemies != _lastRemaining
                    || rc.TotalEnemiesInCurrentWave != _lastTotalInWave)
                {
                    HandleWaveProgressChanged(rc.CurrentWave, rc.TotalWaves, rc.RemainingEnemies, rc.TotalEnemiesInCurrentWave);
                }
            }
        }

        private void EnsureHudIconElements()
        {
            Transform roomParent = _roomTypeText != null ? _roomTypeText.transform.parent : transform;
            if (_showRoomTypeIcon)
            {
                _roomTypeIcon = EnsureIconImage(_roomTypeIcon, "RoomTypeIcon", roomParent, ROOM_ICON_SIZE);
            }
            else
            {
                if (_roomTypeIcon == null && roomParent != null)
                {
                    Transform found = roomParent.Find("RoomTypeIcon");
                    if (found != null) _roomTypeIcon = found.GetComponent<Image>();
                }
                if (_roomTypeIcon != null)
                {
                    _roomTypeIcon.enabled = false;
                    _roomTypeIcon.gameObject.SetActive(false);
                }
            }

            Transform soulParent = _soulsText != null ? _soulsText.transform.parent : transform;
            _soulsIcon = EnsureIconImage(_soulsIcon, "SoulsIcon", soulParent, SOUL_ICON_SIZE);
            if (_soulsIcon != null && _iconConfig != null && _iconConfig.SoulIcon != null)
            {
                _soulsIcon.sprite = _iconConfig.SoulIcon;
            }

            Transform waveParent = _waveInfoPanel != null ? _waveInfoPanel.transform : transform;
            _enemyCountIcon = EnsureIconImage(_enemyCountIcon, "EnemyCountIcon", waveParent, ENEMY_ICON_SIZE);
            if (_enemyCountIcon != null && _iconConfig != null && _iconConfig.EnemyIcon != null)
            {
                _enemyCountIcon.sprite = _iconConfig.EnemyIcon;
            }

            EnsureWavePipsContainer(waveParent);
        }

        private void ApplyCleanHudLayout()
        {
            bool hasRoomIcon = _showRoomTypeIcon && _roomTypeIcon != null && (_roomTypeIcon.sprite != null || _iconConfig != null);
            if (_roomTypeIcon != null)
            {
                _roomTypeIcon.gameObject.SetActive(_showRoomTypeIcon);
                var irt = _roomTypeIcon.rectTransform;
                irt.anchorMin = new Vector2(0f, 1f);
                irt.anchorMax = new Vector2(0f, 1f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(FLOOR_LEFT_X, FLOOR_TOP_Y - FLOOR_HEIGHT * 0.5f);
                irt.sizeDelta = new Vector2(ROOM_ICON_SIZE, ROOM_ICON_SIZE);
            }

            if (_floorText != null)
            {
                var rt = _floorText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                float textLeftX = hasRoomIcon ? FLOOR_LEFT_X + ROOM_ICON_SIZE + ICON_TEXT_GAP : FLOOR_LEFT_X;
                rt.anchoredPosition = new Vector2(textLeftX, FLOOR_TOP_Y);
                rt.sizeDelta = new Vector2(300f, FLOOR_HEIGHT);
                _floorText.fontSize = FLOOR_FONT_SIZE;
                _floorText.textWrappingMode = TextWrappingModes.NoWrap;
                _floorText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            if (_roomTypeText != null)
            {
                _roomTypeText.gameObject.SetActive(_showRoomTypeText);
                var rt = _roomTypeText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(FLOOR_LEFT_X, ROOM_TOP_Y);
                rt.sizeDelta = new Vector2(320f, ROOM_HEIGHT);
                _roomTypeText.fontSize = FLOOR_FONT_SIZE;
                _roomTypeText.textWrappingMode = TextWrappingModes.NoWrap;
                _roomTypeText.verticalAlignment = VerticalAlignmentOptions.Middle;
            }

            if (_soulsText != null)
            {
                var rt = _soulsText.rectTransform;
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(SOUL_RIGHT_X, SOUL_TOP_Y);
                rt.sizeDelta = new Vector2(260f, SOUL_HEIGHT);
                _soulsText.fontSize = SOUL_FONT_SIZE;
                _soulsText.textWrappingMode = TextWrappingModes.NoWrap;
                _soulsText.alignment = TextAlignmentOptions.MidlineRight;
            }

            if (_wavePipsRoot != null)
            {
                _wavePipsRoot.anchorMin = new Vector2(0.5f, 1f);
                _wavePipsRoot.anchorMax = new Vector2(0.5f, 1f);
                _wavePipsRoot.pivot = new Vector2(0.5f, 1f);
                _wavePipsRoot.anchoredPosition = new Vector2(0f, WAVE_PIPS_TOP_Y);
                _wavePipsRoot.sizeDelta = new Vector2(368f, WAVE_PIP_SIZE);
            }

            if (_waveProgressText != null)
            {
                _waveProgressText.rectTransform.anchoredPosition = new Vector2(0f, WAVE_PIPS_TOP_Y);
            }

            if (_remainingEnemiesText != null)
            {
                var rt = _remainingEnemiesText.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(260f, ENEMY_HEIGHT);
                rt.anchoredPosition = new Vector2(0f, ENEMY_TOP_Y);
                _remainingEnemiesText.fontSize = ENEMY_FONT_SIZE;
                _remainingEnemiesText.textWrappingMode = TextWrappingModes.NoWrap;
                _remainingEnemiesText.alignment = TextAlignmentOptions.Center;
            }
        }

        private void ScaleExistingHudElements(float scale)
        {
            ScaleTextElement(_floorText, scale, new Vector2(0f, -4f));
            ScaleTextElement(_roomTypeText, scale, new Vector2(0f, -6f));
            ScaleTextElement(_soulsText, scale, new Vector2(-6f, 0f));
            ScaleTextElement(_waveProgressText, scale, new Vector2(0f, -3f));
            ScaleTextElement(_remainingEnemiesText, scale, new Vector2(0f, -7f));

            if (_wavePipsRoot != null)
            {
                _wavePipsRoot.anchoredPosition += new Vector2(0f, -3f);
                _wavePipsRoot.sizeDelta = new Vector2(_wavePipsRoot.sizeDelta.x * scale, WAVE_PIP_SIZE);
            }
        }

        private static void ScaleTextElement(TMP_Text tmp, float scale, Vector2 offsetDelta)
        {
            if (tmp == null) return;
            tmp.fontSize *= scale;
            var rt = tmp.rectTransform;
            rt.sizeDelta *= scale;
            rt.anchoredPosition += offsetDelta;
        }

        private void HandleFloorChanged(int floor, RunNodeData nodeData)
        {
            _lastFloor = floor;
            if (_floorText != null)
            {
                _floorText.text = _showFloorPrefix ? $"Tầng: {floor}/13" : $"{floor}/13";
            }

            if (nodeData != null)
            {
                if (_roomTypeText != null)
                {
                    _roomTypeText.gameObject.SetActive(_showRoomTypeText);
                    if (_showRoomTypeText)
                    {
                        _roomTypeText.text = FormatRoomDisplayName(nodeData.DisplayName);
                        _roomTypeText.color = nodeData.NodeColor;
                    }
                }

                if (_roomTypeIcon != null)
                {
                    if (_showRoomTypeIcon)
                    {
                        Sprite roomSprite = _iconConfig != null ? _iconConfig.GetRoomIcon(nodeData.NodeType) : null;
                        _roomTypeIcon.sprite = roomSprite;
                        _roomTypeIcon.color = Color.white;
                        _roomTypeIcon.enabled = roomSprite != null;
                        _roomTypeIcon.gameObject.SetActive(roomSprite != null);
                    }
                    else
                    {
                        _roomTypeIcon.enabled = false;
                        _roomTypeIcon.gameObject.SetActive(false);
                    }
                }
            }

            // Tắt banner chiến thắng khi bước sang tầng mới
            if (_roomClearedBanner != null) _roomClearedBanner.SetActive(false);
        }

        private void HandleSoulsChanged(int souls)
        {
            _lastSouls = souls;
            bool hasIcon = _soulsIcon != null && _iconConfig != null && _iconConfig.SoulIcon != null;
            if (hasIcon)
            {
                _soulsIcon.sprite = _iconConfig.SoulIcon;
                _soulsIcon.color = Color.white;
                _soulsIcon.enabled = true;
            }
            else if (_soulsIcon != null)
            {
                _soulsIcon.enabled = false;
            }

            if (_soulsText != null)
            {
                _soulsText.text = hasIcon ? souls.ToString() : $"Linh Hồn: {souls}";
                if (hasIcon)
                {
                    Vector2 textPos = _soulsText.rectTransform.anchoredPosition;
                    float textHeight = _soulsText.rectTransform.sizeDelta.y > 0f ? _soulsText.rectTransform.sizeDelta.y : SOUL_HEIGHT;
                    PositionRightAlignedLeadingIcon(_soulsText, _soulsIcon, textPos.x, textPos.y, textHeight);
                }
            }
        }

        private void HandleCombatStarted()
        {
            if (_waveInfoPanel != null) _waveInfoPanel.SetActive(true);
        }

        private void HandleWaveProgressChanged(int currentWave, int totalWaves, int remainingEnemies, int totalInWave)
        {
            _lastWave = currentWave;
            _lastTotalWaves = totalWaves;
            _lastRemaining = remainingEnemies;
            _lastTotalInWave = totalInWave;
            if (_waveInfoPanel != null && !_waveInfoPanel.activeSelf)
            {
                _waveInfoPanel.SetActive(true);
            }

            UpdateWavePips(currentWave, totalWaves);

            bool hasEnemyIcon = _enemyCountIcon != null && _iconConfig != null && _iconConfig.EnemyIcon != null;
            if (hasEnemyIcon)
            {
                _enemyCountIcon.sprite = _iconConfig.EnemyIcon;
                _enemyCountIcon.color = Color.white;
                _enemyCountIcon.enabled = true;
            }
            else if (_enemyCountIcon != null)
            {
                _enemyCountIcon.enabled = false;
            }

            if (_remainingEnemiesText != null)
            {
                _remainingEnemiesText.text = totalInWave > 0
                    ? $"{remainingEnemies} / {totalInWave}"
                    : remainingEnemies.ToString();
                _remainingEnemiesText.ForceMeshUpdate();

                if (hasEnemyIcon)
                {
                    Vector2 textPos = _remainingEnemiesText.rectTransform.anchoredPosition;
                    float textHeight = _remainingEnemiesText.rectTransform.sizeDelta.y > 0f ? _remainingEnemiesText.rectTransform.sizeDelta.y : ENEMY_HEIGHT;
                    PositionCenteredLeadingIcon(_remainingEnemiesText, _enemyCountIcon, textPos.y, textHeight, ENEMY_ICON_SIZE);
                }
            }
        }

        private void UpdateWavePips(int currentWave, int totalWaves)
        {
            int safeTotal = Mathf.Max(0, totalWaves);
            Sprite filled = _iconConfig != null ? _iconConfig.WaveFilledIcon : null;
            Sprite empty = _iconConfig != null ? _iconConfig.WaveEmptyIcon : null;
            bool usePips = _wavePipsRoot != null && filled != null && empty != null;

            if (_waveProgressText != null)
            {
                _waveProgressText.gameObject.SetActive(!usePips);
                if (!usePips)
                {
                    _waveProgressText.text = $"ĐỢT: {currentWave} / {safeTotal}";
                }
            }

            if (_wavePipsRoot == null) return;
            _wavePipsRoot.gameObject.SetActive(usePips && safeTotal > 0);
            if (!usePips || safeTotal == 0) return;

            while (_wavePips.Count < safeTotal)
            {
                var pipGo = new GameObject($"WavePip_{_wavePips.Count}", typeof(RectTransform), typeof(Image));
                pipGo.transform.SetParent(_wavePipsRoot, false);
                var rt = pipGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(WAVE_PIP_SIZE, WAVE_PIP_SIZE);

                var img = pipGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                HudVisualStyleHelper.ApplyIconStyle(img);
                _wavePips.Add(img);
            }

            float centerOffset = (safeTotal - 1) * 0.5f;
            for (int i = 0; i < _wavePips.Count; i++)
            {
                Image pip = _wavePips[i];
                bool active = i < safeTotal;
                pip.gameObject.SetActive(active);
                if (!active) continue;

                pip.sprite = i < currentWave ? filled : empty;
                pip.color = Color.white;
                pip.rectTransform.sizeDelta = new Vector2(WAVE_PIP_SIZE, WAVE_PIP_SIZE);
                pip.rectTransform.anchoredPosition = new Vector2((i - centerOffset) * WAVE_PIP_STEP, 0f);
            }
        }

        private void StyleRoomClearedBanner()
        {
            if (_roomClearedBanner == null) return;

            // Nếu _roomClearedBanner bản thân là TMP_Text (đã có Graphic), không được AddComponent<Image> lên cùng GameObject
            if (_roomClearedBanner.GetComponent<TMP_Text>() != null && _roomClearedBanner.GetComponent<Image>() == null)
            {
                Transform parent = _roomClearedBanner.transform.parent;
                var wrapper = new GameObject("RoomClearedOakBanner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                wrapper.transform.SetParent(parent, false);
                wrapper.transform.SetSiblingIndex(_roomClearedBanner.transform.GetSiblingIndex());

                _roomClearedBanner.transform.SetParent(wrapper.transform, false);
                _roomClearedBanner.SetActive(true);
                _roomClearedBanner = wrapper;
            }

            _roomClearedCg = _roomClearedBanner.GetComponent<CanvasGroup>();
            if (_roomClearedCg == null) _roomClearedCg = _roomClearedBanner.AddComponent<CanvasGroup>();
            _roomClearedCg.blocksRaycasts = false;
            _roomClearedCg.interactable = false;

            var rt = _roomClearedBanner.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -290f);
                rt.sizeDelta = new Vector2(1040f, 170f);
                rt.localScale = Vector3.one;
            }

            // Không dùng nền khung hay viền bao ngoài theo yêu cầu
            var bg = _roomClearedBanner.GetComponent<Image>();
            if (bg != null)
            {
                bg.enabled = false;
                bg.raycastTarget = false;
            }

            var outline = _roomClearedBanner.GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = false;
            }

            TMP_FontAsset font = HudVisualStyleHelper.ResolvePreferredFont();
            TMP_Text[] texts = _roomClearedBanner.GetComponentsInChildren<TMP_Text>(true);
            if (texts != null && texts.Length > 0)
            {
                TMP_Text mainTmp = texts[0];
                if (font != null) mainTmp.font = font;
                mainTmp.text = "PHÒNG ĐÃ DỌN SẠCH";
                mainTmp.fontSize = 110f;
                mainTmp.enableAutoSizing = true;
                mainTmp.fontSizeMin = 68f;
                mainTmp.fontSizeMax = 110f;
                mainTmp.fontStyle = FontStyles.Bold;
                mainTmp.color = new Color(1f, 0.86f, 0.28f, 1f);
                mainTmp.alignment = TextAlignmentOptions.Center;
                mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
                mainTmp.raycastTarget = false;
                var trt = mainTmp.rectTransform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(12f, 0f);
                trt.offsetMax = new Vector2(-12f, 0f);
                HudVisualStyleHelper.ApplyFloatingTextStyle(mainTmp, 2.5f, 3.5f);

                for (int i = 1; i < texts.Length; i++)
                {
                    if (texts[i] != null) texts[i].gameObject.SetActive(false);
                }
            }

            Transform subTf = _roomClearedBanner.transform.Find("ClearedSubtitle");
            if (subTf != null)
            {
                subTf.gameObject.SetActive(false);
            }
        }

        private static TMP_FontAsset _fontSafe(TMP_FontAsset font) => font != null ? font : HudVisualStyleHelper.ResolvePreferredFont();

        public void ShowRoomClearedBanner() => HandleRoomCleared();

        private void HandleRoomCleared()
        {
            if (_waveInfoPanel != null) _waveInfoPanel.SetActive(false);
            if (_roomClearedBanner == null) return;

            HudVisualStyleHelper.EnqueueBanner(this, StartRoomClearedBanner);
        }

        private void StartRoomClearedBanner()
        {
            if (_roomClearedBanner == null)
            {
                HudVisualStyleHelper.CompleteBanner(this);
                return;
            }

            if (_roomClearedCoroutine != null)
            {
                StopCoroutine(_roomClearedCoroutine);
            }
            _roomClearedCoroutine = StartCoroutine(AnimateRoomClearedBanner());
        }

        private System.Collections.IEnumerator AnimateRoomClearedBanner()
        {
            _roomClearedBanner.SetActive(true);
            Transform tr = _roomClearedBanner.transform;
            if (_roomClearedCg == null)
            {
                _roomClearedCg = _roomClearedBanner.GetComponent<CanvasGroup>() ?? _roomClearedBanner.AddComponent<CanvasGroup>();
                _roomClearedCg.blocksRaycasts = false;
            }

            const float fadeIn = 0.18f;
            const float fadeOut = 0.35f;
            float hold = Mathf.Max(0.8f, _bannerDuration);

            // Fade in + pop nhẹ
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / fadeIn);
                float ease = 1f - (1f - p) * (1f - p);
                _roomClearedCg.alpha = ease;
                float sc = Mathf.Lerp(0.92f, 1f, ease);
                tr.localScale = new Vector3(sc, sc, 1f);
                yield return null;
            }
            _roomClearedCg.alpha = 1f;
            tr.localScale = Vector3.one;

            // Giữ ổn định
            float elapsed = 0f;
            while (elapsed < hold)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // Fade out mượt
            t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                _roomClearedCg.alpha = 1f - Mathf.Clamp01(t / fadeOut);
                yield return null;
            }

            _roomClearedCg.alpha = 0f;
            _roomClearedBanner.SetActive(false);
            _roomClearedCoroutine = null;
            HudVisualStyleHelper.CompleteBanner(this);
        }

        private static string FormatRoomDisplayName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return string.Empty;
            string trimmed = rawName.Trim();
            if (trimmed.StartsWith("Tầng ", System.StringComparison.OrdinalIgnoreCase))
            {
                int colonIdx = trimmed.IndexOf(':');
                if (colonIdx >= 0 && colonIdx + 1 < trimmed.Length)
                {
                    return trimmed.Substring(colonIdx + 1).Trim();
                }
            }
            return trimmed;
        }

        private static Image EnsureIconImage(Image existing, string childName, Transform parent, float size)
        {
            if (existing == null && parent != null)
            {
                Transform found = parent.Find(childName);
                if (found != null)
                {
                    existing = found.GetComponent<Image>();
                }
            }

            if (existing == null && parent != null)
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                existing = go.GetComponent<Image>();
            }

            if (existing != null)
            {
                existing.preserveAspect = true;
                existing.raycastTarget = false;
                existing.rectTransform.sizeDelta = new Vector2(size, size);
            }
            return existing;
        }

        private void EnsureWavePipsContainer(Transform waveParent)
        {
            if (_wavePipsRoot == null && waveParent != null)
            {
                Transform found = waveParent.Find("WavePipsContainer");
                if (found != null)
                {
                    _wavePipsRoot = found as RectTransform;
                }
                else
                {
                    var go = new GameObject("WavePipsContainer", typeof(RectTransform));
                    go.transform.SetParent(waveParent, false);
                    _wavePipsRoot = go.GetComponent<RectTransform>();
                }
            }

            if (_wavePipsRoot != null)
            {
                _wavePips.Clear();
                for (int i = 0; i < _wavePipsRoot.childCount; i++)
                {
                    var img = _wavePipsRoot.GetChild(i).GetComponent<Image>();
                    if (img != null)
                    {
                        HudVisualStyleHelper.ApplyIconStyle(img);
                        _wavePips.Add(img);
                    }
                }
            }
        }

        private void ApplyHudReadabilityStyle()
        {
            HudVisualStyleHelper.ApplyTextStyle(_floorText);
            HudVisualStyleHelper.ApplyTextStyle(_roomTypeText);
            HudVisualStyleHelper.ApplyTextStyle(_soulsText);
            HudVisualStyleHelper.ApplyTextStyle(_waveProgressText);
            HudVisualStyleHelper.ApplyTextStyle(_remainingEnemiesText);

            HudVisualStyleHelper.ApplyIconStyle(_soulsIcon);
            HudVisualStyleHelper.ApplyIconStyle(_enemyCountIcon);
            if (_showRoomTypeIcon)
            {
                HudVisualStyleHelper.ApplyIconStyle(_roomTypeIcon);
            }
        }

        private static void PositionRightAlignedLeadingIcon(TMP_Text textComp, Image iconComp, float rightAnchorX, float topY, float rowHeight)
        {
            if (textComp == null || iconComp == null) return;
            float textWidth = Mathf.Clamp(textComp.GetPreferredValues(textComp.text).x, 0f, textComp.rectTransform.sizeDelta.x);
            var irt = iconComp.rectTransform;
            irt.anchorMin = new Vector2(1f, 1f);
            irt.anchorMax = new Vector2(1f, 1f);
            irt.pivot = new Vector2(1f, 0.5f);
            irt.anchoredPosition = new Vector2(rightAnchorX - textWidth - ICON_TEXT_GAP, topY - rowHeight * 0.5f);
        }

        private static void PositionCenteredLeadingIcon(TMP_Text textComp, Image iconComp, float topY, float rowHeight, float iconSize)
        {
            if (textComp == null || iconComp == null) return;
            float textWidth = Mathf.Clamp(textComp.GetPreferredValues(textComp.text).x, 0f, textComp.rectTransform.sizeDelta.x);
            float totalWidth = iconSize + ICON_TEXT_GAP + textWidth;

            var irt = iconComp.rectTransform;
            irt.anchorMin = new Vector2(0.5f, 1f);
            irt.anchorMax = new Vector2(0.5f, 1f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(-totalWidth * 0.5f + iconSize * 0.5f, topY - rowHeight * 0.5f);

            var trt = textComp.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(totalWidth * 0.5f - textWidth * 0.5f, topY);
        }

#if UNITY_EDITOR
        public void ConfigureInEditor(HudIconConfigSO config)
        {
            _iconConfig = config;
            EnsureHudIconElements();
            ApplyCleanHudLayout();

            if (_floorText != null)
            {
                _floorText.text = _showFloorPrefix ? "Tầng: 1/13" : "1/13";
            }
            if (_roomTypeIcon != null)
            {
                if (_showRoomTypeIcon && _iconConfig != null)
                {
                    Sprite defaultRoom = _iconConfig.GetRoomIcon(RunNodeType.NormalBattle);
                    _roomTypeIcon.sprite = defaultRoom;
                    _roomTypeIcon.enabled = defaultRoom != null;
                    _roomTypeIcon.gameObject.SetActive(defaultRoom != null);
                }
                else
                {
                    _roomTypeIcon.enabled = false;
                    _roomTypeIcon.gameObject.SetActive(false);
                }
            }
            if (_roomTypeText != null)
            {
                _roomTypeText.gameObject.SetActive(_showRoomTypeText);
                _roomTypeText.text = "Quái Thường";
            }

            HandleSoulsChanged(0);
            HandleWaveProgressChanged(1, 3, 8, 8);
        }
#endif
    }
}
