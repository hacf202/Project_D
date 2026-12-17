using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Đồng bộ giao diện Oak & Crimson Ribbon sang toàn bộ các Panel còn lại
    /// (SettingsPanel, ShopPanel, RestSitePanel, GameOverPanel, VictoryPanel, MinionMergePanelModal)
    /// trên Prefab và các Scene chính mà không làm mất binding script.
    /// </summary>
    public static class OakUiThemeSyncAllEditor
    {
        private static readonly string[] TARGET_PANEL_PREFABS =
        {
            "Assets/_Project/Prefabs/UI/SettingsPanel.prefab",
            "Assets/_Project/Prefabs/UI/Panels/ShopPanel.prefab",
            "Assets/_Project/Prefabs/UI/Panels/RestSitePanel.prefab",
            "Assets/_Project/Prefabs/UI/Panels/GameOverPanel.prefab",
            "Assets/_Project/Prefabs/UI/Panels/VictoryPanel.prefab",
            "Assets/_Project/Prefabs/UI/Panels/MinionMergePanelModal.prefab",
        };

        private static readonly string[] TARGET_PANEL_NAMES =
        {
            "SettingsPanel",
            "ShopPanel",
            "RestSitePanel",
            "GameOverPanel",
            "VictoryPanel",
            "MinionMergePanelModal",
        };

        private static readonly string[] TARGET_SCENES =
        {
            "Assets/Scenes/InGame.unity",
            "Assets/Scenes/CombatTestSandbox.unity",
        };

        private const string GAME_CANVAS_PREFAB_PATH = "Assets/_Project/Prefabs/UI/GameCanvas.prefab";

        private static readonly Color COL_INK_DARK = new Color(0.11f, 0.065f, 0.035f, 1f);
        private static readonly Color COL_CREAM_TEXT = new Color(0.98f, 0.95f, 0.88f, 1f);
        private static readonly Color COL_GOLD_TEXT = new Color(0.98f, 0.88f, 0.64f, 1f);

        [MenuItem("Project_D/UI/Sync Oak Theme to All Remaining Panels", false, 54)]
        public static void SyncAllRemainingPanels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[OakUiThemeSyncAll] Không thể chạy khi đang ở Play Mode.");
                return;
            }

            UiThemeFrameSyncEditor.EnsureFramesImported();

            int prefabCount = 0;
            for (int i = 0; i < TARGET_PANEL_PREFABS.Length; i++)
            {
                string path = TARGET_PANEL_PREFABS[i];
                if (!File.Exists(path)) continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ApplyOakThemeToPanel(root.transform);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    prefabCount++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            if (File.Exists(GAME_CANVAS_PREFAB_PATH))
            {
                var canvasRoot = PrefabUtility.LoadPrefabContents(GAME_CANVAS_PREFAB_PATH);
                try
                {
                    ApplyToMatchingChildren(canvasRoot.transform);
                    PrefabUtility.SaveAsPrefabAsset(canvasRoot, GAME_CANVAS_PREFAB_PATH);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(canvasRoot);
                }
            }

            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            int sceneCount = 0;
            try
            {
                for (int i = 0; i < TARGET_SCENES.Length; i++)
                {
                    string scenePath = TARGET_SCENES[i];
                    if (!File.Exists(scenePath)) continue;

                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                    for (int c = 0; c < canvases.Length; c++)
                    {
                        ApplyToMatchingChildren(canvases[c].transform);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    sceneCount++;
                }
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
            Debug.Log($"[OakUiThemeSyncAll] Đã đồng bộ Oak & Crimson Theme cho {prefabCount} Prefab và {sceneCount} Scene.");
        }

        private static void ApplyToMatchingChildren(Transform root)
        {
            if (root == null) return;
            for (int i = 0; i < TARGET_PANEL_NAMES.Length; i++)
            {
                Transform panel = FindChildRecursive(root, TARGET_PANEL_NAMES[i]);
                if (panel != null)
                {
                    ApplyOakThemeToPanel(panel);
                    EditorUtility.SetDirty(panel.gameObject);
                }
            }
        }

        public static void ApplyOakThemeToPanel(Transform panelRoot)
        {
            if (panelRoot == null) return;

            Sprite woodFrame = UiThemeFrameSyncEditor.LoadFrameSprite("WoodFrame_Oak.png");
            Sprite parchCard = UiThemeFrameSyncEditor.LoadFrameSprite("Parchment_Card.png");
            Sprite btnCrimson = UiThemeFrameSyncEditor.LoadFrameSprite("Button_Crimson_3D.png");
            Sprite ribbonCrimson = UiThemeFrameSyncEditor.LoadFrameSprite("Ribbon_Crimson.png");
            Sprite hudBarFrame = UiThemeFrameSyncEditor.LoadFrameSprite("HudBar_OakFrame.png");
            Sprite portraitBrass = UiThemeFrameSyncEditor.LoadFrameSprite("PortraitFrame_Brass.png");

            Image[] images = panelRoot.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                string n = img.gameObject.name;

                // Giữ nguyên Backdrop tối mờ, Icon, Fill của Slider, hoặc Sprite riêng không phải khung nền
                if (ContainsAny(n, "Backdrop", "Dim", "Scrim", "Icon", "Handle", "Checkmark")) continue;
                if (img.GetComponentInParent<Slider>() != null) continue;

                Button btn = img.GetComponent<Button>();
                if (btn != null)
                {
                    bool isSecondary = ContainsAny(n, "Tab", "Option", "Secondary", "Toggle");
                    Sprite btnSprite = isSecondary ? parchCard : btnCrimson;
                    ApplySliced(img, btnSprite, isSecondary ? 0.25f : 0.25f);
                    RemoveFlatOutline(img.gameObject);

                    Color btnTextCol = isSecondary ? COL_INK_DARK : COL_CREAM_TEXT;
                    SetDirectTextsColor(img.transform, btnTextCol, makeBold: true);
                    continue;
                }

                if (ContainsAny(n, "Header", "TitleBar", "Ribbon", "Banner") && img.color.a > 0.3f)
                {
                    ApplySliced(img, ribbonCrimson, 0.25f);
                    RemoveFlatOutline(img.gameObject);
                    SetDirectTextsColor(img.transform, COL_GOLD_TEXT, makeBold: true);
                    continue;
                }

                if (ContainsAny(n, "Portrait", "Socket", "AvatarFrame"))
                {
                    ApplySliced(img, portraitBrass, 0.25f);
                    RemoveFlatOutline(img.gameObject);
                    continue;
                }

                if (ContainsAny(n, "PanelRoot", "Window", "Modal", "Container", "Frame") && img.color.a > 0.4f)
                {
                    ApplySliced(img, woodFrame, 0.20f);
                    RemoveFlatOutline(img.gameObject);
                    continue;
                }

                if (ContainsAny(n, "Card", "Section", "Row", "Slot", "Item", "Box", "Body", "Page") && img.color.a > 0.35f)
                {
                    ApplySliced(img, parchCard, 0.25f);
                    RemoveFlatOutline(img.gameObject);
                    SetNonButtonTextsColor(img.transform, COL_INK_DARK);
                }
            }

            // Đồng bộ Slider (SettingsPanel)
            Slider[] sliders = panelRoot.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                Slider s = sliders[i];
                if (s == null) continue;
                Transform bg = s.transform.Find("Background");
                if (bg != null && hudBarFrame != null)
                {
                    var bgImg = bg.GetComponent<Image>();
                    if (bgImg != null) ApplySliced(bgImg, hudBarFrame, 0.5f);
                }
            }
        }

        private static void SetDirectTextsColor(Transform root, Color color, bool makeBold)
        {
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                texts[i].color = color;
                if (makeBold) texts[i].fontStyle |= FontStyles.Bold;
            }
        }

        private static void SetNonButtonTextsColor(Transform root, Color color)
        {
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                if (texts[i].GetComponentInParent<Button>() != null) continue;
                texts[i].color = color;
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

        private static void RemoveFlatOutline(GameObject go)
        {
            var outline = go.GetComponent<Outline>();
            if (outline != null) UnityEngine.Object.DestroyImmediate(outline);
        }

        private static bool ContainsAny(string source, params string[] tokens)
        {
            if (string.IsNullOrEmpty(source)) return false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (source.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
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
    }
}
