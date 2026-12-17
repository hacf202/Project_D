using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using Project_D.Upgrades;
using Project_D.Dungeon.UI;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Builder & Theme Syncer cho LevelUpPanel, UpgradeCard, ShopPanel và RestSitePanel
    /// theo phong cách Oak & Crimson Ribbon đồng bộ với RunStatsPanel.
    /// </summary>
    public static class BuffPanelsThemeBuilderEditor
    {
        private const string LEVELUP_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/LevelUpPanel.prefab";
        private const string UPGRADE_CARD_PREFAB_PATH = "Assets/_Project/Prefabs/Upgrades/UpgradeCard.prefab";
        private const string SHOP_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/ShopPanel.prefab";
        private const string REST_PREFAB_PATH = "Assets/_Project/Prefabs/UI/Panels/RestSitePanel.prefab";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";
        private const string INGAME_SCENE_PATH = "Assets/Scenes/InGame.unity";
        private const string SANDBOX_SCENE_PATH = "Assets/Scenes/CombatTestSandbox.unity";
        private const string ROBOTO_FONT_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";

        private static readonly Color COL_BACKDROP = new Color(0.03f, 0.03f, 0.06f, 0.78f);
        private static readonly Color COL_GOLD_TEXT = new Color(0.98f, 0.88f, 0.64f, 1f);
        private static readonly Color COL_INK_DARK = new Color(0.11f, 0.065f, 0.035f, 1f);
        private static readonly Color COL_DESC_INK = new Color(0.17f, 0.11f, 0.065f, 1f);
        private static readonly Color COL_CRIMSON = new Color(0.60f, 0.17f, 0.16f, 1f);
        private static readonly Color COL_CREAM_TEXT = new Color(0.98f, 0.95f, 0.88f, 1f);

        private static TMP_FontAsset _cachedFont;

        [MenuItem("Project_D/UI/Build & Sync LevelUp & Buff Panels", false, 53)]
        public static void BuildAndSyncAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BuffPanelsTheme] Không thể chạy khi đang ở Play Mode.");
                return;
            }

            UiThemeFrameSyncEditor.EnsureFramesImported();

            GameObject cardPrefab = RebuildUpgradeCardPrefab();
            GameObject levelUpPrefab = RebuildLevelUpPanelPrefab();

            ApplyOakThemeToSimpleModalPrefab(SHOP_PREFAB_PATH);
            ApplyOakThemeToSimpleModalPrefab(REST_PREFAB_PATH);
            SyncToGameCanvasPrefab(levelUpPrefab, cardPrefab);

            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            try
            {
                SyncToScene(INGAME_SCENE_PATH, levelUpPrefab, cardPrefab);
                SyncToScene(SANDBOX_SCENE_PATH, levelUpPrefab, cardPrefab);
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
            Debug.Log("[BuffPanelsTheme] Đã nâng cấp & đồng bộ LevelUpPanel, UpgradeCard, ShopPanel và RestSitePanel.");
        }

        private static GameObject RebuildUpgradeCardPrefab()
        {
            EnsureParentDir(UPGRADE_CARD_PREFAB_PATH);
            var root = new GameObject("UpgradeCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UpgradeCardUI), typeof(LayoutElement));
            try
            {
                root.layer = 5;
                var rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(318f, 480f);

                var le = root.GetComponent<LayoutElement>();
                le.preferredWidth = 318f;
                le.preferredHeight = 480f;
                le.flexibleWidth = 0f;
                le.flexibleHeight = 0f;

                var cardImg = root.GetComponent<Image>();
                ApplySlicedFrame(cardImg, UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png"), new Color(0.86f, 0.78f, 0.62f, 1f), 0.25f);

                var btn = root.GetComponent<Button>();
                btn.targetGraphic = cardImg;
                var colors = btn.colors;
                colors.highlightedColor = new Color(1f, 0.96f, 0.88f, 1f);
                colors.pressedColor = new Color(0.84f, 0.76f, 0.64f, 1f);
                btn.colors = colors;

                var vlg = root.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(16, 16, 16, 16);
                vlg.spacing = 10f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                // 1. Category Badge
                var badgeGo = new GameObject("CategoryBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                badgeGo.layer = 5;
                badgeGo.transform.SetParent(root.transform, false);
                badgeGo.GetComponent<LayoutElement>().preferredHeight = 40f;
                var badgeBg = badgeGo.GetComponent<Image>();
                badgeBg.color = COL_CRIMSON;
                badgeBg.raycastTarget = false;

                var badgeTmp = CreateTmp(badgeGo.transform, "Text", "TƯỚNG", 23, FontStyles.Bold, COL_CREAM_TEXT);
                badgeTmp.alignment = TextAlignmentOptions.Center;
                StretchFull(badgeTmp.rectTransform, 6f, 2f);

                // 2. Icon Socket (Brass Frame 122x122)
                var sockWrap = new GameObject("IconWrap", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                sockWrap.layer = 5;
                sockWrap.transform.SetParent(root.transform, false);
                sockWrap.GetComponent<LayoutElement>().preferredHeight = 128f;
                var swHlg = sockWrap.GetComponent<HorizontalLayoutGroup>();
                swHlg.childAlignment = TextAnchor.MiddleCenter;
                swHlg.childControlWidth = false;
                swHlg.childControlHeight = false;

                var sockGo = new GameObject("IconSocket", typeof(RectTransform), typeof(Image));
                sockGo.layer = 5;
                sockGo.transform.SetParent(sockWrap.transform, false);
                sockGo.GetComponent<RectTransform>().sizeDelta = new Vector2(122f, 122f);
                var sockImg = sockGo.GetComponent<Image>();
                ApplySlicedFrame(sockImg, UiThemeFrameSyncEditor.LoadFrameSprite("PortraitFrame_Brass.png"), new Color(0.24f, 0.17f, 0.13f, 1f), 0.25f);
                sockImg.raycastTarget = false;

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.layer = 5;
                iconGo.transform.SetParent(sockGo.transform, false);
                StretchFull(iconGo.GetComponent<RectTransform>(), 14f, 14f);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                // 3. Title
                var titleTmp = CreateTmp(root.transform, "Title", "Tên Nâng Cấp", 32, FontStyles.Bold, COL_INK_DARK);
                titleTmp.alignment = TextAlignmentOptions.Center;
                titleTmp.textWrappingMode = TextWrappingModes.Normal;
                titleTmp.enableAutoSizing = true;
                titleTmp.fontSizeMin = 24;
                titleTmp.fontSizeMax = 32;
                titleTmp.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

                // 4. Description
                var descTmp = CreateTmp(root.transform, "Description", "Mô tả hiệu ứng nâng cấp", 27, FontStyles.Bold, COL_DESC_INK);
                descTmp.alignment = TextAlignmentOptions.Top;
                descTmp.textWrappingMode = TextWrappingModes.Normal;
                descTmp.enableAutoSizing = true;
                descTmp.fontSizeMin = 21;
                descTmp.fontSizeMax = 27;
                descTmp.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                // 5. Floating "NEW" Badge (top-right corner, shown when upgrade not yet owned)
                var newGo = new GameObject("NewBadge", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
                newGo.layer = 5;
                newGo.transform.SetParent(root.transform, false);
                newGo.GetComponent<LayoutElement>().ignoreLayout = true;
                var nRt = newGo.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(1f, 1f);
                nRt.anchorMax = new Vector2(1f, 1f);
                nRt.pivot = new Vector2(1f, 0.5f);
                nRt.anchoredPosition = new Vector2(-10f, 6f);
                nRt.sizeDelta = new Vector2(88f, 34f);

                var newImg = newGo.GetComponent<Image>();
                newImg.color = new Color(0.96f, 0.74f, 0.18f, 1f);
                newImg.raycastTarget = false;
                var newOutline = newGo.GetComponent<Outline>();
                newOutline.effectColor = new Color(0.20f, 0.12f, 0.06f, 1f);
                newOutline.effectDistance = new Vector2(2f, -2f);

                var newTmp = CreateTmp(newGo.transform, "Text", "NEW", 21, FontStyles.Bold, COL_INK_DARK);
                newTmp.alignment = TextAlignmentOptions.Center;
                StretchFull(newTmp.rectTransform);

                // Wire UpgradeCardUI
                var cardUi = root.GetComponent<UpgradeCardUI>();
                var so = new SerializedObject(cardUi);
                so.FindProperty("_titleTMP").objectReferenceValue = titleTmp;
                so.FindProperty("_descriptionTMP").objectReferenceValue = descTmp;
                so.FindProperty("_iconImage").objectReferenceValue = iconImg;
                so.FindProperty("_selectButton").objectReferenceValue = btn;
                so.FindProperty("_categoryBadgeBg").objectReferenceValue = badgeBg;
                so.FindProperty("_categoryBadgeText").objectReferenceValue = badgeTmp;
                so.FindProperty("_newBadgeObj").objectReferenceValue = newGo;
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, UPGRADE_CARD_PREFAB_PATH);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject RebuildLevelUpPanelPrefab()
        {
            EnsureParentDir(LEVELUP_PREFAB_PATH);
            var root = new GameObject("LevelUpPanel", typeof(RectTransform));
            try
            {
                root.layer = 5;
                StretchFull(root.GetComponent<RectTransform>());

                var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
                backdrop.layer = 5;
                backdrop.transform.SetParent(root.transform, false);
                StretchFull(backdrop.GetComponent<RectTransform>());
                var bdImg = backdrop.GetComponent<Image>();
                bdImg.color = COL_BACKDROP;
                bdImg.raycastTarget = true;

                // 1. HeaderGroup độc lập đặt cao phía trên (không kéo 3 thẻ lên theo)
                var headerGroup = new GameObject("HeaderGroup", typeof(RectTransform), typeof(VerticalLayoutGroup));
                headerGroup.layer = 5;
                headerGroup.transform.SetParent(root.transform, false);
                var hRt = headerGroup.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0.5f, 1f);
                hRt.anchorMax = new Vector2(0.5f, 1f);
                hRt.pivot = new Vector2(0.5f, 1f);
                hRt.anchoredPosition = new Vector2(0f, -350f);
                hRt.sizeDelta = new Vector2(1000f, 192f);

                var hvlg = headerGroup.GetComponent<VerticalLayoutGroup>();
                hvlg.spacing = 26f;
                hvlg.childAlignment = TextAnchor.MiddleCenter;
                hvlg.childControlWidth = true;
                hvlg.childControlHeight = true;
                hvlg.childForceExpandWidth = false;
                hvlg.childForceExpandHeight = false;

                // Title Ribbon
                var ribbon = new GameObject("TitleRibbon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                ribbon.layer = 5;
                ribbon.transform.SetParent(headerGroup.transform, false);
                var rLe = ribbon.GetComponent<LayoutElement>();
                rLe.preferredWidth = 760f;
                rLe.preferredHeight = 108f;
                var rImg = ribbon.GetComponent<Image>();
                ApplySlicedFrame(rImg, UiThemeFrameSyncEditor.LoadFrameSprite("Ribbon_Crimson.png"), COL_CRIMSON, 0.25f);
                rImg.raycastTarget = false;

                var titleTmp = CreateTmp(ribbon.transform, "Title", "LÊN CẤP!", 58, FontStyles.Bold, COL_GOLD_TEXT);
                titleTmp.alignment = TextAlignmentOptions.Center;
                var tRt = titleTmp.rectTransform;
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(52f, 14f);
                tRt.offsetMax = new Vector2(-52f, -4f);

                // Subtitle trên nền tối mờ
                var subTmp = CreateTmp(headerGroup.transform, "Subtitle", "Chọn 1 nâng cấp để cường hóa đội hình", 34, FontStyles.Bold, COL_CREAM_TEXT);
                subTmp.alignment = TextAlignmentOptions.Center;
                HudVisualStyleHelper.ApplyTextStyle(subTmp);
                var subLe = subTmp.gameObject.AddComponent<LayoutElement>();
                subLe.preferredWidth = 980f;
                subLe.preferredHeight = 46f;

                // 2. Cards Container căn đúng giữa màn hình
                var cardsGo = new GameObject("CardsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                cardsGo.layer = 5;
                cardsGo.transform.SetParent(root.transform, false);
                var cardsRt = cardsGo.GetComponent<RectTransform>();
                cardsRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardsRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardsRt.pivot = new Vector2(0.5f, 0.5f);
                cardsRt.anchoredPosition = new Vector2(0f, -20f);
                cardsRt.sizeDelta = new Vector2(1040f, 492f);
                var chlg = cardsGo.GetComponent<HorizontalLayoutGroup>();
                chlg.spacing = 26f;
                chlg.childAlignment = TextAnchor.MiddleCenter;
                chlg.childControlWidth = true;
                chlg.childControlHeight = true;
                chlg.childForceExpandWidth = false;
                chlg.childForceExpandHeight = false;

                // 3. Nút Đổi Lại (Reroll all 3 options - 1 lần mỗi lần lên cấp)
                BuildRerollButton(root.transform);

                return PrefabUtility.SaveAsPrefabAsset(root, LEVELUP_PREFAB_PATH);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ApplyOakThemeToSimpleModalPrefab(string prefabPath)
        {
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                ApplyOakThemeToHierarchy(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildRerollButton(Transform parent)
        {
            var btnGo = new GameObject("Btn_Reroll", typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup));
            btnGo.layer = 5;
            btnGo.transform.SetParent(parent, false);

            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -376f);
            rt.sizeDelta = new Vector2(300f, 92f);

            var btnImg = btnGo.GetComponent<Image>();
            ApplySlicedFrame(btnImg, UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png"), COL_CRIMSON, 0.25f);

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = btnImg;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.08f, 0.96f, 0.92f, 1f);
            colors.pressedColor = new Color(0.82f, 0.72f, 0.72f, 1f);
            colors.disabledColor = new Color(0.42f, 0.38f, 0.36f, 0.85f);
            btn.colors = colors;

            var hlg = btnGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 12, 16);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.layer = 5;
            iconGo.transform.SetParent(btnGo.transform, false);
            var iconLe = iconGo.GetComponent<LayoutElement>();
            iconLe.minWidth = 40f;
            iconLe.minHeight = 40f;
            iconLe.preferredWidth = 40f;
            iconLe.preferredHeight = 40f;
            iconLe.flexibleWidth = 0f;
            iconLe.flexibleHeight = 0f;

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = LoadOrImportHudSprite("Assets/_Project/Art/UI/HUD/Hud_Reroll.png");
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            HudVisualStyleHelper.ApplyIconStyle(iconImg);

            var labelTmp = CreateTmp(btnGo.transform, "Label", "Đổi Lại", 32, FontStyles.Bold, COL_GOLD_TEXT);
            labelTmp.alignment = TextAlignmentOptions.Center;
            HudVisualStyleHelper.ApplyTextStyle(labelTmp);
            var labelLe = labelTmp.gameObject.AddComponent<LayoutElement>();
            labelLe.flexibleWidth = 0f;
            labelLe.preferredHeight = 46f;
        }

        private static Sprite LoadOrImportHudSprite(string assetPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null) return sprite;

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void ApplyOakThemeToHierarchy(Transform root)
        {
            if (root == null) return;
            Sprite wood = UiThemeFrameSyncEditor.LoadFrameSprite("WoodFrame_Oak.png");
            Sprite card = UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png");
            Sprite btnRed = UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png");

            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                string n = img.gameObject.name;
                if (n.Contains("Backdrop") || n.Contains("Dim")) continue;
                if (img.GetComponent<Button>() != null)
                {
                    ApplySlicedFrame(img, btnRed, COL_CRIMSON, 0.25f);
                    continue;
                }
                if (n.Contains("Panel") || n.Contains("Window") || n.Contains("Root"))
                {
                    if (img.color.a > 0.4f) ApplySlicedFrame(img, wood, new Color(0.42f, 0.27f, 0.16f, 1f), 0.20f);
                }
                else if (n.Contains("Card") || n.Contains("Item") || n.Contains("Slot"))
                {
                    ApplySlicedFrame(img, card, new Color(0.86f, 0.78f, 0.62f, 1f), 0.25f);
                }
            }
        }

        private static void SyncToGameCanvasPrefab(GameObject levelUpPrefab, GameObject cardPrefab)
        {
            if (!File.Exists(GAME_CANVAS_PREFAB_PATH)) return;
            var root = PrefabUtility.LoadPrefabContents(GAME_CANVAS_PREFAB_PATH);
            try
            {
                ReplaceLevelUpPanelInCanvas(root.transform, levelUpPrefab);
                WireUpgradeManagerInRoot(root.transform, cardPrefab);
                PrefabUtility.SaveAsPrefabAsset(root, GAME_CANVAS_PREFAB_PATH);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SyncToScene(string scenePath, GameObject levelUpPrefab, GameObject cardPrefab)
        {
            if (!File.Exists(scenePath)) return;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Canvas canvas = RunStatsPanelBuilderEditor.FindMainHudCanvasPublic();
            if (canvas != null)
            {
                ReplaceLevelUpPanelInCanvas(canvas.transform, levelUpPrefab);
            }
            WireUpgradeManagerInScene(cardPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ReplaceLevelUpPanelInCanvas(Transform canvasRoot, GameObject levelUpPrefab)
        {
            if (canvasRoot == null || levelUpPrefab == null) return;
            Transform existing = FindChildRecursive(canvasRoot, "LevelUpPanel");
            Transform parent = existing != null ? existing.parent : canvasRoot;
            int siblingIdx = existing != null ? existing.GetSiblingIndex() : parent.childCount;
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var inst = PrefabUtility.InstantiatePrefab(levelUpPrefab, parent) as GameObject;
            if (inst != null)
            {
                inst.name = "LevelUpPanel";
                inst.transform.SetSiblingIndex(siblingIdx);
                SubCanvasPanelUtility.SetVisible(inst, false, UILayerOrder.QUEUED_MODAL);
            }
        }

        private static void WireUpgradeManagerInRoot(Transform root, GameObject cardPrefab)
        {
            var um = root.GetComponentInChildren<UpgradeManager>(true);
            if (um != null) WireUpgradeManager(um, root, cardPrefab);
        }

        private static void WireUpgradeManagerInScene(GameObject cardPrefab)
        {
            var um = Object.FindAnyObjectByType<UpgradeManager>(FindObjectsInactive.Include);
            if (um == null) return;
            Canvas canvas = RunStatsPanelBuilderEditor.FindMainHudCanvasPublic();
            if (canvas != null) WireUpgradeManager(um, canvas.transform, cardPrefab);
        }

        private static void WireUpgradeManager(UpgradeManager um, Transform canvasRoot, GameObject cardPrefab)
        {
            Transform panel = FindChildRecursive(canvasRoot, "LevelUpPanel");
            if (panel == null) return;

            Transform cards = FindChildRecursive(panel, "CardsContainer");
            Transform titleT = FindChildRecursive(panel, "Title");
            Transform subT = FindChildRecursive(panel, "Subtitle");
            Transform rerollBtnT = FindChildRecursive(panel, "Btn_Reroll");
            Transform rerollLblT = rerollBtnT != null ? rerollBtnT.Find("Label") : null;

            var so = new SerializedObject(um);
            so.FindProperty("_levelUpPanel").objectReferenceValue = panel.gameObject;
            if (cards != null) so.FindProperty("_cardsContainer").objectReferenceValue = cards;
            if (cardPrefab != null) so.FindProperty("_cardPrefab").objectReferenceValue = cardPrefab;
            if (titleT != null) so.FindProperty("_headerTitleText").objectReferenceValue = titleT.GetComponent<TMP_Text>();
            if (subT != null) so.FindProperty("_headerSubText").objectReferenceValue = subT.GetComponent<TMP_Text>();
            if (rerollBtnT != null) so.FindProperty("_rerollButton").objectReferenceValue = rerollBtnT.GetComponent<Button>();
            if (rerollLblT != null) so.FindProperty("_rerollButtonText").objectReferenceValue = rerollLblT.GetComponent<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(um);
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

        private static void EnsureParentDir(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static void ApplySlicedFrame(Image img, Sprite sprite, Color fallbackColor, float ppuMultiplier)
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
                img.color = fallbackColor;
            }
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
