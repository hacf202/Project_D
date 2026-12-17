using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.UI;

namespace Project_D.Minions.UI
{
    public class MinionQuickMergeBarUI : MonoBehaviour
    {
        public static MinionQuickMergeBarUI Instance { get; private set; }

        [Header("Structure References")]
        [Tooltip("Thanh cột dọc xếp các icon lính có thể hợp nhất từ dưới lên trên")]
        [SerializeField] private RectTransform _slotsContainer;
        [Tooltip("Nút mở danh sách toàn bộ công thức merge (Sổ Công Thức)")]
        [SerializeField] private Button _btnOpenRecipes;
        [Tooltip("Bảng danh sách công thức chi tiết (Modal Dialog)")]
        [SerializeField] private MinionMergePanelUI _mergePanelModal;
        [Tooltip("Hình nền của toàn bộ thanh merge")]
        [SerializeField] private Image _barBackground;

        [Header("Slot Configuration")]
        [Tooltip("Kích thước icon slot (0 = Tự động lấy khớp theo chiều rộng của MinionQuickMergeBar)")]
        [SerializeField] private float _slotSizeOverride = 0f;

        [Header("Legacy / Optional (Nút Hợp Nhất Nhanh cũ - có thể để trống hoặc xóa)")]
        [SerializeField] private Button _btnQuickMerge;
        [SerializeField] private GameObject _quickMergeBadge;
        [SerializeField] private TMP_Text _quickMergeBadgeText;

        [Header("Animation")]
        [SerializeField] private bool _enablePulse = true;
        [SerializeField] private float _pulseSpeed = 4f;

        private readonly List<MinionQuickMergeSlotUI> _activeSlots = new List<MinionQuickMergeSlotUI>();
        private int _readyToMergeCount = 0;
        private Vector3 _mergeBtnOriginalScale = Vector3.one;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_barBackground == null)
            {
                _barBackground = GetComponent<Image>();
            }

