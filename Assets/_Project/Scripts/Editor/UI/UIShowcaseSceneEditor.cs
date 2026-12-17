using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Tạo scene Assets/Scenes/UIShowcase.unity chứa GameCanvas và thanh công cụ bật/tắt nhanh
    /// toàn bộ Panel (Bảng Chỉ Số, LevelUp, Settings, Shop, RestSite, GameOver, Victory, MinionMerge).
    /// </summary>
    public static class UIShowcaseSceneEditor
    {
        private const string SHOWCASE_SCENE_PATH = "Assets/Scenes/UIShowcase.unity";
        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";

        private static readonly (string name, string label, string prefabPath)[] PANEL_SPECS =
        {
            ("RunStatsModalRoot", "Bảng Chỉ Số", "Assets/_Project/Prefabs/UI/RunStatsPanel.prefab"),
            ("LevelUpPanel", "LevelUp", "Assets/_Project/Prefabs/UI/Panels/LevelUpPanel.prefab"),
            ("SettingsPanel", "Settings", "Assets/_Project/Prefabs/UI/SettingsPanel.prefab"),
            ("ShopPanel", "Shop", "Assets/_Project/Prefabs/UI/Panels/ShopPanel.prefab"),
            ("RestSitePanel", "Rest Site", "Assets/_Project/Prefabs/UI/Panels/RestSitePanel.prefab"),
            ("GameOverPanel", "Game Over", "Assets/_Project/Prefabs/UI/Panels/GameOverPanel.prefab"),
            ("VictoryPanel", "Victory", "Assets/_Project/Prefabs/UI/Panels/VictoryPanel.prefab"),
            ("MinionMergePanelModal", "Minion Merge", "Assets/_Project/Prefabs/UI/Panels/MinionMergePanelModal.prefab"),
        };

        [MenuItem("Project_D/UI/Create & Open UIShowcase Scene", false, 55)]
        public static void CreateAndOpenShowcaseScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[UIShowcase] Không thể tạo Scene khi đang ở Play Mode.");
                return;
            }

            UiThemeFrameSyncEditor.EnsureFramesImported();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera nền tối hầm ngục
            var camGo = new GameObject("Main Camera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.10f, 0.14f, 1f);
            camGo.tag = "MainCamera";

            // 2. EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 3. GameCanvas
            GameObject canvasGo = null;
            var canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GAME_CANVAS_PREFAB_PATH);
            if (canvasPrefab != null)
            {
                canvasGo = PrefabUtility.InstantiatePrefab(canvasPrefab) as GameObject;
            }
            else
            {
                canvasGo = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var c = canvasGo.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            // Thu thập toàn bộ Panel để gắn vào Toolbar
            var entries = new List<UIShowcaseController.PanelEntry>();
            for (int i = 0; i < PANEL_SPECS.Length; i++)
            {
                var (targetName, label, prefabPath) = PANEL_SPECS[i];
                Transform found = FindChildRecursive(canvasGo.transform, targetName);
                if (found == null && File.Exists(prefabPath))
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (pf != null)
                    {
                        var inst = PrefabUtility.InstantiatePrefab(pf, canvasGo.transform) as GameObject;
                        if (inst != null)
                        {
                            found = FindChildRecursive(inst.transform, targetName) ?? inst.transform;
                        }
                    }
                }
                if (found != null)
                {
                    entries.Add(new UIShowcaseController.PanelEntry { Label = label, Target = found.gameObject });
                }
            }

            // 4. Fill sample data for LevelUpPanel & HUD
            PopulateShowcaseSampleData(canvasGo.transform);

            // 5. Toolbar nổi (Canvas riêng sortingOrder = 500 để luôn bấm được kể cả khi đang mở Modal)
            BuildShowcaseToolbar(entries);

            EnsureDir(SHOWCASE_SCENE_PATH);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SHOWCASE_SCENE_PATH);
            AssetDatabase.Refresh();
            Debug.Log($"[UIShowcase] Đã tạo và mở scene kiểm tra UI: {SHOWCASE_SCENE_PATH} ({entries.Count} panels).");
        }

        private static void BuildShowcaseToolbar(List<UIShowcaseController.PanelEntry> entries)
        {
            var tbCanvasGo = new GameObject("UIShowcaseToolbarCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIShowcaseController));
            tbCanvasGo.layer = 5;
            var c = tbCanvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 500;

            var scaler = tbCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var ctrl = tbCanvasGo.GetComponent<UIShowcaseController>();
            ctrl.SetEntries(entries);

            var barGo = new GameObject("Toolbar", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup));
            barGo.layer = 5;
            barGo.transform.SetParent(tbCanvasGo.transform, false);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 12f);
            barRt.sizeDelta = new Vector2(-24f, 136f);

            var barImg = barGo.GetComponent<Image>();
            barImg.color = new Color(0.06f, 0.07f, 0.10f, 0.88f);

            var grid = barGo.GetComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(12, 12, 10, 10);
            grid.cellSize = new Vector2(196f, 52f);
            grid.spacing = new Vector2(8f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;

            Sprite btnSprite = UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontReplacementEditor.PRIMARY_SDF_PATH)
                              ?? TMP_Settings.defaultFontAsset;

            for (int i = 0; i < entries.Count; i++)
            {
                int capturedIdx = i;
                Button btn = CreateToolbarButton(barGo.transform, entries[i].Label, btnSprite, font);
                UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btn.onClick, ctrl.ShowOnly, capturedIdx);
            }

            Button hideBtn = CreateToolbarButton(barGo.transform, "Ẩn Tất Cả", btnSprite, font);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(hideBtn.onClick, ctrl.HideAll);
        }

        private static Button CreateToolbarButton(Transform parent, string label, Sprite sprite, TMP_FontAsset font)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.25f;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.57f, 0.17f, 0.20f, 1f);
            }

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.layer = 5;
            txtGo.transform.SetParent(go.transform, false);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 20;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.98f, 0.95f, 0.88f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            var trt = tmp.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);
            return btn;
        }

        private static void PopulateShowcaseSampleData(Transform canvasRoot)
        {
            if (canvasRoot == null) return;

            // Sample 3 UpgradeCards inside LevelUpPanel
            Transform cardsContainer = FindChildRecursive(canvasRoot, "CardsContainer");
            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Upgrades/UpgradeCard.prefab");
            if (cardsContainer != null && cardPrefab != null && cardsContainer.childCount == 0)
            {
                string[] sampleCardPaths =
                {
                    "Assets/_Project/ScriptableObjects/Upgrades/card_summon_catfolk_duelist_t1.asset",
                    "Assets/_Project/ScriptableObjects/Upgrades/card_ability_guardian_shield.asset",
                    "Assets/_Project/ScriptableObjects/Upgrades/card_damage_heavy_rounds.asset",
                };
                for (int i = 0; i < sampleCardPaths.Length; i++)
                {
                    var data = AssetDatabase.LoadAssetAtPath<Project_D.Upgrades.UpgradeDataSO>(sampleCardPaths[i]);
                    if (data == null)
                    {
                        string[] any = AssetDatabase.FindAssets("t:UpgradeDataSO");
                        if (i < any.Length)
                        {
                            data = AssetDatabase.LoadAssetAtPath<Project_D.Upgrades.UpgradeDataSO>(AssetDatabase.GUIDToAssetPath(any[i]));
                        }
                    }
                    var cardGo = PrefabUtility.InstantiatePrefab(cardPrefab, cardsContainer) as GameObject;
                    if (cardGo != null && data != null)
                    {
                        var ui = cardGo.GetComponent<UpgradeCardUI>();
                        if (ui != null) ui.Setup(data, null);
                    }
                }
            }

            // Sample HUD text values
            SetTmp(canvasRoot, "FloorText", "Tầng: 3/13");
            SetTmp(canvasRoot, "SoulsText", "85");
            SetTmp(canvasRoot, "RemainingEnemiesText", "4 / 12");
            SetTmp(canvasRoot, "TimerText", "02:15");
            SetTmp(canvasRoot, "LvText", "Lv. 5");
            SetTmp(canvasRoot, "HPText", "840 / 960");

            // Sample RunStatsPanel values
            Transform statsPanel = FindChildRecursive(canvasRoot, "RunStatsPanel");
            if (statsPanel != null)
            {
                SetTmp(statsPanel, "Name", "Witchhunter");
                SetTmp(statsPanel, "Sub", "Tier 1 · Xạ Thủ Phán Quyết");
                SetTmp(statsPanel, "Extra", "Cấp 5 · Hạ 21 quái");
                Transform portraitT = FindChildRecursive(statsPanel, "Portrait");
                if (portraitT != null)
                {
                    var pImg = portraitT.GetComponent<Image>();
                    var heroData = AssetDatabase.LoadAssetAtPath<Project_D.Player.Data.HeroDataSO>("Assets/_Project/ScriptableObjects/Player/PlayerData_Witchhunter.asset");
                    if (pImg != null && heroData != null && heroData.Portrait != null)
                    {
                        pImg.sprite = heroData.Portrait;
                        pImg.enabled = true;
                        Transform mono = FindChildRecursive(statsPanel, "Monogram");
                        if (mono != null) mono.gameObject.SetActive(false);
                    }
                }
                string[] sampleVals = { "840/960", "18", "4,48", "5,8", "2", "8m", "4,4m", "+2/s" };
                for (int i = 0; i < sampleVals.Length; i++)
                {
                    Transform tile = FindChildRecursive(statsPanel, $"StatTile_{i}");
                    if (tile != null) SetTmp(tile, "Value", sampleVals[i]);
                }
            }
        }

        private static void SetTmp(Transform root, string objName, string text)
        {
            Transform t = FindChildRecursive(root, objName);
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp != null) tmp.text = text;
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

        private static void EnsureDir(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
    }
}
