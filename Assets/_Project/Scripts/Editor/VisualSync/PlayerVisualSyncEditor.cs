#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Project_D.Core;
using Project_D.Player.Data;

namespace Project_D.Player.Editor
{
    /// <summary>
    /// Copies and slices the Witchhunter Inquisitor Tier 1 animation pack for the Player character,
    /// replaces the legacy Animator/Run strip on Player.prefab with UnitStateSpriteAnimator,
    /// and aligns the Player CircleCollider2D hitbox to match the 32x32 sprite body.
    /// </summary>
    public static class PlayerVisualSyncEditor
    {
        private const string SOURCE_DIR = @"D:\AssetGame123\characters\witchhunter_inquisitor\tier_1";
        private const string PLAYER_ART_DIR = "Assets/_Project/Art/Characters/Player/Witchhunter";
        private const string PLAYER_PREFAB_PATH = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string PLAYER_DATA_PATH = "Assets/_Project/ScriptableObjects/Player/Default_PlayerData.asset";
        private const string PLAYER_SHADOW_PATH = PLAYER_ART_DIR + "/Witchhunter_shadow.png";
        private const float PPU = 16f;
        private const float PLAYER_WALK_FPS = 10f;

        public static void SyncFromMenu()
        {
            SyncPlayerVisuals(logSummary: true);
        }

        public static void SyncPlayerVisuals(bool logSummary)
        {
            EnsureFolder(PLAYER_ART_DIR);

            CopyStrip("Witchhunter_idle_strip.png");
            CopyStrip("Witchhunter_walk_strip.png");
            CopyStrip("Witchhunter_attack_strip.png");
            CopyStrip("Witchhunter_die_strip.png");
            CreateOrUpdateFootShadowTexture();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var idle = SliceStrip($"{PLAYER_ART_DIR}/Witchhunter_idle_strip.png", 32, 4);
            var walk = SliceStrip($"{PLAYER_ART_DIR}/Witchhunter_walk_strip.png", 32, 4);
            var attack = SliceStrip($"{PLAYER_ART_DIR}/Witchhunter_attack_strip.png", 32, 5);
            var die = SliceStrip($"{PLAYER_ART_DIR}/Witchhunter_die_strip.png", 32, 4);
            Sprite shadowSprite = ConfigureFootShadowSprite();

            bool prefabUpdated = UpdatePlayerPrefab(idle, walk, attack, die, shadowSprite);
            UpdatePlayerPortrait(idle.Length > 0 ? idle[0] : null);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logSummary)
            {
                Debug.Log($"[PlayerVisualSync] Synced Witchhunter ({idle.Length}/{walk.Length}/{attack.Length}/{die.Length} frames, walkFps={PLAYER_WALK_FPS}), FootShadow={shadowSprite != null}, PrefabUpdated={prefabUpdated}.");
            }
        }

        private static void CopyStrip(string fileName)
        {
            string src = Path.Combine(SOURCE_DIR, fileName);
            string dst = Path.GetFullPath($"{PLAYER_ART_DIR}/{fileName}");
            if (File.Exists(src))
            {
                File.Copy(src, dst, true);
            }
        }

        private static Sprite[] SliceStrip(string assetPath, int cellSize, int frameCount)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[PlayerVisualSync] Missing strip: {assetPath}");
                return Array.Empty<Sprite>();
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
#pragma warning disable 0618
            var metas = new SpriteMetaData[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * cellSize, 0, cellSize, cellSize),
                    alignment = (int)SpriteAlignment.Custom,
                    // 0.42f centers Witchhunter's spine/boots horizontally (ignoring overhanging scarf/pistol)
                    pivot = new Vector2(0.42f, 0.34f),
                };
            }
            importer.spritesheet = metas;