            ApplyBarOakStyle();
            CollectExistingSlots();
            HideRecipeButtonAndExpandColumn();
            SetupButtonListeners();
        }

        private void ApplyBarOakStyle()
        {
            var rt = transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-18f, -120f);
                rt.sizeDelta = new Vector2(152f, rt.sizeDelta.y > 180f ? rt.sizeDelta.y : 420f);
            }

            if (_barBackground != null)
            {
                _barBackground.sprite = MinionQuickMergeSlotUI.GetRoundedRectSprite();
                _barBackground.type = Image.Type.Sliced;
                _barBackground.color = new Color(0.14f, 0.17f, 0.26f, 0.82f);
                var outline = _barBackground.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
            }

            if (_slotsContainer != null)
            {
                var vlg = _slotsContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.padding = new RectOffset(10, 10, 10, 10);
                    vlg.spacing = 12f;
                    vlg.childAlignment = TextAnchor.LowerCenter;
                    vlg.reverseArrangement = true;
                }
            }

            // Xóa header chữ "HỢP NHẤT" nhỏ nếu tồn tại
            Transform hdrTf = transform.Find("QuickMergeHeader");
            if (hdrTf != null)
            {
                hdrTf.gameObject.SetActive(false);
            }
        }

        private void HideRecipeButtonAndExpandColumn()
        {
            if (_btnOpenRecipes != null)
            {
                _btnOpenRecipes.gameObject.SetActive(false);
            }
            else
            {
                Transform btnTr = transform.Find("Btn_RecipeList");
                if (btnTr != null) btnTr.gameObject.SetActive(false);
            }

            if (_slotsContainer != null)
            {
                _slotsContainer.anchorMin = Vector2.zero;
                _slotsContainer.anchorMax = Vector2.one;
                _slotsContainer.anchoredPosition = Vector2.zero;
                _slotsContainer.sizeDelta = Vector2.zero;
            }
        }

        private void CollectExistingSlots()
        {
            if (_slotsContainer == null) return;
            var existing = _slotsContainer.GetComponentsInChildren<MinionQuickMergeSlotUI>(true);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                if (existing[i].transform.Find("BorderOverlay") == null)
                {
                    Destroy(existing[i].gameObject);
                }
                else if (!_activeSlots.Contains(existing[i]))
                {
                    _activeSlots.Add(existing[i]);
                }
            }
        }

        private void SetupButtonListeners()
        {
            if (_btnOpenRecipes != null)
            {
                _btnOpenRecipes.onClick.RemoveListener(OnOpenRecipesClicked);
                _btnOpenRecipes.onClick.AddListener(OnOpenRecipesClicked);
            }

            if (_btnQuickMerge != null)
            {
                _btnQuickMerge.onClick.RemoveListener(OnQuickMergeButtonClicked);
                _btnQuickMerge.onClick.AddListener(OnQuickMergeButtonClicked);
                _mergeBtnOriginalScale = _btnQuickMerge.transform.localScale;
            }
        }

        private void Start()
        {
            SetupButtonListeners();

            if (_mergePanelModal == null)
            {
                _mergePanelModal = MinionMergePanelUI.Instance ?? Object.FindAnyObjectByType<MinionMergePanelUI>(FindObjectsInactive.Include);
            }

            // Đảm bảo modal luôn Active để CanvasGroup điều khiển hiển thị mượt mà, tránh bẫy lifecycle của Awake
            if (_mergePanelModal != null && !_mergePanelModal.gameObject.activeSelf)
            {
                _mergePanelModal.gameObject.SetActive(true);
            }

            RefreshUI();
        }

        private void OnEnable()
        {
            MinionManager.OnAvailableMergesChanged += RefreshUI;
            MinionManager.OnMinionSummoned += HandleMinionEvent;
            MinionManager.OnMinionMerged += HandleMinionEvent;
            RefreshUI();
        }

        private void OnDisable()
        {
            MinionManager.OnAvailableMergesChanged -= RefreshUI;
            MinionManager.OnMinionSummoned -= HandleMinionEvent;
            MinionManager.OnMinionMerged -= HandleMinionEvent;
        }

        private void HandleMinionEvent(MinionDataSO data)
        {
            RefreshUI();
        }

        private void Update()
        {
            if (_enablePulse && _btnQuickMerge != null && _readyToMergeCount > 0)
            {
                float scale = 1f + Mathf.Sin(Time.unscaledTime * _pulseSpeed) * 0.08f;
                _btnQuickMerge.transform.localScale = _mergeBtnOriginalScale * scale;
            }
            else if (_btnQuickMerge != null)
            {
                _btnQuickMerge.transform.localScale = _mergeBtnOriginalScale;
            }
        }

        // =========================================================================
        // CẬP NHẬT CỘT DỌC VÀ CÁC NÚT TƯƠNG TÁC
        // =========================================================================

        public void RefreshUI()
        {
            if (MinionManager.Instance == null) return;

            var availableMerges = MinionManager.Instance.GetAvailableMerges();

            // 1. Lọc ra các công thức ĐỦ ĐIỀU KIỆN hợp nhất (CanMerge == true)
            var readyMerges = new List<MergeAvailableInfo>();
            if (availableMerges != null)
            {
                for (int i = 0; i < availableMerges.Count; i++)
                {
                    var m = availableMerges[i];
                    if (m != null && m.CanMerge && !m.IsLockedBySpecialCondition)
                    {
                        readyMerges.Add(m);
                    }
                }
            }

            _readyToMergeCount = readyMerges.Count;
            bool hasReady = _readyToMergeCount > 0;

            // 2. Tắt các slot cũ trong cột
            for (int i = 0; i < _activeSlots.Count; i++)
            {
                if (_activeSlots[i] != null) _activeSlots[i].gameObject.SetActive(false);
            }

            // 3. SlotsColumn CHỈ hiện icon của các con lính ĐỦ ĐIỀU KIỆN hợp nhất
            if (_slotsContainer != null && hasReady)
            {
                float slotSize = GetSlotTargetSize();

                for (int i = 0; i < readyMerges.Count; i++)
                {
                    MinionQuickMergeSlotUI slotUI;
                    if (i < _activeSlots.Count)
                    {
                        slotUI = _activeSlots[i];
                        slotUI.gameObject.SetActive(true);
                    }
                    else
                    {
                        slotUI = MinionQuickMergeSlotUI.CreateDynamicSlot(_slotsContainer, slotSize);
                        _activeSlots.Add(slotUI);
                    }

                    slotUI.SetSize(slotSize);
                    slotUI.Setup(readyMerges[i], OnExecuteMergeFromSlot);
                }
            }

            // 4. Hỗ trợ an toàn nếu còn giữ nút QuickMerge cũ trong Scene
            if (_btnQuickMerge != null)
            {
                _btnQuickMerge.gameObject.SetActive(hasReady);
                _btnQuickMerge.interactable = hasReady;
            }

            if (_quickMergeBadge != null)
            {
                _quickMergeBadge.SetActive(hasReady);
            }

            if (_quickMergeBadgeText != null)
            {
                _quickMergeBadgeText.text = _readyToMergeCount.ToString();
            }

            // 5. Ẩn/Hiện nền thanh bar: Khi không có lính sẵn sàng, ẩn nền để không chắn tầm nhìn sàn dungeon
            if (_barBackground != null)
            {
                _barBackground.enabled = hasReady;
            }
        }

        // Tính toán kích thước icon slot tự động khớp với chiều rộng thanh MinionQuickMergeBar
        public float GetSlotTargetSize()
        {
            if (_slotSizeOverride > 0f) return _slotSizeOverride;

            if (_slotsContainer != null && _slotsContainer.rect.width > 24f)
            {
                return Mathf.Max(124f, _slotsContainer.rect.width - 20f);
            }

            var rt = transform as RectTransform;
            if (rt != null && rt.rect.width > 24f)
            {
                return Mathf.Max(124f, rt.rect.width - 20f);
            }

            return 128f;
        }

        // Khi người chơi ấn chọn trực tiếp vào icon lính trong cột để hợp nhất ngay lập tức
        private void OnExecuteMergeFromSlot(MergeRecipeSO recipe)
        {
            if (MinionManager.Instance != null && recipe != null)
            {
                bool success = MinionManager.Instance.ExecuteMerge(recipe);
                if (success)
                {
                    RefreshUI();
                }
            }
        }

        // Nút Hợp Nhất Nhanh cũ (nếu còn dùng)
        private void OnQuickMergeButtonClicked()
        {
            if (MinionManager.Instance != null)
            {
                bool success = MinionManager.Instance.QuickMergeFirstAvailable();
                if (success)
                {
                    RefreshUI();
                }
            }
        }

        // Khi người chơi ấn nút mở danh sách toàn bộ công thức
        private void OnOpenRecipesClicked()
        {
            if (_mergePanelModal != null)
            {
                _mergePanelModal.Open();
            }
        }

        // =========================================================================
        // TỰ ĐỘNG KHỞI TẠO NẾU SCENE CHƯA CÓ SẴN (ZERO MANUAL SETUP)
        // =========================================================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureMergeBarInScene()
        {
            if (Instance != null) return;

            var existing = Object.FindAnyObjectByType<MinionQuickMergeBarUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return;
            }

            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            CreateDynamicMergeBar(canvas.transform);
        }

        public static MinionQuickMergeBarUI CreateDynamicMergeBar(Transform canvasTransform)
        {
            // 1. Root của Thanh Merge (Căn mép phải màn hình, kích thước 80x660)
            var root = new GameObject("MinionQuickMergeBar", typeof(RectTransform));
            root.transform.SetParent(canvasTransform, false);

            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(1f, 0.5f);
            rootRt.anchorMax = new Vector2(1f, 0.5f);
            rootRt.pivot = new Vector2(1f, 0.5f);
            rootRt.anchoredPosition = new Vector2(-20f, 0f);
            rootRt.sizeDelta = new Vector2(80f, 660f);

            var rootBg = root.AddComponent<Image>();
            rootBg.color = new Color(0.08f, 0.09f, 0.15f, 0.65f);

            // 2. Cột chứa các slot lính (1 CỘT TỪ DƯỚI LÊN TRÊN, CĂN GIỮA Ô 80PX)
            var columnObj = new GameObject("SlotsColumn", typeof(RectTransform), typeof(VerticalLayoutGroup));
            columnObj.transform.SetParent(root.transform, false);

            var colRt = columnObj.GetComponent<RectTransform>();
            colRt.anchorMin = Vector2.zero;
            colRt.anchorMax = Vector2.one;
            colRt.pivot = new Vector2(1f, 0f);
            colRt.anchoredPosition = Vector2.zero;
            colRt.sizeDelta = Vector2.zero;

            var vlg = columnObj.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.LowerCenter;
            vlg.spacing = 10f;
            vlg.reverseArrangement = true;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // Gắn controller
            var barUI = root.AddComponent<MinionQuickMergeBarUI>();
            barUI._slotsContainer = colRt;
            barUI._barBackground = rootBg;
            barUI._mergePanelModal = CreateDynamicMergePanelModal(canvasTransform);

            barUI.RefreshUI();
            return barUI;
        }

        public static MinionMergePanelUI CreateDynamicMergePanelModal(Transform canvasTransform)
        {
            var existing = MinionMergePanelUI.Instance ?? Object.FindAnyObjectByType<MinionMergePanelUI>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            var modalObj = new GameObject("MinionMergePanelModal", typeof(RectTransform));
            modalObj.layer = 5;
            modalObj.transform.SetParent(canvasTransform, false);

            var mRt = modalObj.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.one;
            mRt.sizeDelta = Vector2.zero;

            var darkBg = new GameObject("DarkOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
            darkBg.layer = 5;
            darkBg.transform.SetParent(modalObj.transform, false);
            var dbRt = darkBg.GetComponent<RectTransform>();
            dbRt.anchorMin = Vector2.zero;
            dbRt.anchorMax = Vector2.one;
            dbRt.sizeDelta = Vector2.zero;
            darkBg.GetComponent<Image>().color = new Color(0.03f, 0.025f, 0.06f, 0.90f);
            var dbBtn = darkBg.GetComponent<Button>();
            dbBtn.transition = Selectable.Transition.None;

            var boxObj = new GameObject("DialogBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            boxObj.layer = 5;
            boxObj.transform.SetParent(modalObj.transform, false);
            var boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(940f, 1180f);
            var boxImg = boxObj.GetComponent<Image>();
            boxImg.color = new Color(0.10f, 0.09f, 0.16f, 0.99f);
            var boxOutline = boxObj.AddComponent<Outline>();
            boxOutline.effectColor = new Color(0.45f, 0.39f, 0.62f, 0.9f);
            boxOutline.effectDistance = new Vector2(2.5f, -2.5f);

            var boxVlg = boxObj.GetComponent<VerticalLayoutGroup>();
            boxVlg.padding = new RectOffset(40, 40, 34, 34);
            boxVlg.spacing = 16f;
            boxVlg.childControlWidth = true;
            boxVlg.childControlHeight = true;
            boxVlg.childForceExpandWidth = true;
            boxVlg.childForceExpandHeight = false;

            // Header đồng bộ Dark Dungeon
            var headerObj = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerObj.layer = 5;
            headerObj.transform.SetParent(boxObj.transform, false);
            var hLe = headerObj.GetComponent<LayoutElement>();
            hLe.preferredHeight = 52f;
            hLe.flexibleHeight = 0f;
            var hHlg = headerObj.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 12f;
            hHlg.childAlignment = TextAnchor.MiddleCenter;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleObj.layer = 5;
            titleObj.transform.SetParent(headerObj.transform, false);
            var tlLe = titleObj.GetComponent<LayoutElement>();
            tlLe.flexibleWidth = 1f;
            tlLe.preferredHeight = 52f;
            tlLe.flexibleHeight = 0f;
            var tTMP = titleObj.GetComponent<TextMeshProUGUI>();
            tTMP.fontSize = 30;
            tTMP.fontStyle = FontStyles.Bold;
            tTMP.alignment = TextAlignmentOptions.MidlineLeft;
            tTMP.color = new Color(0.99f, 0.93f, 0.60f, 1f);
            tTMP.text = "CÔNG THỨC HỢP THỂ";

            var closeBtnObj = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeBtnObj.layer = 5;
            closeBtnObj.transform.SetParent(headerObj.transform, false);
            var cbLe = closeBtnObj.GetComponent<LayoutElement>();
            cbLe.preferredWidth = 52f;
            cbLe.preferredHeight = 52f;
            cbLe.flexibleWidth = 0f;
            cbLe.flexibleHeight = 0f;
            closeBtnObj.GetComponent<Image>().color = new Color(0.28f, 0.14f, 0.18f, 1f);
            var cbOutline = closeBtnObj.AddComponent<Outline>();
            cbOutline.effectColor = new Color(0.75f, 0.30f, 0.36f, 0.9f);
            cbOutline.effectDistance = new Vector2(2f, -2f);

            var cbTxtObj = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
            cbTxtObj.layer = 5;
            cbTxtObj.transform.SetParent(closeBtnObj.transform, false);
            var cbtRt = cbTxtObj.GetComponent<RectTransform>();
            cbtRt.anchorMin = Vector2.zero;
            cbtRt.anchorMax = Vector2.one;
            cbtRt.sizeDelta = Vector2.zero;
            var cbTMP = cbTxtObj.GetComponent<TextMeshProUGUI>();
            cbTMP.fontSize = 24;
            cbTMP.fontStyle = FontStyles.Bold;
            cbTMP.alignment = TextAlignmentOptions.Center;
            cbTMP.color = Color.white;
            cbTMP.text = "X";

            var dividerObj = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerObj.layer = 5;
            dividerObj.transform.SetParent(boxObj.transform, false);
            var divLe = dividerObj.GetComponent<LayoutElement>();
            divLe.preferredHeight = 2f;
            divLe.flexibleHeight = 0f;
            dividerObj.GetComponent<Image>().color = new Color(0.95f, 0.81f, 0.36f, 0.32f);

            var scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollObj.layer = 5;
            scrollObj.transform.SetParent(boxObj.transform, false);
            scrollObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
            scrollObj.GetComponent<Image>().color = new Color(0.06f, 0.055f, 0.10f, 0.85f);
            var scrollRect = scrollObj.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 35f;

            var viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportObj.layer = 5;
            viewportObj.transform.SetParent(scrollObj.transform, false);
            var vRt = viewportObj.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = new Vector2(10f, 10f);
            vRt.offsetMax = new Vector2(-10f, -10f);

            var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.layer = 5;
            contentObj.transform.SetParent(viewportObj.transform, false);
            var cRt = contentObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0f, 0f);

            var cvlg = contentObj.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 12f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            var csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = cRt;
            scrollRect.viewport = vRt;

            var panelUI = modalObj.AddComponent<MinionMergePanelUI>();
            panelUI.SetupReferences(modalObj, cRt, closeBtnObj.GetComponent<Button>(), null, dbBtn, tTMP);

            Project_D.UI.SubCanvasPanelUtility.SetVisible(modalObj, false, Project_D.UI.UILayerOrder.NORMAL_PANEL);
            return panelUI;
        }
    }
}
