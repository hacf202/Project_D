#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

namespace Project_D.UI.Editor
{
    /// <summary>
    /// Tạo Font Asset TMP cho font chính (Baloo2-VariableFont_wght.ttf), cấu hình làm font mặc định trong TMP Settings,
    /// nạp sẵn bảng ký tự ASCII + Tiếng Việt, và thay thế toàn bộ Text/TMP_Text trong Prefab & Scene.
    /// </summary>
    public static class FontReplacementEditor
    {
        public const string PRIMARY_TTF_PATH = "Assets/_Project/Fonts/Baloo2-VariableFont_wght.ttf";
        public const string PRIMARY_SDF_PATH = "Assets/_Project/Fonts/Baloo2-VariableFont_wght SDF.asset";
        public const string BOLD_TTF_PATH = "Assets/_Project/Fonts/Baloo2-Bold.ttf";
        public const string BOLD_SDF_PATH = "Assets/_Project/Fonts/Baloo2-Bold SDF.asset";
        private const string FALLBACK_SDF_PATH = "Assets/_Project/Fonts/Roboto-Bold SDF.asset";
        private const string TMP_SETTINGS_PATH = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string PREFAB_SEARCH_ROOT = "Assets/_Project/Prefabs";
        private static readonly string[] TARGET_SCENES =
        {
            "Assets/Scenes/InGame.unity",
            "Assets/Scenes/CombatTestSandbox.unity"
        };

        private const string PREBAKED_CHARACTERS =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
            "ĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
            "ẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
            "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
            "ỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ" +
            "–—…•°×÷±≤≥";

        [InitializeOnLoadMethod]
        private static void AutoApplyIfFontAssetMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                if (File.Exists(PRIMARY_TTF_PATH) && !File.Exists(PRIMARY_SDF_PATH))
                {
                    ApplyFontProjectWide();
                    return;
                }

                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PRIMARY_SDF_PATH);
                bool needsBoldPair = File.Exists(BOLD_TTF_PATH)
                    && existing != null
                    && (existing.fontWeightTable == null || existing.fontWeightTable.Length <= 7 || existing.fontWeightTable[7].regularTypeface == null);