#pragma warning restore 0618
            importer.SaveAndReimport();

            var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s) list.Add(s);
            }
            list.Sort((a, b) => ExtractTrailingIndex(a.name).CompareTo(ExtractTrailingIndex(b.name)));
            return list.ToArray();
        }

        private static int ExtractTrailingIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static void CreateOrUpdateFootShadowTexture()
        {
            const int W = 16;
            const int H = 8;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            float cx = (W - 1) * 0.5f;
            float cy = (H - 1) * 0.5f;
            const float rx = 5.4f;
            const float ry = 2.2f;

            var pixels = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float dy = (y - cy) / ry;
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - cx) / rx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= 0.62f)
                        pixels[y * W + x] = new Color32(12, 10, 22, 150);
                    else if (dist <= 0.96f)
                        pixels[y * W + x] = new Color32(16, 14, 28, 88);
                    else
                        pixels[y * W + x] = new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(Path.GetFullPath(PLAYER_SHADOW_PATH), png);
        }

        private static Sprite ConfigureFootShadowSprite()
        {
            var importer = AssetImporter.GetAtPath(PLAYER_SHADOW_PATH) as TextureImporter;
            if (importer == null) return null;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(PLAYER_SHADOW_PATH);
        }

        private static bool UpdatePlayerPrefab(Sprite[] idle, Sprite[] walk, Sprite[] attack, Sprite[] die, Sprite shadowSprite)
        {
            if (!File.Exists(PLAYER_PREFAB_PATH)) return false;

            GameObject root = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB_PATH);
            try
            {
                root.transform.localScale = Vector3.one;

                if (root.TryGetComponent<Animator>(out var legacyAnimator))
                {
                    UnityEngine.Object.DestroyImmediate(legacyAnimator);
                }

                SpriteRenderer sr;
                if (root.TryGetComponent<SpriteRenderer>(out sr))
                {
                    sr.sprite = idle.Length > 0 ? idle[0] : null;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                }

                Transform shadowTf = root.transform.Find("FootShadow");
                if (shadowTf == null)
                {
                    var shadowGo = new GameObject("FootShadow");
                    shadowGo.transform.SetParent(root.transform, false);
                    shadowTf = shadowGo.transform;
                }
                shadowTf.localPosition = new Vector3(-0.07f, -0.53f, 0f);
                shadowTf.localRotation = Quaternion.identity;
                shadowTf.localScale = Vector3.one;

                if (!shadowTf.TryGetComponent<SpriteRenderer>(out var shadowSr))
                {
                    shadowSr = shadowTf.gameObject.AddComponent<SpriteRenderer>();
                }
                shadowSr.sprite = shadowSprite;
                shadowSr.color = Color.white;
                if (sr != null) shadowSr.sharedMaterial = sr.sharedMaterial;
                shadowSr.sortingOrder = -3;

                if (!root.TryGetComponent<UnitStateSpriteAnimator>(out var anim))
                {
                    anim = root.AddComponent<UnitStateSpriteAnimator>();
                }
                anim.Configure(idle, walk, attack, die, 5f, PLAYER_WALK_FPS, 10f, 10f, allowMoveInterruptAttack: true);

                if (root.TryGetComponent<CircleCollider2D>(out var col))
                {
                    col.isTrigger = false;
                    col.offset = new Vector2(0f, 0.02f);
                    col.radius = 0.38f;
                }

                if (root.TryGetComponent<PlayerController>(out var pc))
                {
                    var pcSo = new SerializedObject(pc);
                    pcSo.FindProperty("_spriteRenderer").objectReferenceValue = sr;
                    pcSo.FindProperty("_footShadow").objectReferenceValue = shadowTf;
                    pcSo.FindProperty("_footShadowOffsetX").floatValue = -0.07f;
                    pcSo.FindProperty("_footShadowOffsetY").floatValue = -0.53f;
                    pcSo.FindProperty("_referenceWalkSpeed").floatValue = 5f;
                    pcSo.ApplyModifiedPropertiesWithoutUndo();
                }

                if (root.TryGetComponent<PlayerHealth>(out var ph))
                {
                    var phSo = new SerializedObject(ph);
                    phSo.FindProperty("_spriteRenderer").objectReferenceValue = sr;
                    phSo.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PLAYER_PREFAB_PATH);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdatePlayerPortrait(Sprite portrait)
        {
            if (portrait == null) return;
            var data = AssetDatabase.LoadAssetAtPath<PlayerDataSO>(PLAYER_DATA_PATH);
            if (data == null) return;

            var so = new SerializedObject(data);
            var prop = so.FindProperty("_portrait");
            if (prop != null)
            {
                prop.objectReferenceValue = portrait;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
