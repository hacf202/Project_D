using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Project_D.Dungeon.UI;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Editor Builder tách biệt phần dựng Prefab/UI của RunStatsPanel khỏi script runtime RunStatsPanelUI.
    /// Tạo sẵn Assets/_Project/Prefabs/UI/RunStatsPanel.prefab và gắn nút Btn_RunStats ở góc dưới phải HUD.
    /// </summary>
    public static class RunStatsPanelBuilderEditor
    {
        private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/RunStatsPanel.prefab";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";
        private const string ROBOTO_FONT_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";

        private static readonly Color COL_BACKDROP = new Color(0.03f, 0.03f, 0.06f, 0.78f);
        private static readonly Color COL_WINDOW_BG = new Color(0.42f, 0.27f, 0.16f, 1f);
        private static readonly Color COL_PARCHMENT_BG = new Color(0.92f, 0.85f, 0.70f, 1f);
        private static readonly Color COL_GOLD_BORDER = new Color(0.78f, 0.58f, 0.23f, 1f);
        private static readonly Color COL_GOLD_TEXT = new Color(0.98f, 0.88f, 0.64f, 1f);
        private static readonly Color COL_INK_DARK = new Color(0.20f, 0.125f, 0.07f, 1f);
        private static readonly Color COL_CRIMSON_ACCENT = new Color(0.60f, 0.17f, 0.16f, 1f);
        private static readonly Color COL_OFF_WHITE = new Color(0.96f, 0.94f, 0.89f, 1f);
        private static readonly Color COL_MUTED = new Color(0.42f, 0.32f, 0.22f, 1f);
        private static readonly Color COL_CARD_BG = new Color(0.86f, 0.78f, 0.62f, 1f);
        private static readonly Color COL_TILE_BG = new Color(0.86f, 0.78f, 0.62f, 1f);
        private static readonly Color COL_TAB_INACTIVE = new Color(0.57f, 0.47f, 0.35f, 1f);
        private static readonly Color COL_BTN_TRIGGER_BG = new Color(0.57f, 0.17f, 0.20f, 1f);
        private static readonly Color COL_BTN_CLOSE_BG = new Color(0.57f, 0.17f, 0.20f, 1f);
        private static readonly Color COL_BTN_CLOSE_BORDER = new Color(0.80f, 0.33f, 0.33f, 1f);

        private static TMP_FontAsset _cachedFont;

        public static GameObject RebuildRunStatsPanelPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RunStatsPanelBuilder] Không thể tạo Prefab khi đang ở Play Mode.");
                return null;
            }

            UiThemeFrameSyncEditor.EnsureFramesImported();

            string dir = Path.GetDirectoryName(PREFAB_PATH);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var tempRoot = new GameObject("TempRunStatsBuilder");
            try
            {
                GameObject panelObj = CreateRunStatsPanelHierarchy(tempRoot.transform);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(panelObj, PREFAB_PATH);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[RunStatsPanelBuilder] Đã tạo Prefab thành công: {PREFAB_PATH}");
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        public static void BuildInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RunStatsPanelBuilder] Không thể chỉnh Scene khi đang ở Play Mode.");
                return;
            }

            GameObject prefab = RebuildRunStatsPanelPrefab();
            if (prefab == null) return;

            Canvas canvas = FindMainHudCanvas();
            if (canvas == null)
            {
                Debug.LogError("[RunStatsPanelBuilder] Không tìm thấy HUD Canvas trong Scene hiện tại!");
                return;
            }

            AttachToCanvas(canvas, prefab);
            ApplyOakThemeToHud(canvas.transform);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            EditorSceneManager.SaveScene(canvas.gameObject.scene);
            Debug.Log($"[RunStatsPanelBuilder] Đã gắn RunStatsPanel & Btn_RunStats vào {canvas.gameObject.scene.name}.");
        }

        [MenuItem("Project_D/UI/Build & Sync RunStatsPanel", false, 51)]
        public static void BuildInDungeonScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[RunStatsPanelBuilder] Không thể chuyển Scene khi đang ở Play Mode.");
                return;
            }

            GameObject prefab = RebuildRunStatsPanelPrefab();
            if (prefab == null) return;

            SyncToGameCanvasPrefab(prefab);

            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                AttachToSceneFile(INGAME_SCENE_PATH, prefab);
                AttachToSceneFile(SANDBOX_SCENE_PATH, prefab);
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void SyncToGameCanvasPrefab(GameObject prefab)
        {
            if (!File.Exists(GAME_CANVAS_PREFAB_PATH) || prefab == null) return;
            var canvasRoot = PrefabUtility.LoadPrefabContents(GAME_CANVAS_PREFAB_PATH);
            try
            {
                AttachToCanvasRoot(canvasRoot.transform, prefab);
                ApplyOakThemeToHud(canvasRoot.transform);
                PrefabUtility.SaveAsPrefabAsset(canvasRoot, GAME_CANVAS_PREFAB_PATH);
                Debug.Log($"[RunStatsPanelBuilder] Đã đồng bộ vào {GAME_CANVAS_PREFAB_PATH}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(canvasRoot);
            }
        }

        private static void AttachToSceneFile(string scenePath, GameObject prefab)
        {
            if (!File.Exists(scenePath)) return;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Canvas canvas = FindMainHudCanvas();
            if (canvas == null) return;

            AttachToCanvas(canvas, prefab);
            ApplyOakThemeToHud(canvas.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[RunStatsPanelBuilder] Đã lưu {scenePath} kèm RunStatsPanel.");
        }

        public static void AttachPrefabToCanvasIfAvailable(Canvas canvas)
        {
            if (canvas == null) return;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefab == null) prefab = RebuildRunStatsPanelPrefab();
            if (prefab != null) AttachToCanvas(canvas, prefab);
        }

        private static void AttachToCanvas(Canvas canvas, GameObject prefab)
        {
            if (canvas == null || prefab == null) return;
            AttachToCanvasRoot(canvas.transform, prefab);
        }

        private static void AttachToCanvasRoot(Transform canvasRoot, GameObject prefab)
        {
            Transform existingPanel = FindChildRecursive(canvasRoot, "RunStatsPanel");
            if (existingPanel != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPanel.gameObject);
            }

            Transform existingTrigger = FindChildRecursive(canvasRoot, "Btn_RunStats");
            if (existingTrigger != null)
            {
                UnityEngine.Object.DestroyImmediate(existingTrigger.gameObject);
            }

            GameObject panelObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasRoot);
            panelObj.name = "RunStatsPanel";
            panelObj.transform.SetAsLastSibling();

            // Gắn Btn_RunStats vào RunHUDPanel / HUDPanel (cùng tầng với Btn_Settings) để chắc chắn hiển thị trên HUD
            Transform hudParent = FindChildRecursive(canvasRoot, "RunHUDPanel")
                ?? FindChildRecursive(canvasRoot, "HUDPanel")
                ?? canvasRoot;

            var btnGo = new GameObject("Btn_RunStats", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
            btnGo.layer = 5;
            btnGo.transform.SetParent(hudParent, false);
            btnGo.transform.SetAsLastSibling();

            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0f);
            btnRt.anchorMax = new Vector2(1f, 0f);
            btnRt.pivot = new Vector2(1f, 0f);
            btnRt.anchoredPosition = new Vector2(-24f, 26f);
            btnRt.sizeDelta = new Vector2(176f, 64f);

            var btnImg = btnGo.GetComponent<Image>();
            Sprite btnSprite = UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png");
            if (btnSprite != null)
            {
                ApplySlicedFrame(btnImg, btnSprite, COL_BTN_TRIGGER_BG, 0.25f);
                var oldOutline = btnGo.GetComponent<Outline>();
                if (oldOutline != null) UnityEngine.Object.DestroyImmediate(oldOutline);
            }
            else
            {
                btnImg.color = COL_BTN_TRIGGER_BG;
                var outline = btnGo.GetComponent<Outline>();
                outline.effectColor = COL_GOLD_BORDER;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            var triggerButton = btnGo.GetComponent<Button>();
            triggerButton.targetGraphic = btnImg;

            TMP_Text triggerTmp = CreateTmp(btnGo.transform, "Label", "Chỉ Số", 24, FontStyles.Bold, COL_GOLD_TEXT);
            triggerTmp.alignment = TextAlignmentOptions.Center;
            StretchFull(triggerTmp.rectTransform, 8f, 4f);

            var panelCtrl = panelObj.GetComponent<RunStatsPanelUI>();
            var so = new SerializedObject(panelCtrl);
            var triggerBtnProp = so.FindProperty("_triggerButton");
            var triggerTxtProp = so.FindProperty("_triggerText");
            if (triggerBtnProp != null) triggerBtnProp.objectReferenceValue = triggerButton;
            if (triggerTxtProp != null) triggerTxtProp.objectReferenceValue = triggerTmp;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(panelCtrl);

            EditorUtility.SetDirty(panelCtrl);
            EditorUtility.SetDirty(panelObj);
            EditorUtility.SetDirty(btnGo);
            Selection.activeGameObject = panelObj;
        }

        private static GameObject CreateRunStatsPanelHierarchy(Transform parent)
        {
            var root = new GameObject("RunStatsPanel", typeof(RectTransform), typeof(RunStatsPanelUI));
            root.layer = 5;
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());

            // Modal Root (container không nhận click; Backdrop là sibling nằm sau Window để click trong Window không bubble lên đóng panel)
            var modalRoot = new GameObject("RunStatsModalRoot", typeof(RectTransform));
            modalRoot.layer = 5;
            modalRoot.transform.SetParent(root.transform, false);
            StretchFull(modalRoot.GetComponent<RectTransform>());

            var backdropGo = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGo.layer = 5;
            backdropGo.transform.SetParent(modalRoot.transform, false);
            StretchFull(backdropGo.GetComponent<RectTransform>());

            var backdropImg = backdropGo.GetComponent<Image>();
            backdropImg.color = COL_BACKDROP;
            backdropImg.raycastTarget = true;

            var backdropBtn = backdropGo.GetComponent<Button>();
            backdropBtn.transition = Selectable.Transition.None;

            // Main Wood Frame Window
            var windowGo = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            windowGo.layer = 5;
            windowGo.transform.SetParent(modalRoot.transform, false);

            var winRt = windowGo.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.anchoredPosition = new Vector2(0f, -12f);
            winRt.sizeDelta = new Vector2(936f, 1210f);

            var winImg = windowGo.GetComponent<Image>();
            ApplySlicedFrame(winImg, UiThemeFrameSyncEditor.LoadFrameSprite("WoodFrame_Oak.png"), COL_WINDOW_BG, 0.20f);
            winImg.raycastTarget = true;

            var vlg = windowGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(26, 26, 26, 26);
            vlg.spacing = 0f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            // Inner Cream Parchment Page
            var pageGo = new GameObject("ParchmentPage", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            pageGo.layer = 5;
            pageGo.transform.SetParent(windowGo.transform, false);
            pageGo.GetComponent<LayoutElement>().flexibleHeight = 1f;
            ApplySlicedFrame(pageGo.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Page.png"), COL_PARCHMENT_BG, 0.25f);

            var pvlg = pageGo.GetComponent<VerticalLayoutGroup>();
            pvlg.padding = new RectOffset(22, 22, 24, 22);
            pvlg.spacing = 12f;
            pvlg.childControlWidth = true;
            pvlg.childControlHeight = true;
            pvlg.childForceExpandWidth = true;
            pvlg.childForceExpandHeight = false;

            // 1. Overlapping Crimson Title Ribbon (child of Window with LayoutElement.ignoreLayout = true)
            TMP_Text floorText = BuildTitleRibbon(windowGo.transform);

            // 2. Overlapping Bookmark Tabs (positioned along top edge of Window)
            BuildTabs(windowGo.transform, out Button[] tabButtons, out Image[] tabImages, out Outline[] tabOutlines, out TMP_Text[] tabTexts);

            // 3. Profile Strip inside ParchmentPage
            BuildProfileStrip(
                pageGo.transform,
                out Image portraitBorder,
                out Image portraitImg,
                out TMP_Text monogramText,
                out TMP_Text nameText,
                out TMP_Text subText,
                out TMP_Text extraText);

            // 4. Stats Medallion Plaques (2 rows x 4 chips)
            BuildStatsGrid(pageGo.transform, out TMP_Text[] statLabels, out TMP_Text[] statValues);

            // 5. Buff Header + ScrollView + Templates
            TMP_Text buffHeaderText = BuildBuffSectionHeader(pageGo.transform);
            BuildBuffScrollView(
                pageGo.transform,
                out ScrollRect scrollRect,
                out Transform content,
                out TMP_Text emptyStateText,
                out RunStatsBuffRowItem buffRowTemplate,
                out TMP_Text dividerTemplate);

            // 6. Overlapping 3D Crimson Close Button at bottom of Window
            Button closeBtn = BuildFooterCloseButton(windowGo.transform);

            SubCanvasPanelUtility.SetVisible(modalRoot, false, UILayerOrder.NORMAL_PANEL);

            var ui = root.GetComponent<RunStatsPanelUI>();
            ui.Configure(
                null,
                null,
                modalRoot,
                backdropBtn,
                closeBtn,
                floorText,
                tabButtons,
                tabImages,
                tabOutlines,
                tabTexts,
                portraitBorder,
                portraitImg,
                monogramText,
                nameText,
                subText,
                extraText,
                statLabels,
                statValues,
                buffHeaderText,
                scrollRect,
                content,
                emptyStateText,
                buffRowTemplate,
                dividerTemplate);
            ui.SetTabSprites(
                UiThemeFrameSyncEditor.LoadFrameSprite("Tab_Parchment_Active.png"),
                UiThemeFrameSyncEditor.LoadFrameSprite("Tab_Oak_Inactive.png"));

            return root;
        }

        private static TMP_Text BuildTitleRibbon(Transform windowTransform)
        {
            var ribbonGo = new GameObject("TitleRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ribbonGo.layer = 5;
            ribbonGo.transform.SetParent(windowTransform, false);
            ribbonGo.GetComponent<LayoutElement>().ignoreLayout = true;

            var rRt = ribbonGo.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 76f);
            rRt.sizeDelta = new Vector2(720f, 76f);

            var rImg = ribbonGo.GetComponent<Image>();
            ApplySlicedFrame(rImg, UiThemeFrameSyncEditor.LoadFrameSprite("Ribbon_Crimson.png"), COL_BTN_CLOSE_BG, 0.25f);
            rImg.raycastTarget = false;

            var titleTmp = CreateTmp(ribbonGo.transform, "Title", "CHỈ SỐ & BUFF", 34, FontStyles.Bold, COL_GOLD_TEXT);
            titleTmp.alignment = TextAlignmentOptions.Center;
            var tRt = titleTmp.rectTransform;
            tRt.anchorMin = new Vector2(0f, 0.35f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(44f, 0f);
            tRt.offsetMax = new Vector2(-44f, -4f);

            var floorTmp = CreateTmp(ribbonGo.transform, "Floor", "Tầng 1 · 0 Linh Hồn", 20, FontStyles.Bold, COL_OFF_WHITE);
            floorTmp.alignment = TextAlignmentOptions.Center;
            var fRt = floorTmp.rectTransform;
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0.42f);
            fRt.offsetMin = new Vector2(44f, 6f);
            fRt.offsetMax = new Vector2(-44f, 0f);
            return floorTmp;
        }

        private static void BuildTabs(
            Transform windowTransform,
            out Button[] tabButtons,
            out Image[] tabImages,
            out Outline[] tabOutlines,
            out TMP_Text[] tabTexts)
        {
            tabButtons = new Button[3];
            tabImages = new Image[3];
            tabOutlines = new Outline[3];
            tabTexts = new TMP_Text[3];

            var tabsGo = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            tabsGo.layer = 5;
            tabsGo.transform.SetParent(windowTransform, false);
            tabsGo.GetComponent<LayoutElement>().ignoreLayout = true;

            var tRt = tabsGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 0f);
            tRt.anchoredPosition = new Vector2(0f, -6f);
            tRt.sizeDelta = new Vector2(-72f, 54f);

            var hlg = tabsGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Sprite tabInactiveSprite = UiThemeFrameSyncEditor.LoadFrameSprite("Tab_Oak_Inactive.png");
            string[] defaultNames = { "Witchhunter", "Lính 1", "Lính 2" };
            for (int i = 0; i < 3; i++)
            {
                var tabGo = new GameObject($"Tab_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                tabGo.layer = 5;
                tabGo.transform.SetParent(tabsGo.transform, false);

                var img = tabGo.GetComponent<Image>();
                ApplySlicedFrame(img, tabInactiveSprite, COL_TAB_INACTIVE, 0.25f);

                var btn = tabGo.GetComponent<Button>();
                btn.targetGraphic = img;

                var txt = CreateTmp(tabGo.transform, "Label", defaultNames[i], 23, FontStyles.Bold, COL_OFF_WHITE);
                txt.alignment = TextAlignmentOptions.Center;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.overflowMode = TextOverflowModes.Ellipsis;
                StretchFull(txt.rectTransform, 10f, 4f);

                tabButtons[i] = btn;
                tabImages[i] = img;
                tabOutlines[i] = null;
                tabTexts[i] = txt;
            }
        }

        private static void BuildProfileStrip(
            Transform parent,
            out Image portraitBorder,
            out Image portraitImg,
            out TMP_Text monogramText,
            out TMP_Text nameText,
            out TMP_Text subText,
            out TMP_Text extraText)
        {
            var cardGo = new GameObject("ProfileStrip", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            cardGo.layer = 5;
            cardGo.transform.SetParent(parent, false);
            var cardLe = cardGo.GetComponent<LayoutElement>();
            cardLe.preferredHeight = 120f;
            cardLe.flexibleHeight = 0f;
            ApplySlicedFrame(cardGo.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png"), COL_CARD_BG, 0.25f);

            var hlg = cardGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 16, 12, 12);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var borderGo = new GameObject("PortraitSocket", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            borderGo.layer = 5;
            borderGo.transform.SetParent(cardGo.transform, false);
            var bLe = borderGo.GetComponent<LayoutElement>();
            bLe.preferredWidth = 94f;
            bLe.preferredHeight = 94f;
            portraitBorder = borderGo.GetComponent<Image>();
            ApplySlicedFrame(portraitBorder, UiThemeFrameSyncEditor.LoadFrameSprite("PortraitFrame_Brass.png"), new Color(0.24f, 0.17f, 0.13f, 1f), 0.25f);

            var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pGo.layer = 5;
            pGo.transform.SetParent(borderGo.transform, false);
            StretchFull(pGo.GetComponent<RectTransform>(), 8f, 8f);
            portraitImg = pGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;

            monogramText = CreateTmp(borderGo.transform, "Monogram", "H", 30, FontStyles.Bold, COL_GOLD_TEXT);
            monogramText.alignment = TextAlignmentOptions.Center;
            StretchFull(monogramText.rectTransform, 6f, 6f);

            var infoGo = new GameObject("InfoCol", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            infoGo.layer = 5;
            infoGo.transform.SetParent(cardGo.transform, false);
            infoGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var ivlg = infoGo.GetComponent<VerticalLayoutGroup>();
            ivlg.spacing = 4f;
            ivlg.childControlWidth = true;
            ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;

            nameText = CreateTmp(infoGo.transform, "Name", "Tướng Chính", 30, FontStyles.Bold, COL_INK_DARK);
            nameText.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            subText = CreateTmp(infoGo.transform, "Sub", "Tier 1", 23, FontStyles.Bold, COL_CRIMSON_ACCENT);
            subText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

            extraText = CreateTmp(infoGo.transform, "Extra", "", 21, FontStyles.Normal, COL_MUTED);
            extraText.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
        }

        private static void BuildStatsGrid(Transform parent, out TMP_Text[] statLabels, out TMP_Text[] statValues)
        {
            statLabels = new TMP_Text[RunStatsPanelUI.STAT_TILE_COUNT];
            statValues = new TMP_Text[RunStatsPanelUI.STAT_TILE_COUNT];

            var gridGo = new GameObject("StatsGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            gridGo.layer = 5;
            gridGo.transform.SetParent(parent, false);
            var gridLe = gridGo.GetComponent<LayoutElement>();
            gridLe.preferredHeight = 216f;
            gridLe.flexibleHeight = 0f;

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(202f, 102f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            Sprite cardSprite = UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png");
            string[] statIconPaths =
            {
                "Assets/_Project/Art/UI/Stats/Stat_HP.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_Damage.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_FireRate.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_MoveSpeed.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_MultiShot.png",
                "Assets/_Project/Art/UI/Stats/Stat_Range.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_Magnet.png",
                "Assets/_Project/Art/UI/Upgrades/Buff_HealthRegen.png"
            };

            for (int i = 0; i < RunStatsPanelUI.STAT_TILE_COUNT; i++)
            {
                var tileGo = new GameObject($"StatTile_{i}", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
                tileGo.layer = 5;
                tileGo.transform.SetParent(gridGo.transform, false);
                ApplySlicedFrame(tileGo.GetComponent<Image>(), cardSprite, COL_TILE_BG, 0.25f);

                var tvlg = tileGo.GetComponent<VerticalLayoutGroup>();
                tvlg.padding = new RectOffset(10, 10, 10, 8);
                tvlg.spacing = 4f;
                tvlg.childAlignment = TextAnchor.MiddleLeft;
                tvlg.childControlWidth = true;
                tvlg.childControlHeight = true;
                tvlg.childForceExpandWidth = true;
                tvlg.childForceExpandHeight = false;

                var topRowGo = new GameObject("Top", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                topRowGo.layer = 5;
                topRowGo.transform.SetParent(tileGo.transform, false);
                topRowGo.GetComponent<LayoutElement>().preferredHeight = 36f;

                var thlg = topRowGo.GetComponent<HorizontalLayoutGroup>();
                thlg.spacing = 8f;
                thlg.childAlignment = TextAnchor.MiddleLeft;
                thlg.childControlWidth = true;
                thlg.childControlHeight = true;
                thlg.childForceExpandWidth = false;

                Sprite iconSprite = i < statIconPaths.Length ? UiThemeFrameSyncEditor.LoadStatIcon(statIconPaths[i]) : null;
                if (iconSprite != null)
                {
                    var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                    iconGo.layer = 5;
                    iconGo.transform.SetParent(topRowGo.transform, false);
                    var iconLe = iconGo.GetComponent<LayoutElement>();
                    iconLe.preferredWidth = 30f;
                    iconLe.preferredHeight = 30f;
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = iconSprite;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                var val = CreateTmp(topRowGo.transform, "Value", "0", 24, FontStyles.Bold, COL_INK_DARK);
                val.alignment = TextAlignmentOptions.MidlineLeft;
                val.textWrappingMode = TextWrappingModes.NoWrap;
                val.enableAutoSizing = true;
                val.fontSizeMin = 18;
                val.fontSizeMax = 25;
                val.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                var lbl = CreateTmp(tileGo.transform, "Label", "Chỉ số", 19, FontStyles.Normal, COL_MUTED);
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 15;
                lbl.fontSizeMax = 19;
                lbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

                statLabels[i] = lbl;
                statValues[i] = val;
            }
        }

        private static TMP_Text BuildBuffSectionHeader(Transform parent)
        {
            var hdrGo = new GameObject("BuffSectionHeader", typeof(RectTransform), typeof(LayoutElement));
            hdrGo.layer = 5;
            hdrGo.transform.SetParent(parent, false);
            var hdrLe = hdrGo.GetComponent<LayoutElement>();
            hdrLe.preferredHeight = 38f;
            hdrLe.flexibleHeight = 0f;

            var tmp = CreateTmp(hdrGo.transform, "Title", "NỘI TẠI & BUFF", 25, FontStyles.Bold, COL_CRIMSON_ACCENT);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            StretchFull(tmp.rectTransform);
            return tmp;
        }

        private static void BuildBuffScrollView(
            Transform parent,
            out ScrollRect scrollRect,
            out Transform content,
            out TMP_Text emptyStateText,
            out RunStatsBuffRowItem buffRowTemplate,
            out TMP_Text dividerTemplate)
        {
            var scrollGo = new GameObject("BuffScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.layer = 5;
            scrollGo.transform.SetParent(parent, false);

            var le = scrollGo.GetComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = 260f;

            scrollGo.GetComponent<Image>().color = Color.clear;

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.layer = 5;
            viewportGo.transform.SetParent(scrollGo.transform, false);
            StretchFull(viewportGo.GetComponent<RectTransform>(), 8f, 8f);
            var vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = Color.clear;
            vpImg.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.layer = 5;
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var cvlg = contentGo.GetComponent<VerticalLayoutGroup>();
            cvlg.padding = new RectOffset(4, 4, 4, 8);
            cvlg.spacing = 10f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportGo.GetComponent<RectTransform>();
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            content = contentGo.transform;

            emptyStateText = CreateTmp(content, "EmptyState", "Chưa có buff nào trong lượt chơi này.", 24, FontStyles.Italic, COL_MUTED);
            emptyStateText.alignment = TextAlignmentOptions.Center;
            emptyStateText.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            emptyStateText.gameObject.SetActive(false);

            dividerTemplate = BuildDividerTemplate(content);
            buffRowTemplate = BuildBuffRowTemplate(content);
        }

        private static TMP_Text BuildDividerTemplate(Transform content)
        {
            var tmp = CreateTmp(content, "DividerTemplate", "NỘI TẠI", 22, FontStyles.Bold, COL_CRIMSON_ACCENT);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            tmp.gameObject.SetActive(false);
            return tmp;
        }

        private static RunStatsBuffRowItem BuildBuffRowTemplate(Transform content)
        {
            var go = new GameObject("BuffRowTemplate", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(RunStatsBuffRowItem));
            go.layer = 5;
            go.transform.SetParent(content, false);
            ApplySlicedFrame(go.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png"), COL_TILE_BG, 0.25f);

            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 14, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var barGo = new GameObject("Accent", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            barGo.layer = 5;
            barGo.transform.SetParent(go.transform, false);
            var barLe = barGo.GetComponent<LayoutElement>();
            barLe.preferredWidth = 6f;
            barLe.minHeight = 44f;

            var sockGo = new GameObject("IconSocket", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            sockGo.layer = 5;
            sockGo.transform.SetParent(go.transform, false);
            var sLe = sockGo.GetComponent<LayoutElement>();
            sLe.preferredWidth = 58f;
            sLe.preferredHeight = 58f;
            ApplySlicedFrame(sockGo.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("PortraitFrame_Brass.png"), new Color(0.24f, 0.17f, 0.13f, 1f), 0.25f);

            var imgGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            imgGo.layer = 5;
            imgGo.transform.SetParent(sockGo.transform, false);
            StretchFull(imgGo.GetComponent<RectTransform>(), 7f, 7f);
            var iconImg = imgGo.GetComponent<Image>();
            iconImg.preserveAspect = true;

            var textColGo = new GameObject("TextCol", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textColGo.layer = 5;
            textColGo.transform.SetParent(go.transform, false);
            textColGo.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var tvlg = textColGo.GetComponent<VerticalLayoutGroup>();
            tvlg.spacing = 4f;
            tvlg.childControlWidth = true;
            tvlg.childControlHeight = true;
            tvlg.childForceExpandWidth = true;
            tvlg.childForceExpandHeight = false;

            var topRowGo = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            topRowGo.layer = 5;
            topRowGo.transform.SetParent(textColGo.transform, false);
            var thlg = topRowGo.GetComponent<HorizontalLayoutGroup>();
            thlg.spacing = 8f;
            thlg.childAlignment = TextAnchor.MiddleLeft;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = false;

            var titleTmp = CreateTmp(topRowGo.transform, "Title", "Buff Title", 24, FontStyles.Bold, COL_INK_DARK);
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badgeGo.layer = 5;
            badgeGo.transform.SetParent(topRowGo.transform, false);
            var badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = 140f;
            badgeLe.preferredHeight = 32f;
            var badgeBg = badgeGo.GetComponent<Image>();

            var badgeTmp = CreateTmp(badgeGo.transform, "Text", "x1", 19, FontStyles.Bold, COL_GOLD_TEXT);
            badgeTmp.alignment = TextAlignmentOptions.Center;
            StretchFull(badgeTmp.rectTransform, 6f, 2f);

            var descTmp = CreateTmp(textColGo.transform, "Desc", "Description", 22, FontStyles.Normal, COL_MUTED);
            descTmp.alignment = TextAlignmentOptions.TopLeft;
            descTmp.textWrappingMode = TextWrappingModes.Normal;

            var rowItem = go.GetComponent<RunStatsBuffRowItem>();
            rowItem.Configure(
                barGo.GetComponent<Image>(),
                sockGo,
                iconImg,
                titleTmp,
                badgeGo,
                badgeBg,
                badgeTmp,
                descTmp);

            go.SetActive(false);
            return rowItem;
        }

        private static Button BuildFooterCloseButton(Transform windowTransform)
        {
            var closeGo = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.layer = 5;
            closeGo.transform.SetParent(windowTransform, false);
            closeGo.GetComponent<LayoutElement>().ignoreLayout = true;

            var rt = closeGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(300f, 64f);

            var img = closeGo.GetComponent<Image>();
            ApplySlicedFrame(img, UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png"), COL_BTN_CLOSE_BG, 0.25f);

            var closeButton = closeGo.GetComponent<Button>();
            closeButton.targetGraphic = img;

            var txt = CreateTmp(closeGo.transform, "Text", "Đóng", 28, FontStyles.Bold, COL_OFF_WHITE);
            txt.alignment = TextAlignmentOptions.Center;
            StretchFull(txt.rectTransform);
            return closeButton;
        }

        public static void ApplyOakThemeToHud(Transform canvasRoot)
        {
            if (canvasRoot == null) return;
            UiThemeFrameSyncEditor.EnsureFramesImported();

            Sprite barFrame = UiThemeFrameSyncEditor.LoadFrameSprite("HudBar_OakFrame.png");
            Sprite hpFill = UiThemeFrameSyncEditor.LoadFrameSprite("HudBar_Fill_HP.png");
            Sprite expFill = UiThemeFrameSyncEditor.LoadFrameSprite("HudBar_Fill_EXP.png");

            ApplyBarSprite(FindChildRecursive(canvasRoot, "HPBar_BG"), barFrame, Image.Type.Sliced, 0.25f);
            ApplyBarSprite(FindChildRecursive(canvasRoot, "HPBar_Fill"), hpFill, Image.Type.Filled, 1f);
            ApplyBarSprite(FindChildRecursive(canvasRoot, "ExpBar_BG"), barFrame, Image.Type.Sliced, 0.25f);
            ApplyBarSprite(FindChildRecursive(canvasRoot, "ExpBar_Fill"), expFill, Image.Type.Filled, 1f);
        }

        private static void ApplyBarSprite(Transform target, Sprite sprite, Image.Type imageType, float ppuMultiplier)
        {
            if (target == null || sprite == null) return;
            var img = target.GetComponent<Image>();
            if (img == null) return;
            img.sprite = sprite;
            img.type = imageType;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            if (imageType == Image.Type.Sliced) img.color = Color.white;
        }

        private static void ApplySlicedFrame(Image img, Sprite sprite, Color fallbackColor = default, float ppuMultiplier = 0.25f)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMultiplier;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor.a > 0f ? fallbackColor : Color.white;
            }
        }

        private static Canvas FindMainHudCanvas()
        {
            var hudCtrl = UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hudCtrl != null)
            {
                var c = hudCtrl.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

            var runHud = UnityEngine.Object.FindAnyObjectByType<RunHUD>(FindObjectsInactive.Include);
            if (runHud != null)
            {
                var c = runHud.GetComponentInParent<Canvas>();
                if (c != null) return c;
            }

            return UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static TMP_Text CreateTmp(Transform parent, string name, string text, int size, FontStyles style, Color color)
        {
            if (_cachedFont == null)
            {
                _cachedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontReplacementEditor.PRIMARY_SDF_PATH)
                           ?? FontReplacementEditor.EnsurePrimarySdfAsset()
                           ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ROBOTO_FONT_PATH);
                if (_cachedFont == null) _cachedFont = TMP_Settings.defaultFontAsset;
            }

            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_cachedFont != null) tmp.font = _cachedFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            return tmp;
        }

        private static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