                if (existing != null && (existing.boldSpacing > 2f || existing.faceInfo.lineHeight > existing.faceInfo.pointSize * 1.3f || needsBoldPair))
                {
                    PrepopulateAndConfigureFallback(existing, wireBoldPair: true);
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[FontReplacement] Đã đồng bộ Baloo2-Bold & tinh chỉnh khoảng cách chữ/dòng cho {existing.name}.");
                }
            };
        }

        [MenuItem("Project_D/UI/Apply Primary Font Project-Wide", false, 52)]
        public static void ApplyFontProjectWide()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FontReplacement] Vui lòng tắt Play Mode trước khi thay font toàn dự án.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(PRIMARY_TTF_PATH);
            if (ttf == null)
            {
                Debug.LogError($"[FontReplacement] Không tìm thấy font TTF tại: {PRIMARY_TTF_PATH}");
                return;
            }

            TMP_FontAsset sdf = EnsurePrimarySdfAsset(ttf);
            if (sdf == null)
            {
                Debug.LogError($"[FontReplacement] Không thể tạo TMP_FontAsset cho {PRIMARY_TTF_PATH}!");
                return;
            }

            UpdateTmpSettings(sdf);
            int prefabChanged = ReplaceFontInPrefabs(sdf, ttf);
            int sceneChanged = ReplaceFontInScenes(sdf, ttf);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00FF88><b>[FontReplacement]</b></color> Đã chuyển toàn dự án sang font <b>{sdf.name}</b>! Cập nhật {prefabChanged} Prefab và {sceneChanged} Scene.");
        }

        public static TMP_FontAsset EnsurePrimarySdfAsset(Font ttf = null)
        {
            return EnsureSdfAsset(PRIMARY_TTF_PATH, PRIMARY_SDF_PATH, ttf, wireBoldPair: true);
        }

        private static TMP_FontAsset EnsureSdfAsset(string ttfPath, string sdfPath, Font ttfOverride, bool wireBoldPair)
        {
            Font ttf = ttfOverride != null ? ttfOverride : AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (ttf == null) return null;

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
            if (existing != null)
            {
                PrepopulateAndConfigureFallback(existing, wireBoldPair);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            TMP_FontAsset sdf = TMP_FontAsset.CreateFontAsset(
                ttf,
                56,
                6,
                GlyphRenderMode.SDFAA,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);

            if (sdf == null) return null;

            string baseName = Path.GetFileNameWithoutExtension(ttfPath);
            sdf.name = $"{baseName} SDF";
            AssetDatabase.CreateAsset(sdf, sdfPath);

            PrepopulateAndConfigureFallback(sdf, wireBoldPair);

            if (sdf.atlasTextures != null)
            {
                for (int i = 0; i < sdf.atlasTextures.Length; i++)
                {
                    if (sdf.atlasTextures[i] == null) continue;
                    sdf.atlasTextures[i].name = $"{sdf.name} Atlas_{i}";
                    if (!AssetDatabase.Contains(sdf.atlasTextures[i]))
                    {
                        AssetDatabase.AddObjectToAsset(sdf.atlasTextures[i], sdf);
                    }
                }
            }

            if (sdf.material != null)
            {
                sdf.material.name = $"{sdf.name} Material";
                if (!AssetDatabase.Contains(sdf.material))
                {
                    AssetDatabase.AddObjectToAsset(sdf.material, sdf);
                }
            }

            // Lưu GUID font gốc nếu serialized field tồn tại
            var so = new SerializedObject(sdf);
            var guidProp = so.FindProperty("m_SourceFontFileGUID");
            if (guidProp != null)
            {
                guidProp.stringValue = AssetDatabase.AssetPathToGUID(ttfPath);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(sdf);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
        }

        private static void PrepopulateAndConfigureFallback(TMP_FontAsset sdf, bool wireBoldPair)
        {
            if (sdf == null) return;

            sdf.TryAddCharacters(PREBAKED_CHARACTERS, out _, includeFontFeatures: true);

            // Thu gọn khoảng cách chữ & khoảng cách dòng mặc định (đặc biệt boldSpacing=7 của TMP quá rộng với Baloo 2)
            sdf.normalSpacingOffset = -1.5f;
            sdf.boldSpacing = 0.5f;

            var fi = sdf.faceInfo;
            if (fi.pointSize > 0)
            {
                fi.lineHeight = Mathf.Round(fi.pointSize * 1.16f);
                fi.ascentLine = Mathf.Round(fi.pointSize * 0.88f);
                fi.descentLine = -Mathf.Round(fi.pointSize * 0.27f);
                sdf.faceInfo = fi;
            }

            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FALLBACK_SDF_PATH);
            if (fallback != null && fallback != sdf)
            {
                if (sdf.fallbackFontAssetTable == null)
                {
                    sdf.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }
                if (!sdf.fallbackFontAssetTable.Contains(fallback))
                {
                    sdf.fallbackFontAssetTable.Add(fallback);
                }
            }

            // Gắn Baloo2-Bold SDF vào fontWeightTable (SemiBold/Bold/Heavy/Black) để hết cảnh báo Ellipsis ở chữ Bold
            if (wireBoldPair && File.Exists(BOLD_TTF_PATH))
            {
                TMP_FontAsset boldSdf = EnsureSdfAsset(BOLD_TTF_PATH, BOLD_SDF_PATH, null, wireBoldPair: false);
                if (boldSdf != null)
                {
                    var weightSo = new SerializedObject(sdf);
                    var tableProp = weightSo.FindProperty("m_FontWeightTable");
                    if (tableProp != null && tableProp.isArray)
                    {
                        if (tableProp.arraySize < 10) tableProp.arraySize = 10;
                        for (int w = 6; w <= 9; w++)
                        {
                            var elem = tableProp.GetArrayElementAtIndex(w);
                            var regProp = elem.FindPropertyRelative("regularTypeface");
                            if (regProp != null) regProp.objectReferenceValue = boldSdf;
                        }
                        weightSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else if (sdf.fontWeightTable != null && sdf.fontWeightTable.Length >= 10)
                    {
                        for (int w = 6; w <= 9; w++)
                        {
                            var pair = sdf.fontWeightTable[w];
                            pair.regularTypeface = boldSdf;
                            sdf.fontWeightTable[w] = pair;
                        }
                    }
                }
            }

            sdf.ReadFontAssetDefinition();
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, sdf);
        }

        private static void UpdateTmpSettings(TMP_FontAsset primarySdf)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TMP_SETTINGS_PATH);
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var defaultProp = so.FindProperty("m_defaultFontAsset");
            if (defaultProp != null)
            {
                defaultProp.objectReferenceValue = primarySdf;
            }

            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FALLBACK_SDF_PATH);
            var fallbackListProp = so.FindProperty("m_fallbackFontAssets");
            if (fallbackListProp != null && fallbackListProp.isArray && fallback != null && fallback != primarySdf)
            {
                fallbackListProp.arraySize = 1;
                fallbackListProp.GetArrayElementAtIndex(0).objectReferenceValue = fallback;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static int ReplaceFontInPrefabs(TMP_FontAsset primarySdf, Font primaryTtf)
        {
            int count = 0;
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PREFAB_SEARCH_ROOT });

            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (ReplaceFontsUnderRoot(root, primarySdf, primaryTtf))
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        count++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return count;
        }

        private static int ReplaceFontInScenes(TMP_FontAsset primarySdf, Font primaryTtf)
        {
            int count = 0;
            string prevScene = SceneManager.GetActiveScene().path;
            try
            {
                for (int i = 0; i < TARGET_SCENES.Length; i++)
                {
                    string scenePath = TARGET_SCENES[i];
                    if (!File.Exists(scenePath)) continue;

                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    bool changed = false;
                    var roots = scene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++)
                    {
                        if (ReplaceFontsUnderRoot(roots[r], primarySdf, primaryTtf))
                        {
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                        count++;
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                {
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
                }
            }
            return count;
        }

        private static bool ReplaceFontsUnderRoot(GameObject root, TMP_FontAsset primarySdf, Font primaryTtf)
        {
            if (root == null) return false;
            bool changed = false;

            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp == null) continue;
                if (tmp.font != primarySdf)
                {
                    tmp.font = primarySdf;
                    if (primarySdf.material != null)
                    {
                        tmp.fontSharedMaterial = primarySdf.material;
                    }
                    EditorUtility.SetDirty(tmp);
                    changed = true;
                }
            }

            if (primaryTtf != null)
            {
                foreach (var legacyText in root.GetComponentsInChildren<Text>(true))
                {
                    if (legacyText == null) continue;
                    if (legacyText.font != primaryTtf)
                    {
                        legacyText.font = primaryTtf;
                        EditorUtility.SetDirty(legacyText);
                        changed = true;
                    }
                }
            }

            return changed;
        }
    }
}
#endif
