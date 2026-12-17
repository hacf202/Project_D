using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

namespace Project_D.UI.Settings
{
    public static class SettingsPanelBuilderEditor
    {
        private const string ENLARGED_VERSION_KEY = "SettingsPanel_OakCrimson_UI_v13";

        private const string ROBOTO_FONT_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";
        private const string SEGOE_FONT_PATH = "Assets/_Project/Fonts/SegoeUI SDF.asset";

        // Unified Oak & Crimson Pixel-Art RPG Palette
        private static readonly Color COL_SCRIM = new Color(0.04f, 0.03f, 0.05f, 0.88f);
        private static readonly Color COL_OAK_FRAME = new Color(0.46f, 0.30f, 0.18f, 1f);
        private static readonly Color COL_HEADER_OAK = new Color(0.32f, 0.19f, 0.12f, 1f);
        private static readonly Color COL_PARCHMENT = new Color(0.92f, 0.86f, 0.72f, 1f);
        private static readonly Color COL_CARD_PARCHMENT = new Color(0.86f, 0.78f, 0.62f, 1f);
        private static readonly Color COL_MAP_WELL = new Color(0.16f, 0.11f, 0.08f, 0.96f);
        private static readonly Color COL_CRIMSON = new Color(0.70f, 0.17f, 0.21f, 1f);
        private static readonly Color COL_GREEN_BTN = new Color(0.22f, 0.58f, 0.32f, 1f);
        private static readonly Color COL_GOLD_TEXT = new Color(1.00f, 0.90f, 0.45f, 1f);
        private static readonly Color COL_CREAM_TEXT = new Color(0.97f, 0.94f, 0.85f, 1f);
        private static readonly Color COL_INK = new Color(0.20f, 0.13f, 0.09f, 1f);
        private static readonly Color COL_GOLD_FILL = new Color(0.88f, 0.66f, 0.20f, 1f);
        private static readonly Color COL_TEAL_FILL = new Color(0.24f, 0.66f, 0.58f, 1f);
        private static readonly Color COL_SWITCH_ON = new Color(0.22f, 0.64f, 0.34f, 1f);
        private static readonly Color COL_SWITCH_OFF = new Color(0.30f, 0.22f, 0.17f, 1f);
        private static readonly Color COL_BORDER_DARK = new Color(0.26f, 0.16f, 0.10f, 0.95f);

        private static TMP_FontAsset _cachedFont;

