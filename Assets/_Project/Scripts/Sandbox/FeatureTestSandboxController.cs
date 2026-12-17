using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.Combat;
using Project_D.Dungeon.Room;
using Project_D.Dungeon.UI;
using Project_D.Minions;
using Project_D.Player;
using Project_D.Player.Data;
using Project_D.UI;

namespace Project_D.Sandbox
{
    /// <summary>
    /// Controller bảng test nhanh (PC & Mobile) trong FeatureTestSandbox.unity:
    /// - Triệu hồi lính T1 để test thanh Merge Lính Nhanh (^^2, ^^3, ^^4)
    /// - Test thông báo Dọn Sạch Phòng & Lên Tier 2/3/4 + Đổi Tướng
    /// - Thả EXP quanh Player & sát tường để kiểm tra kích thước 50% và SortingOrder > tường
    /// </summary>
    public class FeatureTestSandboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _expGemPrefab;
        [SerializeField] private List<MinionDataSO> _t1Minions = new List<MinionDataSO>();
        [SerializeField] private RoomPortal _testPortal;

        private GameObject _panelRoot;
        private Button _toggleBtn;
        private TMP_Text _toggleBtnText;
        private int _heroIndex;
        private readonly string[] _heroIds = { "witchhunter", "magehero", "azuresamurai" };

        private void Start()
        {
            BuildTestOverlay();
            if (_testPortal != null)
            {
                var dummyNode = new Dungeon.Run.RunNodeData(
                    2, 2, "2A", Dungeon.Run.RunNodeType.NormalBattle, "Phòng Test", Color.cyan);
                _testPortal.SetupPortal(dummyNode);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                TogglePanel();
            }
        }

        private void TogglePanel()
        {
            if (_panelRoot == null) return;
            bool next = !_panelRoot.activeSelf;
            _panelRoot.SetActive(next);
            if (_toggleBtnText != null) _toggleBtnText.text = next ? "Ẩn Test [F1]" : "Mở Test [F1]";
        }

        private void SummonMinionPair(int index)
        {
            if (MinionManager.Instance == null || index < 0 || index >= _t1Minions.Count) return;
            MinionDataSO data = _t1Minions[index];
            if (data == null) return;
            MinionManager.Instance.SummonMinion(data);
            MinionManager.Instance.SummonMinion(data);
        }

        private void SpawnExpCluster()
        {
            if (_expGemPrefab == null) return;
            Vector3 center = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            Vector3[] offsets =
            {
                new Vector3(-1.4f, 0.8f, 0f),
                new Vector3(1.4f, 0.8f, 0f),
                new Vector3(0f, -1.6f, 0f),
                new Vector3(-2.6f, -0.5f, 0f), // Gần tường trái/giữa
                new Vector3(2.6f, -0.5f, 0f),
            };
            int[] amounts = { 5, 10, 100, 10, 5 };
            for (int i = 0; i < offsets.Length; i++)
            {
                var go = Instantiate(_expGemPrefab, center + offsets[i], Quaternion.identity);
                var gem = go.GetComponent<ExpGem>();
                if (gem != null) gem.Initialize(amounts[i], _expGemPrefab);
            }
        }

        private void CycleHero()
        {
            _heroIndex = (_heroIndex + 1) % _heroIds.Length;
            HeroProgressionController.Instance?.ForceSetHero(_heroIds[_heroIndex], 1);
        }

        private void BuildTestOverlay()
        {
            var canvasGo = new GameObject("FeatureTestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 220;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            TMP_FontAsset font = HudVisualStyleHelper.ResolvePreferredFont();

            // Nút thu gọn / mở bảng test ở góc trái dưới
            _toggleBtn = CreateButton(canvasGo.transform, "ToggleTestBtn", "Ẩn Test [F1]", font,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(160f, 44f),
                new Color(0.22f, 0.14f, 0.11f, 0.94f), TogglePanel);
            _toggleBtnText = _toggleBtn.GetComponentInChildren<TMP_Text>();

            // Panel chứa các nút test
            _panelRoot = new GameObject("TestPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(Outline));
            _panelRoot.transform.SetParent(canvasGo.transform, false);
            var prt = _panelRoot.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(0f, 0f);
            prt.pivot = new Vector2(0f, 0f);
            prt.anchoredPosition = new Vector2(20f, 74f);
            prt.sizeDelta = new Vector2(270f, 450f);

            var pbg = _panelRoot.GetComponent<Image>();
            pbg.color = new Color(0.11f, 0.08f, 0.08f, 0.92f);
            var pOut = _panelRoot.GetComponent<Outline>();
            pOut.effectColor = new Color(0.84f, 0.64f, 0.24f, 1f);
            pOut.effectDistance = new Vector2(2f, -2f);

            var vlg = _panelRoot.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            AddRowButton("Test Banner Dọn Phòng", font, () => RunHUD.Instance?.ShowRoomClearedBanner());
            AddRowButton("Test Tướng Tier 2", font, () => HeroProgressionController.Instance?.ForceSetTier(2));
            AddRowButton("Test Tướng Tier 3", font, () => HeroProgressionController.Instance?.ForceSetTier(3));
            AddRowButton("Test Tướng Tier 4", font, () => HeroProgressionController.Instance?.ForceSetTier(4));
            AddRowButton("Đổi Tướng Chính", font, CycleHero);
            AddRowButton("Thả 5 EXP Quanh Player", font, SpawnExpCluster);

            for (int i = 0; i < _t1Minions.Count; i++)
            {
                int idx = i;
                string mName = _t1Minions[i] != null ? _t1Minions[i].MinionName : $"Lính {i + 1}";
                AddRowButton($"+2 {mName} (Test Merge)", font, () => SummonMinionPair(idx));
            }
        }

        private void AddRowButton(string label, TMP_FontAsset font, UnityEngine.Events.UnityAction onClick)
        {
            var btn = CreateButton(_panelRoot.transform, $"Btn_{label}", label, font,
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0f, 36f),
                new Color(0.24f, 0.14f, 0.13f, 0.96f), onClick);
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 36f;
        }

        private static Button CreateButton(Transform parent, string name, string label, TMP_FontAsset font,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            go.GetComponent<Image>().color = bgColor;
            var outl = go.GetComponent<Outline>();
            outl.effectColor = new Color(0.84f, 0.64f, 0.24f, 0.9f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);

            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.98f, 0.93f, 0.82f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);
            return btn;
        }
    }
}
