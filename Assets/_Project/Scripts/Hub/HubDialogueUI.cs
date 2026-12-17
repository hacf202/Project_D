using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.UI;

namespace Project_D.Hub
{
    /// <summary>
    /// Hộp thoại gọn nhẹ phong cách Oak & Crimson dành cho NPC và các điểm tương tác ở Lobby.
    /// </summary>
    public class HubDialogueUI : MonoBehaviour
    {
        public static HubDialogueUI Instance { get; private set; }

        private GameObject _panelRoot;
        private Image _portraitImage;
        private TMP_Text _speakerText;
        private TMP_Text _roleText;
        private TMP_Text _bodyText;
        private TMP_Text _hintText;

        private string[] _lines;
        private int _lineIndex;
        private float _openedAtUnscaled;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUiIfNeeded();
            Close();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowDialogue(string speaker, string role, Sprite portrait, string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            BuildUiIfNeeded();

            _lines = lines;
            _lineIndex = 0;
            _openedAtUnscaled = Time.unscaledTime;

            if (_speakerText != null) _speakerText.text = speaker;
            if (_roleText != null) _roleText.text = role;
            if (_portraitImage != null)
            {
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
            }

            _panelRoot.SetActive(true);
            RefreshLine();
        }

        public void ShowNotice(string title, string message)
        {
            ShowDialogue(title, "Thông báo", null, new[] { message });
        }

        public void AdvanceOrClose()
        {
            if (!IsOpen) return;
            _lineIndex++;
            if (_lines == null || _lineIndex >= _lines.Length)
            {
                Close();
                return;
            }
            RefreshLine();
        }

        public void Close()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            // Tránh nuốt phím E ở đúng frame vừa mở hộp thoại
            if (Time.unscaledTime - _openedAtUnscaled < 0.12f) return;

            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame ||
                 Keyboard.current.spaceKey.wasPressedThisFrame ||
                 Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
                else AdvanceOrClose();
            }
        }

        private void RefreshLine()
        {
            if (_bodyText != null && _lines != null && _lineIndex < _lines.Length)
            {
                _bodyText.text = _lines[_lineIndex];
            }
            if (_hintText != null && _lines != null)
            {
                bool isLast = _lineIndex >= _lines.Length - 1;
                _hintText.text = isLast ? "[E / Chạm] Đóng" : $"[E / Chạm] Tiếp ({_lineIndex + 1}/{_lines.Length})";
            }
        }

        private void BuildUiIfNeeded()
        {
            if (_panelRoot != null) return;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 150;
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                gameObject.AddComponent<GraphicRaycaster>();
            }

            TMP_FontAsset font = HudVisualStyleHelper.ResolvePreferredFont();

            _panelRoot = new GameObject("DialogueBox", typeof(RectTransform), typeof(Image), typeof(Button));
            _panelRoot.transform.SetParent(transform, false);

            var rt = _panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.16f, 0.04f);
            rt.anchorMax = new Vector2(0.84f, 0.27f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bg = _panelRoot.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.08f, 0.07f, 0.94f);

            var outline = _panelRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.76f, 0.58f, 0.24f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);

            var btn = _panelRoot.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(AdvanceOrClose);

            // Portrait slot
            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(_panelRoot.transform, false);
            var prt = portraitGo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.02f, 0.14f);
            prt.anchorMax = new Vector2(0.14f, 0.86f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            _portraitImage = portraitGo.GetComponent<Image>();
            _portraitImage.preserveAspect = true;
            _portraitImage.enabled = false;

            // Speaker name
            _speakerText = CreateText("Speaker", _panelRoot.transform, font, 30, FontStyles.Bold,
                new Color(0.95f, 0.80f, 0.34f, 1f),
                new Vector2(0.16f, 0.72f), new Vector2(0.65f, 0.92f), TextAlignmentOptions.Left);

            // Role subtitle
            _roleText = CreateText("Role", _panelRoot.transform, font, 20, FontStyles.Italic,
                new Color(0.76f, 0.72f, 0.66f, 1f),
                new Vector2(0.66f, 0.72f), new Vector2(0.97f, 0.92f), TextAlignmentOptions.Right);

            // Body text
            _bodyText = CreateText("Body", _panelRoot.transform, font, 26, FontStyles.Normal,
                new Color(0.95f, 0.93f, 0.88f, 1f),
                new Vector2(0.16f, 0.20f), new Vector2(0.97f, 0.68f), TextAlignmentOptions.TopLeft);
            _bodyText.textWrappingMode = TextWrappingModes.Normal;

            // Hint text
            _hintText = CreateText("Hint", _panelRoot.transform, font, 20, FontStyles.Normal,
                new Color(0.85f, 0.74f, 0.42f, 1f),
                new Vector2(0.60f, 0.04f), new Vector2(0.97f, 0.19f), TextAlignmentOptions.Right);
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style,
            Color color, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
