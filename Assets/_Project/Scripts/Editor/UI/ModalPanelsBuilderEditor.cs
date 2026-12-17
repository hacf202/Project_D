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
    /// Builder chuẩn Oak & Crimson Ribbon cho 4 modal:
    /// ShopPanel, RestSitePanel, GameOverPanel, VictoryPanel (kèm data mẫu & tự động wire script).
    /// </summary>
    public static class ModalPanelsBuilderEditor
    {
        private const string SHOP_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/ShopPanel.prefab";
        private const string REST_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/RestSitePanel.prefab";
        private const string GAMEOVER_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/GameOverPanel.prefab";
        private const string VICTORY_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/VictoryPanel.prefab";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";
        private const string ROBOTO_FONT_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";

        private static readonly Color COL_BACKDROP = new Color(0.03f, 0.03f, 0.06f, 0.78f);
        private static readonly Color COL_GOLD_TEXT = new Color(0.98f, 0.88f, 0.64f, 1f);
        private static readonly Color COL_INK_DARK = new Color(0.11f, 0.065f, 0.035f, 1f);
        private static readonly Color COL_DESC_INK = new Color(0.17f, 0.11f, 0.065f, 1f);
        private static readonly Color COL_CRIMSON = new Color(0.60f, 0.17f, 0.16f, 1f);
        private static readonly Color COL_GREEN_ACCENT = new Color(0.14f, 0.42f, 0.26f, 1f);
        private static readonly Color COL_CREAM_TEXT = new Color(0.98f, 0.95f, 0.88f, 1f);

        private static TMP_FontAsset _cachedFont;

        [MenuItem("Project_D/UI/Redesign Shop, RestSite, GameOver & Victory Panels", false, 56)]
        public static void RedesignAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ModalPanelsBuilder] Không thể chạy khi đang ở Play Mode.");
                return;
            }

            UiThemeFrameSyncEditor.EnsureFramesImported();

            GameObject shopPf = RebuildShopPanel();
            GameObject restPf = RebuildRestSitePanel();
            GameObject goPf = RebuildGameOverPanel();
            GameObject vicPf = RebuildVictoryPanel();

            SyncPrefabsToCanvasRootPath(GAME_CANVAS_PREFAB_PATH, shopPf, restPf, goPf, vicPf);

            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                SyncPrefabsToScene(INGAME_SCENE_PATH, shopPf, restPf, goPf, vicPf);
                SyncPrefabsToScene(SANDBOX_SCENE_PATH, shopPf, restPf, goPf, vicPf);
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ModalPanelsBuilder] Đã redesign và đồng bộ ShopPanel, RestSitePanel, GameOverPanel và VictoryPanel.");
        }

        private static GameObject RebuildShopPanel()
        {
            var root = CreateModalShell("ShopPanel", 880f, 960f, "CỬA HÀNG", out GameObject page, out CanvasGroup cg);
            try
            {
                // Top Souls Bar (nổi bật)
                TMP_Text soulsText = CreateSoulBalanceCard(page.transform, "120");

                // 4 Shop Items
                Button healBtn = CreateShopRow(page.transform, "Item_Heal", "Assets/_Project/Art/UI/Stats/Stat_HP.png", "Bình Máu Lớn", "Hồi ngay +40 HP cho Tướng", "20");
                Button dmgBtn = CreateShopRow(page.transform, "Item_Damage", "Assets/_Project/Art/UI/Upgrades/Buff_Damage.png", "Rèn Vũ Khí", "Tăng +5 Sát Thương cơ bản", "45");
                Button rateBtn = CreateShopRow(page.transform, "Item_FireRate", "Assets/_Project/Art/UI/Upgrades/Buff_FireRate.png", "Khai Hỏa Nhanh", "Tăng +20% Tốc Độ Bắn", "35");
                Button multiBtn = CreateShopRow(page.transform, "Item_MultiShot", "Assets/_Project/Art/UI/Upgrades/Buff_MultiShot.png", "Đạn Chùm", "Bắn thêm +1 viên đạn mỗi loạt", "60");

                // Leave Button
                Button leaveBtn = CreateFooterButton(root.transform.Find("Window"), "Btn_LeaveShop", "Rời Cửa Hàng", 320f);

                var ui = root.AddComponent<ShopUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("_panel").objectReferenceValue = root;
                so.FindProperty("_canvasGroup").objectReferenceValue = cg;
                so.FindProperty("_soulsBalanceText").objectReferenceValue = soulsText;
                so.FindProperty("_leaveShopButton").objectReferenceValue = leaveBtn;
                so.FindProperty("_healPotionButton").objectReferenceValue = healBtn;
                so.FindProperty("_damageButton").objectReferenceValue = dmgBtn;
                so.FindProperty("_fireRateButton").objectReferenceValue = rateBtn;
                so.FindProperty("_multiShotButton").objectReferenceValue = multiBtn;
                so.ApplyModifiedPropertiesWithoutUndo();

                SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.QUEUED_MODAL, cg);
                EnsureDir(SHOP_PREFAB_PATH);
                return PrefabUtility.SaveAsPrefabAsset(root, SHOP_PREFAB_PATH);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject RebuildRestSitePanel()
        {
            var root = CreateModalShell("RestSitePanel", 860f, 760f, "TRẠM NGHỈ NGƠI", out GameObject page, out CanvasGroup cg);
            try
            {
                // Current Souls Bar + Current HP card
                TMP_Text curSoulsTxt = CreateSoulBalanceCard(page.transform, "85");

                var hpCard = CreateCardBox(page.transform, "HealthCard", 88f);
                var hhlg = hpCard.AddComponent<HorizontalLayoutGroup>();
                hhlg.padding = new RectOffset(18, 18, 10, 10);
                hhlg.spacing = 14f;
                hhlg.childAlignment = TextAnchor.MiddleLeft;
                hhlg.childControlWidth = true;
                hhlg.childControlHeight = true;
                hhlg.childForceExpandWidth = false;
                hhlg.childForceExpandHeight = false;

                CreateIconBox(hpCard.transform, "Assets/_Project/Art/UI/Stats/Stat_HP.png", 62f, true);
                var hpTxt = CreateTmp(hpCard.transform, "PlayerHealthText", "Máu Hiện Tại: 720 / 960", 28, FontStyles.Bold, COL_INK_DARK);
                hpTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                // Option 1: Free Rest
                Button freeBtn = CreateRestOptionRow(page.transform, "Option_FreeRest", "Assets/_Project/Art/UI/Upgrades/Buff_HealthRegen.png", "Nghỉ Ngơi Bên Lửa Trại", "Hồi phục 30% Máu tối đa (Miễn Phí)", "Nghỉ Ngơi", false, out _);
                // Option 2: Full Heal Souls
                Button fullBtn = CreateRestOptionRow(page.transform, "Option_FullHeal", "Assets/_Project/Art/UI/Stats/Stat_HP.png", "Hiến Tế Linh Hồn", "Hồi phục 100% Máu tối đa ngay lập tức", "50", true, out TMP_Text costTxt);

                Button closeBtn = CreateFooterButton(root.transform.Find("Window"), "Btn_CloseRest", "Tiếp Tục", 280f);

                var ui = root.AddComponent<RestSiteUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("_panel").objectReferenceValue = root;
                so.FindProperty("_canvasGroup").objectReferenceValue = cg;
                so.FindProperty("_freeRestButton").objectReferenceValue = freeBtn;
                so.FindProperty("_fullHealSoulsButton").objectReferenceValue = fullBtn;
                so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
                so.FindProperty("_soulsCostText").objectReferenceValue = costTxt;
                so.FindProperty("_playerHealthText").objectReferenceValue = hpTxt;
                so.FindProperty("_currentSoulsText").objectReferenceValue = curSoulsTxt;
                so.ApplyModifiedPropertiesWithoutUndo();

                SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.QUEUED_MODAL, cg);
                EnsureDir(REST_PREFAB_PATH);
                return PrefabUtility.SaveAsPrefabAsset(root, REST_PREFAB_PATH);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject RebuildGameOverPanel()
        {
            var root = CreateModalShell("GameOverPanel", 820f, 680f, "THẤT BẠI", out GameObject page, out CanvasGroup cg);
            try
            {
                // Top Skull Emblem + Subtitle
                CreateCenterEmblem(page.transform, "Assets/_Project/Art/UI/HUD/Hud_Enemy.png", 108f);
                var sub = CreateTmp(page.transform, "Desc", "Hành trình đã dừng lại tại hầm ngục...", 26, FontStyles.Bold, COL_CRIMSON);
                sub.alignment = TextAlignmentOptions.Center;
                sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

                TMP_Text timeTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/HUD/Hud_WaveFilled.png", "Thời Gian Sống Sót", "04:32", COL_INK_DARK);
                TMP_Text lvTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/Stats/Stat_HP.png", "Cấp Độ Đạt Được", "Cấp 8", COL_CRIMSON);

                // 2 Footer Buttons
                Transform win = root.transform.Find("Window");
                var footer = new GameObject("FooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                footer.layer = 5;
                footer.transform.SetParent(win, false);
                footer.GetComponent<LayoutElement>().ignoreLayout = true;
                var frt = footer.GetComponent<RectTransform>();
                frt.anchorMin = new Vector2(0.5f, 0f);
                frt.anchorMax = new Vector2(0.5f, 0f);
                frt.pivot = new Vector2(0.5f, 0.5f);
                frt.anchoredPosition = new Vector2(0f, -6f);
                frt.sizeDelta = new Vector2(640f, 68f);
                var fhlg = footer.GetComponent<HorizontalLayoutGroup>();
                fhlg.spacing = 24f;
                fhlg.childAlignment = TextAnchor.MiddleCenter;
                fhlg.childControlWidth = false;
                fhlg.childControlHeight = false;

                Button restartBtn = CreateStandaloneButton(footer.transform, "Btn_Restart", "Chơi Lại", 280f, 64f);
                Button lobbyBtn = CreateStandaloneButton(footer.transform, "Btn_Lobby", "Về Sảnh", 280f, 64f);

                var ui = root.AddComponent<GameOverUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("_gameOverPanel").objectReferenceValue = root;
                so.FindProperty("_canvasGroup").objectReferenceValue = cg;
                so.FindProperty("_survivalTimeTextTMP").objectReferenceValue = timeTxt;
                so.FindProperty("_levelReachedTextTMP").objectReferenceValue = lvTxt;
                so.FindProperty("_restartButton").objectReferenceValue = restartBtn;
                so.FindProperty("_returnLobbyButton").objectReferenceValue = lobbyBtn;
                so.ApplyModifiedPropertiesWithoutUndo();

                SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.CRITICAL_OVERRIDE, cg);
                EnsureDir(GAMEOVER_PREFAB_PATH);
                return PrefabUtility.SaveAsPrefabAsset(root, GAMEOVER_PREFAB_PATH);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject RebuildVictoryPanel()
        {
            var root = CreateModalShell("VictoryPanel", 840f, 840f, "CHIẾN THẮNG!", out GameObject page, out CanvasGroup cg);
            try
            {
                CreateCenterEmblem(page.transform, "Assets/_Project/Art/UI/HUD/Hud_WaveFilled.png", 108f);
                var sub = CreateTmp(page.transform, "Desc", "Chinh phục thành công 13 tầng hầm ngục!", 26, FontStyles.Bold, COL_GREEN_ACCENT);
                sub.alignment = TextAlignmentOptions.Center;
                sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

                TMP_Text timeTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/HUD/Hud_WaveFilled.png", "Thời Gian Hoàn Thành", "12:45", COL_INK_DARK);
                TMP_Text lvTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/Stats/Stat_HP.png", "Cấp Độ Đạt Được", "Cấp 14", COL_INK_DARK);
                TMP_Text soulsTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/HUD/Hud_Soul.png", "Linh Hồn Thu Thập", "240", COL_CRIMSON);
                TMP_Text goldTxt = CreateSummaryStatCard(page.transform, "Assets/_Project/Art/UI/Upgrades/Buff_Damage.png", "Phần Thưởng Vàng", "+100 Vàng", COL_GREEN_ACCENT);

                Button lobbyBtn = CreateFooterButton(root.transform.Find("Window"), "Btn_LobbyVictory", "Về Sảnh", 300f);

                var ui = root.AddComponent<VictoryUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("_panel").objectReferenceValue = root;
                so.FindProperty("_canvasGroup").objectReferenceValue = cg;
                so.FindProperty("_timeSummaryText").objectReferenceValue = timeTxt;
                so.FindProperty("_levelSummaryText").objectReferenceValue = lvTxt;
                so.FindProperty("_soulsSummaryText").objectReferenceValue = soulsTxt;
                so.FindProperty("_goldRewardSummaryText").objectReferenceValue = goldTxt;
                so.FindProperty("_restartRunButton").objectReferenceValue = lobbyBtn;
                so.ApplyModifiedPropertiesWithoutUndo();

                SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.CRITICAL_OVERRIDE, cg);
                EnsureDir(VICTORY_PREFAB_PATH);
                return PrefabUtility.SaveAsPrefabAsset(root, VICTORY_PREFAB_PATH);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject CreateModalShell(string name, float w, float h, string ribbonTitle, out GameObject page, out CanvasGroup cg)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.layer = 5;
            StretchFull(root.GetComponent<RectTransform>());
            cg = root.GetComponent<CanvasGroup>();

            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.layer = 5;
            backdrop.transform.SetParent(root.transform, false);
            StretchFull(backdrop.GetComponent<RectTransform>());
            backdrop.GetComponent<Image>().color = COL_BACKDROP;

            var window = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            window.layer = 5;
            window.transform.SetParent(root.transform, false);
            var winRt = window.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.anchoredPosition = Vector2.zero;
            winRt.sizeDelta = new Vector2(w, h);
            ApplySliced(window.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("WoodFrame_Oak.png"), 0.20f);

            var wvlg = window.GetComponent<VerticalLayoutGroup>();
            wvlg.padding = new RectOffset(26, 26, 26, 26);
            wvlg.childControlWidth = true;
            wvlg.childControlHeight = true;
            wvlg.childForceExpandWidth = true;
            wvlg.childForceExpandHeight = true;

            page = new GameObject("ParchmentPage", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            page.layer = 5;
            page.transform.SetParent(window.transform, false);
            ApplySliced(page.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Page.png"), 0.25f);

            var pvlg = page.GetComponent<VerticalLayoutGroup>();
            pvlg.padding = new RectOffset(22, 22, 42, 34);
            pvlg.spacing = 14f;
            pvlg.childControlWidth = true;
            pvlg.childControlHeight = true;
            pvlg.childForceExpandWidth = true;
            pvlg.childForceExpandHeight = false;

            var ribbon = new GameObject("TitleRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ribbon.layer = 5;
            ribbon.transform.SetParent(window.transform, false);
            ribbon.GetComponent<LayoutElement>().ignoreLayout = true;
            var rRt = ribbon.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 6f);
            rRt.sizeDelta = new Vector2(640f, 84f);
            var rImg = ribbon.GetComponent<Image>();
            ApplySliced(rImg, UiThemeFrameSyncEditor.LoadFrameSprite("Ribbon_Crimson.png"), 0.25f);
            rImg.raycastTarget = false;

            var titleTmp = CreateTmp(ribbon.transform, "Title", ribbonTitle, 40, FontStyles.Bold, COL_GOLD_TEXT);
            titleTmp.alignment = TextAlignmentOptions.Center;
            var tRt = titleTmp.rectTransform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(44f, 12f);
            tRt.offsetMax = new Vector2(-44f, -4f);

            return root;
        }

        private static GameObject CreateCardBox(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            ApplySliced(go.GetComponent<Image>(), UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png"), 0.25f);
            return go;
        }

        private static TMP_Text CreateSoulBalanceCard(Transform parent, string sampleSouls)
        {
            var soulBar = CreateCardBox(parent, "SoulBalanceCard", 82f);
            var shlg = soulBar.AddComponent<HorizontalLayoutGroup>();
            shlg.padding = new RectOffset(20, 20, 10, 10);
            shlg.spacing = 10f;
            shlg.childAlignment = TextAnchor.MiddleLeft;
            shlg.childControlWidth = true;
            shlg.childControlHeight = true;
            shlg.childForceExpandWidth = false;
            shlg.childForceExpandHeight = false;

            var soulTitle = CreateTmp(soulBar.transform, "Label", "Linh Hồn Hiện Có:", 28, FontStyles.Bold, COL_INK_DARK);
            soulTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var soulsText = CreateTmp(soulBar.transform, "SoulsBalanceText", sampleSouls, 38, FontStyles.Bold, COL_CRIMSON);
            soulsText.alignment = TextAlignmentOptions.MidlineRight;
            soulsText.textWrappingMode = TextWrappingModes.NoWrap;
            var sLe = soulsText.gameObject.AddComponent<LayoutElement>();
            sLe.flexibleWidth = 0f;
            sLe.preferredHeight = 50f;

            CreateIconBox(soulBar.transform, "Assets/_Project/Art/UI/HUD/Hud_Soul.png", 48f, false);
            return soulsText;
        }

        private static void CreateCenterEmblem(Transform parent, string iconPath, float size)
        {
            var wrap = new GameObject("EmblemWrap", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            wrap.layer = 5;
            wrap.transform.SetParent(parent, false);
            wrap.GetComponent<LayoutElement>().preferredHeight = size + 6f;
            var hlg = wrap.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreateIconBox(wrap.transform, iconPath, size, true);
        }

        private static TMP_Text CreateSummaryStatCard(Transform parent, string iconPath, string label, string sampleValue, Color valueColor)
        {
            var card = CreateCardBox(parent, $"Stat_{label}", 76f);
            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 18, 8, 8);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreateIconBox(card.transform, iconPath, 54f, true);
            var lbl = CreateTmp(card.transform, "Label", label, 25, FontStyles.Bold, COL_DESC_INK);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var val = CreateTmp(card.transform, "Value", sampleValue, 28, FontStyles.Bold, valueColor);
            val.alignment = TextAlignmentOptions.MidlineRight;
            val.gameObject.AddComponent<LayoutElement>().preferredWidth = 200f;
            return val;
        }

        private static void CreateIconBox(Transform parent, string iconPath, float size, bool withBrassSocket)
        {
            var go = new GameObject("IconSocket", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            var le = go.GetComponent<LayoutElement>();
            le.minWidth = size;
            le.minHeight = size;
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            var img = go.GetComponent<Image>();
            Sprite iconSp = UiThemeFrameSyncEditor.LoadStatIcon(iconPath);
            if (withBrassSocket)
            {
                ApplySliced(img, UiThemeFrameSyncEditor.LoadFrameSprite("PortraitFrame_Brass.png"), 0.25f);
                var inner = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                inner.layer = 5;
                inner.transform.SetParent(go.transform, false);
                StretchFull(inner.GetComponent<RectTransform>(), 8f, 8f);
                var iImg = inner.GetComponent<Image>();
                iImg.sprite = iconSp;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }
            else
            {
                img.sprite = iconSp;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        private static Button CreateShopRow(Transform parent, string name, string iconPath, string title, string desc, string price)
        {
            var card = CreateCardBox(parent, name, 126f);
            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 16, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreateIconBox(card.transform, iconPath, 88f, true);

            var col = new GameObject("Info", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            col.layer = 5;
            col.transform.SetParent(card.transform, false);
            col.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = col.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateTmp(col.transform, "Title", title, 28, FontStyles.Bold, COL_INK_DARK).gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            CreateTmp(col.transform, "Desc", desc, 23, FontStyles.Bold, COL_DESC_INK).gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            return CreateSoulCostButton(card.transform, "BuyBtn", price, 160f, 64f, out _);
        }

        private static Button CreateRestOptionRow(Transform parent, string name, string iconPath, string title, string desc, string btnLabel, bool showSoulIcon, out TMP_Text btnTextComp)
        {
            var card = CreateCardBox(parent, name, 126f);
            var hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 16, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            CreateIconBox(card.transform, iconPath, 88f, true);

            var col = new GameObject("Info", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            col.layer = 5;
            col.transform.SetParent(card.transform, false);
            col.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = col.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateTmp(col.transform, "Title", title, 28, FontStyles.Bold, COL_INK_DARK).gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            CreateTmp(col.transform, "Desc", desc, 22, FontStyles.Bold, COL_DESC_INK).gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            if (showSoulIcon)
            {
                return CreateSoulCostButton(card.transform, "ActionBtn", btnLabel, 180f, 64f, out btnTextComp);
            }

            Button btn = CreateStandaloneButton(card.transform, "ActionBtn", btnLabel, 180f, 64f);
            btnTextComp = btn.GetComponentInChildren<TMP_Text>();
            return btn;
        }

        private static Button CreateSoulCostButton(Transform parent, string name, string price, float width, float height, out TMP_Text priceTmp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            var img = go.GetComponent<Image>();
            ApplySliced(img, UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png"), 0.25f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 8, 10);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            priceTmp = CreateTmp(go.transform, "Label", price, 28, FontStyles.Bold, COL_CREAM_TEXT);
            priceTmp.alignment = TextAlignmentOptions.Center;
            priceTmp.textWrappingMode = TextWrappingModes.NoWrap;
            HudVisualStyleHelper.ApplyTextStyle(priceTmp);
            var pLe = priceTmp.gameObject.AddComponent<LayoutElement>();
            pLe.flexibleWidth = 0f;
            pLe.preferredHeight = 36f;

            CreateIconBox(go.transform, "Assets/_Project/Art/UI/HUD/Hud_Soul.png", 32f, false);
            return btn;
        }

        private static Button CreateFooterButton(Transform windowTransform, string name, string label, float width)
        {
            var btn = CreateStandaloneButton(windowTransform, name, label, width, 64f);
            var le = btn.GetComponent<LayoutElement>() ?? btn.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            var rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            return btn;
        }

        private static Button CreateStandaloneButton(Transform parent, string name, string label, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;

            var img = go.GetComponent<Image>();
            ApplySliced(img, UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png"), 0.25f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateTmp(go.transform, "Text", label, 25, FontStyles.Bold, COL_CREAM_TEXT);
            txt.alignment = TextAlignmentOptions.Center;
            StretchFull(txt.rectTransform, 8f, 4f);
            return btn;
        }

        private static void SyncPrefabsToCanvasRootPath(string canvasPath, params GameObject[] prefabs)
        {
            if (!File.Exists(canvasPath)) return;
            var root = PrefabUtility.LoadPrefabContents(canvasPath);
            try
            {
                ReplacePanelsInCanvas(root.transform, prefabs);
                PrefabUtility.SaveAsPrefabAsset(root, canvasPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void SyncPrefabsToScene(string scenePath, params GameObject[] prefabs)
        {
            if (!File.Exists(scenePath)) return;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Canvas canvas = RunStatsPanelBuilderEditor.FindMainHudCanvasPublic();
            if (canvas != null)
            {
                ReplacePanelsInCanvas(canvas.transform, prefabs);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static void ReplacePanelsInCanvas(Transform canvasRoot, params GameObject[] prefabs)
        {
            for (int i = 0; i < prefabs.Length; i++)
            {
                GameObject pf = prefabs[i];
                if (pf == null) continue;
                Transform existing = FindChildRecursive(canvasRoot, pf.name);
                if (existing == null) continue;
                Transform parent = existing.parent;
                int sibling = existing.GetSiblingIndex();
                Object.DestroyImmediate(existing.gameObject);
                var inst = PrefabUtility.InstantiatePrefab(pf, parent) as GameObject;
                if (inst != null)
                {
                    inst.name = pf.name;
                    inst.transform.SetSiblingIndex(sibling);
                }
            }
        }

        private static void ApplySliced(Image img, Sprite sprite, float ppuMultiplier)
        {
            if (img == null || sprite == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = Color.white;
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
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            return tmp;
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

        private static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void EnsureDir(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
    }
}