        public static void RebuildSettingsPanelPrefabDirectly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SettingsPanelBuilder] Không thể tạo Prefab trong Play Mode. Vui lòng dừng game trước!");
                return;
            }

            string prefabPath = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";
            string dir = System.IO.Path.GetDirectoryName(prefabPath);
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            var tempRoot = new GameObject("TempSettingsPanelBuilder");
            try
            {
                var panelObj = CreateSettingsPanelHierarchy(tempRoot.transform);
                PrefabUtility.SaveAsPrefabAsset(panelObj, prefabPath);
                Debug.Log("<color=#00FF66><b>[SettingsPanelBuilder]</b></color> ĐÃ TẠO VÀ LƯU PREFAB MỚI (DARK DUNGEON): " + prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(tempRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var canvas = FindMainHudCanvas();
            if (canvas != null)
            {
                var sp = canvas.GetComponentInChildren<SettingsPanelUI>(true);
                if (sp != null)
                {
                    EnsureSettingsButtonOnHUD(canvas.transform, sp);
                    sp.AutoFindReferences();
                    EditorUtility.SetDirty(sp.gameObject);
                }
            }
        }

        [MenuItem("Project_D/UI/Build & Sync SettingsPanel", false, 50)]
        public static void GenerateSettingsPanelInScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SettingsPanelBuilder] Không thể tạo GameObject trong Scene khi đang ở Play Mode!");
                return;
            }

            RebuildSettingsPanelPrefabDirectly();

            var canvas = FindMainHudCanvas();
            if (canvas == null)
            {
                var canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasObj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObj.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.matchWidthOrHeight = 0.5f;
            }

            Transform targetParent = FindPopupParentInCanvas(canvas.transform);
            Transform existing = FindChildRecursive(canvas.transform, "SettingsPanel");
            if (existing != null)
            {
                targetParent = existing.parent;
                Object.DestroyImmediate(existing.gameObject);
            }

            string prefabPath = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject panelObj;
            if (prefabAsset != null)
            {
                panelObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, targetParent);
                panelObj.name = "SettingsPanel";
            }
            else
            {
                panelObj = CreateSettingsPanelHierarchy(targetParent);
            }

            EnsureSettingsPanelRenderOrder(canvas.transform, panelObj.transform);
            EnsureSettingsButtonOnHUD(canvas.transform, panelObj.GetComponent<SettingsPanelUI>());
            Selection.activeGameObject = panelObj;
            EditorUtility.SetDirty(panelObj);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelObj.scene);

            SyncSettingsPanelHierarchyAndPrefab();

            Debug.Log("<color=#00E5FF><b>[SettingsPanelBuilder]</b></color> Đã tạo SettingsPanel mới chuẩn Dark Dungeon!");
        }

        public static void SyncSettingsPanelHierarchyAndPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SettingsPanelSync] Không thể đồng bộ Prefab khi đang ở Play Mode!");
                return;
            }

            var canvas = FindMainHudCanvas();
            if (canvas == null)
            {
                Debug.LogError("[SettingsPanelSync] Không tìm thấy Canvas trong Scene!");
                return;
            }

            Transform spTransform = FindChildRecursive(canvas.transform, "SettingsPanel");
            if (spTransform == null)
            {
                Debug.LogError("[SettingsPanelSync] Không tìm thấy SettingsPanel trong Canvas!");
                return;
            }

            var sp = spTransform.gameObject;
            string prefabPath = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";

            string dir = System.IO.Path.GetDirectoryName(prefabPath);
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(sp))
            {
                PrefabUtility.ApplyPrefabInstance(sp, InteractionMode.AutomatedAction);
                Debug.Log("<color=#00FF66><b>[SettingsPanelSync]</b></color> Đã Apply toàn bộ Overrides từ Hierarchy vào Prefab: " + prefabPath);
            }
            else
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(sp, prefabPath, InteractionMode.AutomatedAction);
                Debug.Log("<color=#00FF66><b>[SettingsPanelSync]</b></color> Đã Lưu và Kết nối Hierarchy vào Prefab: " + prefabPath);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(canvas.gameObject))
            {
                PrefabUtility.ApplyPrefabInstance(canvas.gameObject, InteractionMode.AutomatedAction);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sp.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            Debug.Log("<color=#00FF66><b>[SettingsPanelSync]</b></color> ĐÃ HOÀN TẤT ĐỒNG BỘ 100%: SettingsPanel (Hierarchy) == SettingsPanel.prefab");
        }

        public static void SyncPrefabToSceneHierarchy()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SettingsPanelSync] Không thể đồng bộ Prefab khi đang ở Play Mode!");
                return;
            }

            var canvas = FindMainHudCanvas();
            if (canvas == null)
            {
                Debug.LogError("[SettingsPanelSync] Không tìm thấy Canvas trong Scene!");
                return;
            }

            string prefabPath = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefabAsset == null)
            {
                Debug.LogError("[SettingsPanelSync] Không tìm thấy Prefab tại: " + prefabPath);
                return;
            }

            Transform existing = FindChildRecursive(canvas.transform, "SettingsPanel");
            Transform targetParent = existing != null ? existing.parent : FindPopupParentInCanvas(canvas.transform);
            int siblingIndex = existing != null ? existing.GetSiblingIndex() : -1;
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var panelObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, targetParent);
            panelObj.name = "SettingsPanel";
            if (siblingIndex >= 0)
            {
                panelObj.transform.SetSiblingIndex(siblingIndex);
            }
            EnsureSettingsPanelRenderOrder(canvas.transform, panelObj.transform);

            var spUI = panelObj.GetComponent<SettingsPanelUI>();
            if (spUI != null)
            {
                EnsureSettingsButtonOnHUD(canvas.transform, spUI);
                spUI.AutoFindReferences();
                EditorUtility.SetDirty(panelObj);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(canvas.gameObject))
            {
                PrefabUtility.ApplyPrefabInstance(canvas.gameObject, InteractionMode.AutomatedAction);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panelObj.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

            Debug.Log("<color=#00FF66><b>[SettingsPanelSync]</b></color> ĐÃ CẬP NHẬT SETTINGSPANEL TRONG SCENE HOÀN TOÀN TỪ PREFAB!");
        }

        public static void SyncDirectlyToGameCanvasPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SettingsPanelSync] Không thể đồng bộ Prefab khi đang ở Play Mode!");
                return;
            }

            string canvasPrefabPath = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
            string settingsPrefabPath = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";
            if (!System.IO.File.Exists(canvasPrefabPath) || !System.IO.File.Exists(settingsPrefabPath)) return;

            var canvasRoot = PrefabUtility.LoadPrefabContents(canvasPrefabPath);
            try
            {
                var settingsAsset = AssetDatabase.LoadAssetAtPath<GameObject>(settingsPrefabPath);
                if (settingsAsset == null) return;

                Transform oldSettings = FindChildRecursive(canvasRoot.transform, "SettingsPanel");
                Transform targetParent = oldSettings != null ? oldSettings.parent : FindPopupParentInCanvas(canvasRoot.transform);
                int siblingIndex = oldSettings != null ? oldSettings.GetSiblingIndex() : -1;
                if (oldSettings != null)
                {
                    Object.DestroyImmediate(oldSettings.gameObject);
                }

                var newSettings = (GameObject)PrefabUtility.InstantiatePrefab(settingsAsset, targetParent);
                newSettings.name = "SettingsPanel";
                if (siblingIndex >= 0) newSettings.transform.SetSiblingIndex(siblingIndex);
                EnsureSettingsPanelRenderOrder(canvasRoot.transform, newSettings.transform);

                var spUI = newSettings.GetComponent<SettingsPanelUI>();
                if (spUI != null)
                {
                    EnsureSettingsButtonOnHUD(canvasRoot.transform, spUI);
                    spUI.AutoFindReferences();
                }

                PrefabUtility.SaveAsPrefabAsset(canvasRoot, canvasPrefabPath);
                Debug.Log("<color=#00FF66><b>[SettingsPanelSync]</b></color> ĐÃ ĐỒNG BỘ TRỰC TIẾP VÀO GameCanvas.prefab!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(canvasRoot);
            }
        }

        [InitializeOnLoadMethod]
        private static void AutoSyncOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;

                if (!EditorPrefs.GetBool(ENLARGED_VERSION_KEY, false))
                {
                    RebuildSettingsPanelPrefabDirectly();
                    SyncDirectlyToGameCanvasPrefab();
                    SyncPrefabToSceneHierarchy();
                    EditorPrefs.SetBool(ENLARGED_VERSION_KEY, true);
                    Debug.Log("<color=#00FF66><b>[SettingsPanelBuilder]</b></color> Đã tự động nâng cấp SettingsPanel sang giao diện Dark Dungeon và đồng bộ vào Scene & GameCanvas.prefab!");
                }
            };
        }

        public static void EnsureSettingsButtonOnHUD(Transform canvasTransform, SettingsPanelUI panelUI)
        {
            Transform runHud = FindChildRecursive(canvasTransform, "RunHUDPanel") ?? FindChildRecursive(canvasTransform, "HUDPanel");
            if (runHud == null) return;

            var souls = runHud.Find("SoulsText");
            if (souls != null)
            {
                var sRt = souls.GetComponent<RectTransform>();
                sRt.anchoredPosition = new Vector2(-90f, -40f);
                sRt.sizeDelta = new Vector2(320f, 48f);
            }

            var btnTransform = runHud.Find("Btn_Settings");
            GameObject btnObj;
            if (btnTransform == null)
            {
                btnObj = new GameObject("Btn_Settings", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(runHud, false);
                var bRt = btnObj.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 1f);
                bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(1f, 1f);
                bRt.anchoredPosition = new Vector2(-20f, -35f);
                bRt.sizeDelta = new Vector2(64f, 64f);

                var img = btnObj.GetComponent<Image>();
                img.color = new Color(0.16f, 0.20f, 0.28f, 0.95f);

                var outline = btnObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.35f, 0.42f, 0.55f, 0.8f);
                outline.effectDistance = new Vector2(2f, -2f);

                for (int i = 0; i < 3; i++)
                {
                    var bar = new GameObject($"Bar_{i}", typeof(RectTransform), typeof(Image));
                    bar.transform.SetParent(btnObj.transform, false);
                    var barRt = bar.GetComponent<RectTransform>();
                    barRt.sizeDelta = new Vector2(32f, 4f);
                    float y = (i == 0) ? 10f : ((i == 1) ? 0f : -10f);
                    barRt.anchoredPosition = new Vector2(0f, y);
                    bar.GetComponent<Image>().color = new Color(0.9f, 0.92f, 0.96f, 1f);
                    bar.GetComponent<Image>().raycastTarget = false;
                }
            }
            else
            {
                btnObj = btnTransform.gameObject;
            }

            if (panelUI != null)
            {
                var btn = btnObj.GetComponent<Button>();
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(btn.onClick, panelUI.Open);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, panelUI.Open);
                panelUI.AutoFindReferences();
            }
        }

        private static void EnsureSettingsPanelRenderOrder(Transform canvasTransform, Transform settingsPanel)
        {
            if (canvasTransform == null || settingsPanel == null) return;

            Transform topPopupNode = settingsPanel;
            while (topPopupNode.parent != null && topPopupNode.parent != canvasTransform)
            {
                topPopupNode = topPopupNode.parent;
            }

            // Đẩy mọi HUD lên trên topPopupNode
            // trong thứ tự sibling để không có nút HUD nào vẽ đè lên màn hình Cài Đặt.
            string[] hudNames =
            {
                "[HUD & Controls]",
                "JoystickTouchZone",
                "JoystickBackground",
                "HUDPanel",
                "RunHUDPanel",
                "MinionQuickMergeBar"
            };

            foreach (string hudName in hudNames)
            {
                Transform hud = canvasTransform.Find(hudName);
                if (hud != null && hud != topPopupNode && hud.GetSiblingIndex() > topPopupNode.GetSiblingIndex())
                {
                    hud.SetSiblingIndex(topPopupNode.GetSiblingIndex());
                }
            }
        }

        private static Canvas FindMainHudCanvas()
        {
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            Canvas bestScreenSpace = null;
            Canvas fallback = null;

            foreach (var c in canvases)
            {
                if (c == null) continue;
                if (fallback == null) fallback = c;

                bool isScreenSpace = c.renderMode == RenderMode.ScreenSpaceOverlay || c.renderMode == RenderMode.ScreenSpaceCamera;
                if (!isScreenSpace) continue;

                if (bestScreenSpace == null) bestScreenSpace = c;

                if (FindChildRecursive(c.transform, "RunHUDPanel") != null
                    || FindChildRecursive(c.transform, "HUDPanel") != null
                    || FindChildRecursive(c.transform, "SettingsPanel") != null
                    || c.name == "GameCanvas"
                    || c.name == "Canvas")
                {
                    return c;
                }
            }

            return bestScreenSpace != null ? bestScreenSpace : fallback;
        }

        private static Transform FindPopupParentInCanvas(Transform canvasTransform)
        {
            Transform popups = canvasTransform.Find("[Popups & Screens]");
            return popups != null ? popups : canvasTransform;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static TMP_FontAsset GetSharedFont()
        {
            if (_cachedFont != null) return _cachedFont;
            _cachedFont = HudVisualStyleHelper.ResolvePreferredFont()
                       ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Project_D.UI.Editor.FontReplacementEditor.PRIMARY_SDF_PATH)
                       ?? Project_D.UI.Editor.FontReplacementEditor.EnsurePrimarySdfAsset()
                       ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ROBOTO_FONT_PATH)
                       ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SEGOE_FONT_PATH);
            return _cachedFont;
        }

        private static void ApplySlicedFrame(Image img, Sprite sprite, Color fallbackColor, float ppuMult = 0.22f)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                img.pixelsPerUnitMultiplier = ppuMult;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        public static GameObject CreateSettingsPanelHierarchy(Transform canvasTransform)
        {
            Project_D.UI.Editor.UiThemeFrameSyncEditor.EnsureFramesImported();
            Sprite woodFrameSprite = Project_D.UI.Editor.UiThemeFrameSyncEditor.LoadFrameSprite("WoodFrame_Oak.png");
            Sprite parchmentPageSprite = Project_D.UI.Editor.UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Page.png");
            Sprite parchmentCardSprite = Project_D.UI.Editor.UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png");
            Sprite ribbonSprite = Project_D.UI.Editor.UiThemeFrameSyncEditor.LoadFrameSprite("Ribbon_Crimson.png");
            Sprite btnCrimsonSprite = Project_D.UI.Editor.UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png");

            // 1. Root Panel (Sub-Canvas độc lập, tắt sẵn Canvas & Raycaster khi đóng)
            var root = new GameObject("SettingsPanel", typeof(RectTransform), typeof(SettingsPanelUI));
            root.layer = 5;
            root.transform.SetParent(canvasTransform, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            SubCanvasPanelUtility.SetVisible(root, false, UILayerOrder.SETTINGS_PANEL);

            // 2. Backdrop tối đậm (92%) chặn click & loại bỏ rối mắt từ HUD phía sau
            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdrop.layer = 5;
            backdrop.transform.SetParent(root.transform, false);
            var bdRt = backdrop.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.sizeDelta = Vector2.zero;
            var bdImg = backdrop.GetComponent<Image>();
            bdImg.color = COL_SCRIM;
            var bdBtn = backdrop.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;

            // 3. PanelRoot
            var panelRoot = new GameObject("PanelRoot", typeof(RectTransform));
            panelRoot.layer = 5;
            panelRoot.transform.SetParent(root.transform, false);
            var prRt = panelRoot.GetComponent<RectTransform>();
            prRt.anchorMin = Vector2.zero;
            prRt.anchorMax = Vector2.one;
            prRt.sizeDelta = Vector2.zero;

            // 4. ContentStack: Xếp dọc 3 khối từ trên xuống (đặt sát dưới HUD, chừa không gian rộng cho OptionModal)
            var contentStack = new GameObject("ContentStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentStack.layer = 5;
            contentStack.transform.SetParent(panelRoot.transform, false);
            var csRt = contentStack.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0.5f, 1f);
            csRt.anchorMax = new Vector2(0.5f, 1f);
            csRt.pivot = new Vector2(0.5f, 1f);
            csRt.anchoredPosition = new Vector2(0f, -135f);
            csRt.sizeDelta = new Vector2(1020f, 1700f);

            var stackVlg = contentStack.GetComponent<VerticalLayoutGroup>();
            stackVlg.spacing = 20f;
            stackVlg.childAlignment = TextAnchor.UpperCenter;
            stackVlg.childControlWidth = true;
            stackVlg.childControlHeight = true;
            stackVlg.childForceExpandWidth = true;
            stackVlg.childForceExpandHeight = false;

            // =========================================================================
            // KHỐI 1: BẢN ĐỒ TIẾN TRÌNH HẦM NGỤC (450px - Cây Ngang Trái -> Phải)
            // =========================================================================
            var mapSection = CreateMapSection(contentStack.transform, woodFrameSprite, parchmentPageSprite);

            // =========================================================================
            // KHỐI 2: CÀI ĐẶT / TÙY CHỌN (1 CỘT THẲNG HÀNG - 624px)
            // =========================================================================
            var optionModal = CreateOptionModal(contentStack.transform, woodFrameSprite, parchmentPageSprite, parchmentCardSprite, ribbonSprite, btnCrimsonSprite);

            // =========================================================================
            // KHỐI 3: SÁT THƯƠNG ĐỘI HÌNH (284px)
            // =========================================================================
            var dmgSection = CreateDamageSection(contentStack.transform, woodFrameSprite, parchmentPageSprite);

            // =========================================================================
            // TOOLTIP CHI TIẾT & HỘP XÁC NHẬN RÚT LUI
            // =========================================================================
            var tooltipBox = CreateStatTooltipBox(panelRoot.transform, woodFrameSprite, parchmentCardSprite);
            CreateRetreatConfirmModal(panelRoot.transform, woodFrameSprite, parchmentPageSprite, ribbonSprite, btnCrimsonSprite);

            // Tự động gán toàn bộ tham chiếu SerializedField
            var panelUI = root.GetComponent<SettingsPanelUI>();
            panelUI.AutoFindReferences();

            return root;
        }

        private static GameObject CreateMapSection(Transform parent, Sprite woodFrameSprite, Sprite parchmentPageSprite)
        {
            var mapSection = new GameObject("MapSection", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            mapSection.layer = 5;
            mapSection.transform.SetParent(parent, false);
            mapSection.GetComponent<LayoutElement>().preferredHeight = 390f;

            var msImg = mapSection.GetComponent<Image>();
            ApplySlicedFrame(msImg, woodFrameSprite, COL_OAK_FRAME, 0.20f);

            // Nền art giấy da bản đồ hầm ngục bên trong khung gỗ
            var mapWell = new GameObject("MapWell", typeof(RectTransform), typeof(Image));
            mapWell.layer = 5;
            mapWell.transform.SetParent(mapSection.transform, false);
            var mwRt = mapWell.GetComponent<RectTransform>();
            mwRt.anchorMin = Vector2.zero;
            mwRt.anchorMax = Vector2.one;
            mwRt.offsetMin = new Vector2(18f, 18f);
            mwRt.offsetMax = new Vector2(-18f, -18f);
            var mwImg = mapWell.GetComponent<Image>();
            Sprite mapBgSprite = LoadOrImportHudSprite("Assets/_Project/Art/UI/HUD/Map_ParchmentBg.png", false);
            if (mapBgSprite != null)
            {
                mwImg.sprite = mapBgSprite;
                mwImg.type = Image.Type.Simple;
                mwImg.preserveAspect = false;
                mwImg.color = Color.white;
            }
            else
            {
                ApplySlicedFrame(mwImg, parchmentPageSprite, COL_PARCHMENT, 0.24f);
            }

            // Header bar tách riêng
            var header = new GameObject("MapHeader", typeof(RectTransform), typeof(Image));
            header.layer = 5;
            header.transform.SetParent(mapSection.transform, false);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -14f);
            hRt.sizeDelta = new Vector2(-36f, 52f);
            header.GetComponent<Image>().color = COL_HEADER_OAK;

            CreateDivider(header.transform, true);

            var titleLeft = CreateText(header.transform, "MapTitleText", "BẢN ĐỒ HẦM NGỤC", 24, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, COL_GOLD_TEXT);
            HudVisualStyleHelper.ApplyTextStyle(titleLeft);
            var tlRt = titleLeft.GetComponent<RectTransform>();
            tlRt.anchorMin = new Vector2(0f, 0f);
            tlRt.anchorMax = new Vector2(0.6f, 1f);
            tlRt.offsetMin = new Vector2(20f, 0f);
            tlRt.offsetMax = Vector2.zero;

            var floorBadge = CreateText(header.transform, "FloorBadgeText", "TẦNG 1 / 13", 24, FontStyles.Bold, TextAlignmentOptions.MidlineRight, COL_CREAM_TEXT);
            HudVisualStyleHelper.ApplyTextStyle(floorBadge);
            var fbRt = floorBadge.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.5f, 0f);
            fbRt.anchorMax = new Vector2(1f, 1f);
            fbRt.offsetMin = Vector2.zero;
            fbRt.offsetMax = new Vector2(-20f, 0f);

            // ScrollView chứa cây Dungeon Graph (kèm Image trong suốt raycastTarget = true để kéo cuộn ngang mọi nơi)
            var mapScrollView = new GameObject("MapScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            mapScrollView.layer = 5;
            mapScrollView.transform.SetParent(mapSection.transform, false);
            var msvImg = mapScrollView.GetComponent<Image>();
            msvImg.color = new Color(0f, 0f, 0f, 0f);
            msvImg.raycastTarget = true;
            var msvRt = mapScrollView.GetComponent<RectTransform>();
            msvRt.anchorMin = Vector2.zero;
            msvRt.anchorMax = Vector2.one;
            msvRt.offsetMin = new Vector2(20f, 20f);
            msvRt.offsetMax = new Vector2(-20f, -68f);

            var mScroll = mapScrollView.GetComponent<ScrollRect>();
            mScroll.horizontal = true;
            mScroll.vertical = false;
            mScroll.scrollSensitivity = 35f;

            var mapViewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            mapViewport.layer = 5;
            mapViewport.transform.SetParent(mapScrollView.transform, false);
            var mvRt = mapViewport.GetComponent<RectTransform>();
            mvRt.anchorMin = Vector2.zero;
            mvRt.anchorMax = Vector2.one;
            mvRt.sizeDelta = Vector2.zero;
            mScroll.viewport = mvRt;

            var mapContent = new GameObject("MapGraphContent", typeof(RectTransform));
            mapContent.layer = 5;
            mapContent.transform.SetParent(mapViewport.transform, false);
            var mcRt = mapContent.GetComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0f, 0.5f);
            mcRt.anchorMax = new Vector2(0f, 0.5f);
            mcRt.pivot = new Vector2(0f, 0.5f);
            mcRt.anchoredPosition = Vector2.zero;
            mcRt.sizeDelta = new Vector2(1800f, 340f);
            mScroll.content = mcRt;

            // Player Pin (Mũi tên pixel chỉ xuống vị trí hiện tại)
            var playerPin = new GameObject("PlayerPin", typeof(RectTransform), typeof(Image));
            playerPin.layer = 5;
            playerPin.transform.SetParent(mapContent.transform, false);
            var pinRt = playerPin.GetComponent<RectTransform>();
            pinRt.anchorMin = new Vector2(0f, 0.5f);
            pinRt.anchorMax = new Vector2(0f, 0.5f);
            pinRt.pivot = new Vector2(0.5f, 0.5f);
            pinRt.sizeDelta = new Vector2(44f, 44f);
            var pinImg = playerPin.GetComponent<Image>();
            LoadOrImportHudSprite("Assets/_Project/Art/UI/HUD/Map_TrailDash.png", true);
            LoadOrImportHudSprite("Assets/_Project/Art/UI/HUD/Hud_MapLock.png", false);
            Sprite arrowSprite = LoadOrImportHudSprite("Assets/_Project/Art/UI/HUD/Hud_MapArrow.png", false);
            if (arrowSprite != null)
            {
                pinImg.sprite = arrowSprite;
                pinImg.preserveAspect = true;
                pinImg.color = Color.white;
            }
            else
            {
                pinImg.color = COL_GOLD_FILL;
            }
            pinImg.raycastTarget = false;
            HudVisualStyleHelper.ApplyIconStyle(pinImg);

            return mapSection;
        }

        private static Sprite LoadOrImportHudSprite(string assetPath, bool repeatWrap = false)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && (sprite == null || (repeatWrap && importer.wrapMode != TextureWrapMode.Repeat)))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = repeatWrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }
            return sprite;
        }

        private static GameObject CreateOptionModal(
            Transform parent,
            Sprite woodFrameSprite,
            Sprite parchmentPageSprite,
            Sprite parchmentCardSprite,
            Sprite ribbonSprite,
            Sprite btnCrimsonSprite)
        {
            var optionModal = new GameObject("OptionModal", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            optionModal.layer = 5;
            optionModal.transform.SetParent(parent, false);
            optionModal.GetComponent<LayoutElement>().preferredHeight = 870f;

            var omImg = optionModal.GetComponent<Image>();
            ApplySlicedFrame(omImg, woodFrameSprite, COL_OAK_FRAME, 0.20f);

            // Nền giấy da bên trong khung gỗ
            var pageBody = new GameObject("PageBody", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            pageBody.layer = 5;
            pageBody.transform.SetParent(optionModal.transform, false);
            var pbRt = pageBody.GetComponent<RectTransform>();
            pbRt.anchorMin = Vector2.zero;
            pbRt.anchorMax = Vector2.one;
            pbRt.offsetMin = new Vector2(20f, 20f);
            pbRt.offsetMax = new Vector2(-20f, -20f);
            ApplySlicedFrame(pageBody.GetComponent<Image>(), parchmentPageSprite, COL_PARCHMENT, 0.24f);

            var vlg = pageBody.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(34, 34, 24, 26);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 1. Header Row (Ribbon Crimson căn giữa, không dùng nút X)
            var headerRow = new GameObject("ModalHeader", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerRow.layer = 5;
            headerRow.transform.SetParent(pageBody.transform, false);
            headerRow.GetComponent<LayoutElement>().preferredHeight = 86f;
            var hHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
            hHlg.childAlignment = TextAnchor.MiddleCenter;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var ribbonGo = new GameObject("TitleRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ribbonGo.layer = 5;
            ribbonGo.transform.SetParent(headerRow.transform, false);
            var rLe = ribbonGo.GetComponent<LayoutElement>();
            rLe.preferredWidth = 600f;
            rLe.preferredHeight = 80f;
            ApplySlicedFrame(ribbonGo.GetComponent<Image>(), ribbonSprite, COL_CRIMSON, 0.25f);

            var optTitle = CreateText(ribbonGo.transform, "OptionTitle", "CÀI ĐẶT", 42, FontStyles.Bold, TextAlignmentOptions.Center, COL_GOLD_TEXT);
            HudVisualStyleHelper.ApplyTextStyle(optTitle);
            StretchFull(optTitle.rectTransform);
            optTitle.rectTransform.offsetMin = new Vector2(20f, 6f);
            optTitle.rectTransform.offsetMax = new Vector2(-20f, 0f);

            // 2. Danh sách 1 cột thẳng hàng: 2 Sliders + 2 Switch Toggles trên thẻ Parchment_Card
            CreateSliderRow(pageBody.transform, "BGMVolumeSlider", "BGMVolumeText", "Nhạc Nền (BGM)", 0.8f, COL_GOLD_FILL, parchmentCardSprite);
            CreateSliderRow(pageBody.transform, "SFXVolumeSlider", "SFXVolumeText", "Âm Thanh (SFX)", 0.9f, COL_TEAL_FILL, parchmentCardSprite);

            CreateSwitchRow(pageBody.transform, "DamageNumbersToggle", "Hiển Thị Sát Thương", true, parchmentCardSprite);
            CreateSwitchRow(pageBody.transform, "ScreenShakeToggle", "Rung Màn Hình", true, parchmentCardSprite);

            var bottomSpacer = new GameObject("ActionSpacer", typeof(RectTransform), typeof(LayoutElement));
            bottomSpacer.layer = 5;
            bottomSpacer.transform.SetParent(pageBody.transform, false);
            bottomSpacer.GetComponent<LayoutElement>().preferredHeight = 6f;

            // 3. Hàng 2 nút hành động cân đối 50/50
            var actionsRow = new GameObject("ActionsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            actionsRow.layer = 5;
            actionsRow.transform.SetParent(pageBody.transform, false);
            actionsRow.GetComponent<LayoutElement>().preferredHeight = 104f;
            var aHlg = actionsRow.GetComponent<HorizontalLayoutGroup>();
            aHlg.spacing = 26f;
            aHlg.childControlWidth = true;
            aHlg.childControlHeight = true;
            aHlg.childForceExpandWidth = true;
            aHlg.childForceExpandHeight = true;

            CreateButton(
                actionsRow.transform,
                "RetreatButton",
                "RÚT LUI",
                new Vector2(400f, 104f),
                new Color(0.62f, 0.26f, 0.24f, 1f),
                36,
                btnCrimsonSprite,
                COL_CREAM_TEXT);

            CreateButton(
                actionsRow.transform,
                "ResumeButton",
                "TIẾP TỤC",
                new Vector2(400f, 104f),
                Color.white,
                36,
                btnCrimsonSprite,
                COL_GOLD_TEXT);

            return optionModal;
        }

        private static GameObject CreateDamageSection(Transform parent, Sprite woodFrameSprite, Sprite parchmentPageSprite)
        {
            var dmgSection = new GameObject("DamageSection", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dmgSection.layer = 5;
            dmgSection.transform.SetParent(parent, false);
            dmgSection.GetComponent<LayoutElement>().preferredHeight = 264f;

            ApplySlicedFrame(dmgSection.GetComponent<Image>(), woodFrameSprite, COL_OAK_FRAME, 0.20f);

            // Nền giấy da bên trong
            var dmgWell = new GameObject("DamageWell", typeof(RectTransform), typeof(Image));
            dmgWell.layer = 5;
            dmgWell.transform.SetParent(dmgSection.transform, false);
            var dwRt = dmgWell.GetComponent<RectTransform>();
            dwRt.anchorMin = Vector2.zero;
            dwRt.anchorMax = Vector2.one;
            dwRt.offsetMin = new Vector2(18f, 18f);
            dwRt.offsetMax = new Vector2(-18f, -18f);
            ApplySlicedFrame(dmgWell.GetComponent<Image>(), parchmentPageSprite, COL_PARCHMENT, 0.24f);

            // Header bar nằm BÊN TRONG khung
            var header = new GameObject("DamageHeader", typeof(RectTransform), typeof(Image));
            header.layer = 5;
            header.transform.SetParent(dmgSection.transform, false);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -14f);
            hRt.sizeDelta = new Vector2(-36f, 46f);
            header.GetComponent<Image>().color = COL_HEADER_OAK;

            CreateDivider(header.transform, true);

            var dmgTitle = CreateText(header.transform, "DamageBarTitleText", "SÁT THƯƠNG ĐỘI HÌNH", 23, FontStyles.Bold, TextAlignmentOptions.Center, COL_GOLD_TEXT);
            HudVisualStyleHelper.ApplyTextStyle(dmgTitle);
            StretchFull(dmgTitle.rectTransform);

            // ScrollView ngang chứa danh sách card sát thương
            var dmgScroll = new GameObject("DamageScrollView", typeof(RectTransform), typeof(ScrollRect));
            dmgScroll.layer = 5;
            dmgScroll.transform.SetParent(dmgSection.transform, false);
            var dsRt = dmgScroll.GetComponent<RectTransform>();
            dsRt.anchorMin = Vector2.zero;
            dsRt.anchorMax = Vector2.one;
            dsRt.offsetMin = new Vector2(22f, 20f);
            dsRt.offsetMax = new Vector2(-22f, -64f);

            var sr = dmgScroll.GetComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.scrollSensitivity = 35f;

            var vp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vp.layer = 5;
            vp.transform.SetParent(dmgScroll.transform, false);
            var vpRt = vp.GetComponent<RectTransform>();
            StretchFull(vpRt);
            sr.viewport = vpRt;

            var entriesContainer = new GameObject("DamageEntriesContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            entriesContainer.layer = 5;
            entriesContainer.transform.SetParent(vp.transform, false);
            var ecRt = entriesContainer.GetComponent<RectTransform>();
            ecRt.anchorMin = new Vector2(0.5f, 0.5f);
            ecRt.anchorMax = new Vector2(0.5f, 0.5f);
            ecRt.pivot = new Vector2(0.5f, 0.5f);
            ecRt.anchoredPosition = Vector2.zero;
            ecRt.sizeDelta = new Vector2(0f, 184f);
            sr.content = ecRt;

            var hlg = entriesContainer.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = entriesContainer.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            return dmgSection;
        }

        private static GameObject CreateStatTooltipBox(Transform parent, Sprite woodFrameSprite, Sprite parchmentCardSprite)
        {
            var tooltipBox = new GameObject("StatTooltipBox", typeof(RectTransform), typeof(Image), typeof(Button));
            tooltipBox.layer = 5;
            tooltipBox.transform.SetParent(parent, false);
            var tipRt = tooltipBox.GetComponent<RectTransform>();
            tipRt.anchorMin = new Vector2(0.5f, 0f);
            tipRt.anchorMax = new Vector2(0.5f, 0f);
            tipRt.pivot = new Vector2(0.5f, 0f);
            tipRt.anchoredPosition = new Vector2(0f, 360f);
            tipRt.sizeDelta = new Vector2(760f, 200f);

            ApplySlicedFrame(tooltipBox.GetComponent<Image>(), woodFrameSprite, COL_OAK_FRAME, 0.20f);
            var tipBtn = tooltipBox.GetComponent<Button>();
            tipBtn.transition = Selectable.Transition.None;

            var innerCard = new GameObject("InnerCard", typeof(RectTransform), typeof(Image));
            innerCard.layer = 5;
            innerCard.transform.SetParent(tooltipBox.transform, false);
            var icRt = innerCard.GetComponent<RectTransform>();
            icRt.anchorMin = Vector2.zero;
            icRt.anchorMax = Vector2.one;
            icRt.offsetMin = new Vector2(14f, 14f);
            icRt.offsetMax = new Vector2(-14f, -14f);
            ApplySlicedFrame(innerCard.GetComponent<Image>(), parchmentCardSprite, COL_CARD_PARCHMENT, 0.25f);

            var tipTxt = CreateText(tooltipBox.transform, "TooltipText", "", 24, FontStyles.Bold, TextAlignmentOptions.Center, COL_INK);
            StretchFull(tipTxt.rectTransform);
            tipTxt.rectTransform.offsetMin = new Vector2(28f, 20f);
            tipTxt.rectTransform.offsetMax = new Vector2(-28f, -20f);

            tooltipBox.SetActive(false);
            return tooltipBox;
        }

        private static GameObject CreateRetreatConfirmModal(
            Transform parent,
            Sprite woodFrameSprite,
            Sprite parchmentPageSprite,
            Sprite ribbonSprite,
            Sprite btnCrimsonSprite)
        {
            var overlay = new GameObject("RetreatConfirmModal", typeof(RectTransform), typeof(Image));
            overlay.layer = 5;
            overlay.transform.SetParent(parent, false);
            StretchFull(overlay.GetComponent<RectTransform>());
            var ovImg = overlay.GetComponent<Image>();
            ovImg.color = new Color(0.03f, 0.02f, 0.04f, 0.72f);
            ovImg.raycastTarget = true;

            var box = new GameObject("ConfirmBox", typeof(RectTransform), typeof(Image));
            box.layer = 5;
            box.transform.SetParent(overlay.transform, false);
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(720f, 380f);
            ApplySlicedFrame(box.GetComponent<Image>(), woodFrameSprite, COL_OAK_FRAME, 0.20f);

            var page = new GameObject("PageBody", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            page.layer = 5;
            page.transform.SetParent(box.transform, false);
            var pgRt = page.GetComponent<RectTransform>();
            pgRt.anchorMin = Vector2.zero;
            pgRt.anchorMax = Vector2.one;
            pgRt.offsetMin = new Vector2(18f, 18f);
            pgRt.offsetMax = new Vector2(-18f, -18f);
            ApplySlicedFrame(page.GetComponent<Image>(), parchmentPageSprite, COL_PARCHMENT, 0.24f);

            var vlg = page.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 24, 24);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var ribbon = new GameObject("ConfirmRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ribbon.layer = 5;
            ribbon.transform.SetParent(page.transform, false);
            ribbon.GetComponent<LayoutElement>().preferredHeight = 68f;
            ApplySlicedFrame(ribbon.GetComponent<Image>(), ribbonSprite, COL_CRIMSON, 0.25f);

            var titleTxt = CreateText(ribbon.transform, "ConfirmTitle", "XÁC NHẬN RÚT LUI", 30, FontStyles.Bold, TextAlignmentOptions.Center, COL_GOLD_TEXT);
            HudVisualStyleHelper.ApplyTextStyle(titleTxt);
            StretchFull(titleTxt.rectTransform);
            titleTxt.rectTransform.offsetMin = new Vector2(20f, 6f);
            titleTxt.rectTransform.offsetMax = new Vector2(-20f, 0f);

            var msgTxt = CreateText(
                page.transform,
                "ConfirmMessage",
                "Bạn có chắc muốn rời hầm ngục và quay về Sảnh Chính?\nTiến trình lượt chơi hiện tại sẽ kết thúc.",
                25,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                COL_INK);
            var msgLe = msgTxt.gameObject.AddComponent<LayoutElement>();
            msgLe.flexibleHeight = 1f;

            var btnRow = new GameObject("ConfirmActionsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            btnRow.layer = 5;
            btnRow.transform.SetParent(page.transform, false);
            btnRow.GetComponent<LayoutElement>().preferredHeight = 76f;
            var rHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            rHlg.spacing = 24f;
            rHlg.childControlWidth = true;
            rHlg.childControlHeight = true;
            rHlg.childForceExpandWidth = true;
            rHlg.childForceExpandHeight = true;

            CreateButton(btnRow.transform, "CancelRetreatButton", "HỦY", new Vector2(280f, 76f), Color.white, 26, btnCrimsonSprite, COL_GOLD_TEXT);
            CreateButton(btnRow.transform, "ConfirmRetreatButton", "XÁC NHẬN", new Vector2(280f, 76f), new Color(0.62f, 0.26f, 0.24f, 1f), 26, btnCrimsonSprite, COL_CREAM_TEXT);

            overlay.SetActive(false);
            return overlay;
        }

        private static void CreateSliderRow(Transform parent, string sliderName, string textName, string label, float defaultVal, Color fillColor, Sprite parchmentCardSprite)
        {
            var rowObj = new GameObject(sliderName + "_Row", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowObj.layer = 5;
            rowObj.transform.SetParent(parent, false);
            rowObj.GetComponent<LayoutElement>().preferredHeight = 112f;

            ApplySlicedFrame(rowObj.GetComponent<Image>(), parchmentCardSprite, COL_CARD_PARCHMENT, 0.25f);

            var hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(26, 26, 16, 16);
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var lbl = CreateText(rowObj.transform, "Label", label, 32, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, COL_INK);
            var lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.preferredWidth = 330f;
            lblLe.preferredHeight = 52f;

            // Slider có Track + Fill + Handle rõ ràng
            var sliderObj = new GameObject(sliderName, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            sliderObj.layer = 5;
            sliderObj.transform.SetParent(rowObj.transform, false);
            var sLe = sliderObj.GetComponent<LayoutElement>();
            sLe.flexibleWidth = 1f;
            sLe.preferredHeight = 42f;

            var slider = sliderObj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = defaultVal;

            // Track tối nằm giữa theo chiều dọc (height 20px)
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.layer = 5;
            bg.transform.SetParent(sliderObj.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 20f);
            bg.GetComponent<Image>().color = COL_SWITCH_OFF;
            var bgOutline = bg.AddComponent<Outline>();
            bgOutline.effectColor = COL_BORDER_DARK;
            bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.layer = 5;
            fillArea.transform.SetParent(sliderObj.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.pivot = new Vector2(0.5f, 0.5f);
            faRt.sizeDelta = new Vector2(-14f, 20f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = 5;
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.GetComponent<RectTransform>();
            fRt.sizeDelta = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.color = fillColor;

            // Handle Slide Area + Handle (Nút kéo vừa tay dễ thao tác)
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.layer = 5;
            handleArea.transform.SetParent(sliderObj.transform, false);
            var haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f);
            haRt.offsetMax = new Vector2(-14f, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.layer = 5;
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(26f, 36f);
            var handleImg = handle.GetComponent<Image>();
            handleImg.color = new Color(1f, 0.96f, 0.80f, 1f);
            var hOutline = handle.AddComponent<Outline>();
            hOutline.effectColor = COL_BORDER_DARK;
            hOutline.effectDistance = new Vector2(2f, -2f);

            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;

            var valTxt = CreateText(rowObj.transform, textName, $"{Mathf.RoundToInt(defaultVal * 100)}%", 32, FontStyles.Bold, TextAlignmentOptions.MidlineRight, COL_CRIMSON);
            var vtLe = valTxt.gameObject.AddComponent<LayoutElement>();
            vtLe.preferredWidth = 96f;
            vtLe.preferredHeight = 52f;
        }

        private static void CreateSwitchRow(Transform parent, string toggleName, string label, bool defaultVal, Sprite parchmentCardSprite)
        {
            var rowObj = new GameObject(toggleName + "_Row", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowObj.layer = 5;
            rowObj.transform.SetParent(parent, false);
            rowObj.GetComponent<LayoutElement>().preferredHeight = 98f;

            ApplySlicedFrame(rowObj.GetComponent<Image>(), parchmentCardSprite, COL_CARD_PARCHMENT, 0.25f);

            var hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(26, 26, 14, 14);
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var lbl = CreateText(rowObj.transform, "Label", label, 32, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, COL_INK);
            var lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.flexibleWidth = 1f;
            lblLe.preferredHeight = 52f;

            // Công tắc gạt lớn dễ bấm (132 x 56)
            var toggleObj = new GameObject(toggleName, typeof(RectTransform), typeof(Toggle), typeof(LayoutElement));
            toggleObj.layer = 5;
            toggleObj.transform.SetParent(rowObj.transform, false);
            var tLe = toggleObj.GetComponent<LayoutElement>();
            tLe.preferredWidth = 132f;
            tLe.preferredHeight = 56f;

            // Nền tắt
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.layer = 5;
            bg.transform.SetParent(toggleObj.transform, false);
            StretchFull(bg.GetComponent<RectTransform>());
            var bgImg = bg.GetComponent<Image>();
            bgImg.color = COL_SWITCH_OFF;
            var bgOutline = bg.AddComponent<Outline>();
            bgOutline.effectColor = COL_BORDER_DARK;
            bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Lớp phủ màu khi BẬT (Unity Toggle.graphic bật/tắt tự động)
            var activeFill = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            activeFill.layer = 5;
            activeFill.transform.SetParent(bg.transform, false);
            StretchFull(activeFill.GetComponent<RectTransform>());
            var fillImg = activeFill.GetComponent<Image>();
            fillImg.color = COL_SWITCH_ON;

            // Nhãn trạng thái BẬT / TẮT nằm bên trong track
            var stateTxt = CreateText(
                toggleObj.transform,
                "StateText",
                defaultVal ? "BẬT" : "TẮT",
                22,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                defaultVal ? COL_INK : COL_CREAM_TEXT);
            var stRt = stateTxt.rectTransform;
            stRt.anchorMin = new Vector2(0.5f, 0.5f);
            stRt.anchorMax = new Vector2(0.5f, 0.5f);
            stRt.pivot = new Vector2(0.5f, 0.5f);
            stRt.anchoredPosition = new Vector2(defaultVal ? -24f : 24f, 0f);
            stRt.sizeDelta = new Vector2(62f, 44f);

            // Núm gạt (Knob) trượt trái/phải
            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.layer = 5;
            knob.transform.SetParent(toggleObj.transform, false);
            var kRt = knob.GetComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.5f, 0.5f);
            kRt.anchorMax = new Vector2(0.5f, 0.5f);
            kRt.pivot = new Vector2(0.5f, 0.5f);
            kRt.anchoredPosition = new Vector2(defaultVal ? 32f : -32f, 0f);
            kRt.sizeDelta = new Vector2(50f, 48f);
            var kImg = knob.GetComponent<Image>();
            kImg.color = new Color(1f, 0.96f, 0.80f, 1f);
            kImg.raycastTarget = false;
            var kOutline = knob.AddComponent<Outline>();
            kOutline.effectColor = COL_BORDER_DARK;
            kOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var toggle = toggleObj.GetComponent<Toggle>();
            toggle.targetGraphic = bgImg;
            toggle.graphic = fillImg;
            toggle.isOn = defaultVal;
        }

        private static void CreateDivider(Transform headerTransform, bool bottomEdge)
        {
            var div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            div.layer = 5;
            div.transform.SetParent(headerTransform, false);
            var rt = div.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, bottomEdge ? 0f : 1f);
            rt.anchorMax = new Vector2(1f, bottomEdge ? 0f : 1f);
            rt.pivot = new Vector2(0.5f, bottomEdge ? 0f : 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 2f);
            var img = div.GetComponent<Image>();
            img.color = new Color(COL_GOLD_TEXT.r, COL_GOLD_TEXT.g, COL_GOLD_TEXT.b, 0.45f);
            img.raycastTarget = false;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, FontStyles style, TextAlignmentOptions align, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.layer = 5;
            obj.transform.SetParent(parent, false);
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = GetSharedFont();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Color bgColor,
            float fontSize = 26,
            Sprite sprite = null,
            Color? textColor = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.layer = 5;
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = obj.GetComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.25f;
            }
            img.color = bgColor;

            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText(obj.transform, "Text", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center, textColor ?? Color.white);
            StretchFull(txt.rectTransform);

            return obj;
        }
    }
}
