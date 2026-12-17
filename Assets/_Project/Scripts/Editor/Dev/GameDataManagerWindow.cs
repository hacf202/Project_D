#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Dungeon.Room;
using Project_D.Dungeon.Run;
using Project_D.Dungeon.UI;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Hub;
using Project_D.Meta;
using Project_D.Minions;
using Project_D.Player.Data;
using Project_D.Upgrades;

namespace Project_D.EditorTools
{
    /// <summary>
    /// Bảng điều khiển Dev tập trung (All-in-One) để duyệt, tìm kiếm, điều hướng liên kết chéo
    /// giữa các ScriptableObject (Back/Forward + Outgoing Links + Referenced By),
    /// tạo mới, đổi tên, nhân bản và chỉnh sửa tối ưu toàn bộ dữ liệu game.
    /// </summary>
    public class GameDataManagerWindow : EditorWindow
    {
        private enum DataCategory
        {
            All,
            Heroes,
            Enemies,
            Minions,
            WeaponsAndGear,
            Passives,
            SkillsAndAttacks,
            UpgradesAndBuffs,
            DungeonAndHub,
        }

        private enum SortMode
        {
            NameAsc,
            TypeThenName,
            UnsavedFirst,
        }

        private sealed class CategoryDef
        {
            public DataCategory Category;
            public string Label;
            public string DefaultFolder;
            public Type[] Types;
        }

        private sealed class AssetEntry
        {
            public ScriptableObject Asset;
            public string Path;
            public string Name;
            public string TypeName;
            public DataCategory Category;
            public Texture PreviewIcon;
        }

        private sealed class LinkEntry
        {
            public string FieldLabel;
            public AssetEntry Target;
        }

        private static readonly CategoryDef[] Categories =
        {
            new CategoryDef
            {
                Category = DataCategory.All,
                Label = "Tất cả",
                DefaultFolder = "Assets/_Project/ScriptableObjects",
                Types = Array.Empty<Type>(),
            },
            new CategoryDef
            {
                Category = DataCategory.Heroes,
                Label = "Tướng & Player",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Player",
                Types = new[] { typeof(HeroDataSO), typeof(HeroDatabaseSO), typeof(PlayerDataSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.Enemies,
                Label = "Quái vật",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Enemies",
                Types = new[] { typeof(EnemyDataSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.Minions,
                Label = "Lính & Tiến hóa",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Minions",
                Types = new[] { typeof(MinionDataSO), typeof(MinionDatabaseSO), typeof(MergeRecipeSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.WeaponsAndGear,
                Label = "Vũ khí & Trang bị",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Weapons",
                Types = new[] { typeof(WeaponDataSO), typeof(EquipmentDataSO), typeof(EquipmentDatabaseSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.Passives,
                Label = "Nội tại (Passive)",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Abilities",
                Types = new[] { typeof(PassiveAbilitySO) },
            },
            new CategoryDef
            {
                Category = DataCategory.SkillsAndAttacks,
                Label = "Skill & Đòn đánh",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Attacks",
                Types = new[] { typeof(EnemyAttackSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.UpgradesAndBuffs,
                Label = "Buff & Nâng cấp",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Upgrades",
                Types = new[] { typeof(UpgradeDataSO) },
            },
            new CategoryDef
            {
                Category = DataCategory.DungeonAndHub,
                Label = "Hầm ngục & Sảnh",
                DefaultFolder = "Assets/_Project/ScriptableObjects/Dungeon",
                Types = new[]
                {
                    typeof(RoomVariationSO), typeof(RoomWaveConfigSO), typeof(RoomDatabaseSO),
                    typeof(RunMapConfigSO), typeof(PortalVisualConfigSO), typeof(HudIconConfigSO),
                    typeof(NpcDialogueDataSO)
                },
            },
        };

        private readonly List<AssetEntry> _allEntries = new List<AssetEntry>(128);
        private readonly List<AssetEntry> _filteredEntries = new List<AssetEntry>(128);
        private readonly Dictionary<ScriptableObject, AssetEntry> _entryByAsset = new Dictionary<ScriptableObject, AssetEntry>();
        private readonly Dictionary<DataCategory, int> _categoryCounts = new Dictionary<DataCategory, int>();

        // Lịch sử điều hướng Back / Forward & Liên kết chéo (cached mỗi lần chọn)
        private readonly List<string> _navHistory = new List<string>(32);
        private int _navIndex = -1;
        private readonly List<LinkEntry> _outgoingLinks = new List<LinkEntry>(16);
        private readonly List<AssetEntry> _incomingLinks = new List<AssetEntry>(16);
        private bool _showLinksSection = true;
        private string _renameBuffer = string.Empty;

        private DataCategory _selectedCategory = DataCategory.All;
        private SortMode _sortMode = SortMode.NameAsc;
        private string _searchQuery = string.Empty;
        private AssetEntry _selectedEntry;
        private Editor _cachedInspector;

        private Vector2 _sidebarScroll;
        private Vector2 _listScroll;
        private Vector2 _inspectorScroll;

        [MenuItem("Project_D/Dev/Game Data Manager", false, 5)]
        public static void OpenWindow()
        {
            var win = GetWindow<GameDataManagerWindow>("Game Data Manager");
            win.minSize = new Vector2(1040f, 620f);
            win.Show();
        }

        private void OnEnable()
        {
            RefreshCatalog();
        }

        private void OnDisable()
        {
            DestroyCachedInspector();
        }

        private void OnProjectChange()
        {
            RefreshCatalog();
            Repaint();
        }

        private void DestroyCachedInspector()
        {
            if (_cachedInspector != null)
            {
                DestroyImmediate(_cachedInspector);
                _cachedInspector = null;
            }
        }

        private void RefreshCatalog()
        {
            _allEntries.Clear();
            _entryByAsset.Clear();
            _categoryCounts.Clear();
            foreach (var cat in Categories)
            {
                _categoryCounts[cat.Category] = 0;
            }

            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var cat in Categories)
            {
                if (cat.Category == DataCategory.All) continue;

                foreach (Type baseType in cat.Types)
                {
                    string[] guids = AssetDatabase.FindAssets($"t:{baseType.Name}", new[] { "Assets/_Project" });
                    for (int i = 0; i < guids.Length; i++)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                        if (string.IsNullOrEmpty(path) || !seenPaths.Add(path)) continue;

                        var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                        if (so == null) continue;

                        var entry = new AssetEntry
                        {
                            Asset = so,
                            Path = path,
                            Name = so.name,
                            TypeName = so.GetType().Name,
                            Category = cat.Category,
                            PreviewIcon = AssetPreview.GetAssetPreview(so) ?? AssetPreview.GetMiniThumbnail(so),
                        };
                        _allEntries.Add(entry);
                        _entryByAsset[so] = entry;
                        _categoryCounts[cat.Category]++;
                    }
                }
            }

            _categoryCounts[DataCategory.All] = _allEntries.Count;
            if (_selectedEntry != null)
            {
                _selectedEntry = _allEntries.FirstOrDefault(e => e.Path == _selectedEntry.Path);
                RebuildLinksForSelected();
            }

            ApplyFilterAndSort();
        }

        private void ApplyFilterAndSort()
        {
            _filteredEntries.Clear();
            string q = (_searchQuery ?? string.Empty).Trim();

            for (int i = 0; i < _allEntries.Count; i++)
            {
                var entry = _allEntries[i];
                if (_selectedCategory != DataCategory.All && entry.Category != _selectedCategory) continue;
                if (!string.IsNullOrEmpty(q) &&
                    entry.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    entry.TypeName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
                _filteredEntries.Add(entry);
            }

            _filteredEntries.Sort((a, b) =>
            {
                if (_sortMode == SortMode.UnsavedFirst)
                {
                    int da = EditorUtility.IsDirty(a.Asset) ? 0 : 1;
                    int db = EditorUtility.IsDirty(b.Asset) ? 0 : 1;
                    if (da != db) return da.CompareTo(db);
                }
                else if (_sortMode == SortMode.TypeThenName)
                {
                    int tc = string.Compare(a.TypeName, b.TypeName, StringComparison.OrdinalIgnoreCase);
                    if (tc != 0) return tc;
                }
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
        }

        private GUIStyle _tabStyle;
        private GUIStyle _tabSelectedStyle;
        private GUIStyle _listItemStyle;
        private GUIStyle _linkBtnStyle;
        private GUIStyle _linkFieldLabelStyle;

        private void EnsureStyles()
        {
            if (_tabStyle != null) return;

            _tabStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 12,
                fixedHeight = 32f,
                padding = new RectOffset(10, 8, 4, 4),
            };

            _tabSelectedStyle = new GUIStyle(_tabStyle)
            {
                fontStyle = FontStyle.Bold,
            };
            _tabSelectedStyle.normal.textColor = Color.white;
            _tabSelectedStyle.hover.textColor = Color.white;

            _listItemStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                richText = true,
                wordWrap = false,
                fontSize = 12,
                padding = new RectOffset(6, 6, 3, 3),
            };

            _linkBtnStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 12,
                fixedHeight = 25f,
                padding = new RectOffset(10, 10, 3, 3),
                margin = new RectOffset(2, 4, 2, 2),
            };

            _linkFieldLabelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 11,
                fixedHeight = 25f,
            };
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawTopToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawCategorySidebar();
            DrawAssetListPane();
            DrawInspectorPane();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            // Back / Forward điều hướng lịch sử link
            using (new EditorGUI.DisabledScope(_navIndex <= 0))
            {
                if (GUILayout.Button("<", EditorStyles.toolbarButton, GUILayout.Width(26f)))
                {
                    NavigateHistory(_navIndex - 1);
                }
            }
            using (new EditorGUI.DisabledScope(_navIndex < 0 || _navIndex >= _navHistory.Count - 1))
            {
                if (GUILayout.Button(">", EditorStyles.toolbarButton, GUILayout.Width(26f)))
                {
                    NavigateHistory(_navIndex + 1);
                }
            }

            GUILayout.Label("Dev Data Manager", EditorStyles.boldLabel, GUILayout.Width(125f));

            EditorGUI.BeginChangeCheck();
            _searchQuery = EditorGUILayout.TextField(_searchQuery, EditorStyles.toolbarSearchField, GUILayout.ExpandWidth(true));
            if (EditorGUI.EndChangeCheck())
            {
                ApplyFilterAndSort();
            }

            if (GUILayout.Button("X", EditorStyles.toolbarButton, GUILayout.Width(22f)) && !string.IsNullOrEmpty(_searchQuery))
            {
                _searchQuery = string.Empty;
                GUI.FocusControl(null);
                ApplyFilterAndSort();
            }

            EditorGUI.BeginChangeCheck();
            _sortMode = (SortMode)EditorGUILayout.EnumPopup(_sortMode, EditorStyles.toolbarPopup, GUILayout.Width(115f));
            if (EditorGUI.EndChangeCheck())
            {
                ApplyFilterAndSort();
            }

            if (GUILayout.Button("+ Tạo mới", EditorStyles.toolbarDropDown, GUILayout.Width(86f)))
            {
                ShowCreateMenu();
            }

            if (GUILayout.Button("Làm mới", EditorStyles.toolbarButton, GUILayout.Width(68f)))
            {
                RefreshCatalog();
            }

            if (GUILayout.Button("Lưu tất cả", EditorStyles.toolbarButton, GUILayout.Width(72f)))
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[GameDataManager] Đã lưu toàn bộ ScriptableObject.");
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCategorySidebar()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(205f), GUILayout.ExpandHeight(true));
            _sidebarScroll = EditorGUILayout.BeginScrollView(_sidebarScroll);

            GUILayout.Space(6f);
            foreach (var cat in Categories)
            {
                int count = _categoryCounts.TryGetValue(cat.Category, out int c) ? c : 0;
                bool isSelected = _selectedCategory == cat.Category;

                Color prevBg = GUI.backgroundColor;
                if (isSelected) GUI.backgroundColor = new Color(0.20f, 0.48f, 0.85f, 1f);

                if (GUILayout.Button($" {cat.Label}  ({count})", isSelected ? _tabSelectedStyle : _tabStyle))
                {
                    _selectedCategory = cat.Category;
                    ApplyFilterAndSort();
                }

                GUI.backgroundColor = prevBg;
                GUILayout.Space(2f);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawAssetListPane()
        {
            EditorGUILayout.BeginVertical("box", GUILayout.Width(310f), GUILayout.ExpandHeight(true));
            EditorGUILayout.LabelField($"Danh sách ({_filteredEntries.Count})", EditorStyles.boldLabel);

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            for (int i = 0; i < _filteredEntries.Count; i++)
            {
                var entry = _filteredEntries[i];
                bool isSelected = _selectedEntry != null && _selectedEntry.Path == entry.Path;
                bool isDirty = entry.Asset != null && EditorUtility.IsDirty(entry.Asset);

                Color prevBg = GUI.backgroundColor;
                if (isSelected) GUI.backgroundColor = new Color(0.22f, 0.48f, 0.84f, 1f);

                EditorGUILayout.BeginHorizontal("box");
                if (entry.PreviewIcon != null)
                {
                    GUILayout.Label(entry.PreviewIcon, GUILayout.Width(28f), GUILayout.Height(28f));
                }

                string dirtyMark = isDirty ? " <color=#FFD54F>*</color>" : string.Empty;
                string subCol = isSelected ? "#DCEBFF" : "#9AA4B8";
                string labelText = $"<b>{entry.Name}</b>{dirtyMark}\n<size=10><color={subCol}>{entry.TypeName}</color></size>";
                if (GUILayout.Button(labelText, _listItemStyle, GUILayout.ExpandWidth(true), GUILayout.Height(36f)))
                {
                    SelectEntry(entry, recordHistory: true);
                }
                EditorGUILayout.EndHorizontal();

                GUI.backgroundColor = prevBg;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawInspectorPane()
        {
            EditorGUILayout.BeginVertical("box", GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            if (_selectedEntry == null || _selectedEntry.Asset == null)
            {
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField("Chọn một đối tượng ở cột giữa để xem, chuyển link và chỉnh sửa.", EditorStyles.centeredGreyMiniLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndVertical();
                return;
            }

            // Header Actions + Rename nhanh
            EditorGUILayout.BeginHorizontal();
            _renameBuffer = EditorGUILayout.TextField(_renameBuffer, GUILayout.MinWidth(180f));
            if (GUILayout.Button("Đổi tên", GUILayout.Width(64f)) &&
                !string.IsNullOrWhiteSpace(_renameBuffer) &&
                _renameBuffer != _selectedEntry.Name)
            {
                RenameSelected(_renameBuffer.Trim());
            }
            if (GUILayout.Button("Lưu", GUILayout.Width(44f)))
            {
                EditorUtility.SetDirty(_selectedEntry.Asset);
                AssetDatabase.SaveAssets();
            }
            if (GUILayout.Button("Ping", GUILayout.Width(46f)))
            {
                EditorGUIUtility.PingObject(_selectedEntry.Asset);
                Selection.activeObject = _selectedEntry.Asset;
            }
            if (GUILayout.Button("Nhân bản", GUILayout.Width(68f)))
            {
                DuplicateSelected();
            }
            Color prevCol = GUI.color;
            GUI.color = new Color(1f, 0.55f, 0.55f, 1f);
            if (GUILayout.Button("Xóa", GUILayout.Width(44f)))
            {
                DeleteSelected();
                GUI.color = prevCol;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }
            GUI.color = prevCol;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField($"{_selectedEntry.TypeName}  •  {_selectedEntry.Path}", EditorStyles.miniLabel);

            // Khối Liên Kết Dữ Liệu (Click để nhảy thẳng tới ScriptableObject liên quan)
            DrawCrossReferenceLinksSection();

            EditorGUILayout.Space(4f);
            _inspectorScroll = EditorGUILayout.BeginScrollView(_inspectorScroll);
            if (_cachedInspector == null || _cachedInspector.target != _selectedEntry.Asset)
            {
                DestroyCachedInspector();
                Editor.CreateCachedEditor(_selectedEntry.Asset, null, ref _cachedInspector);
            }

            if (_cachedInspector != null)
            {
                EditorGUI.BeginChangeCheck();
                _cachedInspector.OnInspectorGUI();
                if (EditorGUI.EndChangeCheck())
                {
                    EditorUtility.SetDirty(_selectedEntry.Asset);
                    RebuildLinksForSelected();
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawCrossReferenceLinksSection()
        {
            int totalLinks = _outgoingLinks.Count + _incomingLinks.Count;
            _showLinksSection = EditorGUILayout.Foldout(_showLinksSection, $"Liên kết dữ liệu ({totalLinks}) — ấn để chuyển tới", true, EditorStyles.foldoutHeader);
            if (!_showLinksSection || totalLinks == 0) return;

            EditorGUILayout.BeginVertical("helpbox");

            if (_outgoingLinks.Count > 0)
            {
                EditorGUILayout.LabelField("Đang trỏ tới (Outgoing):", EditorStyles.boldLabel);
                for (int i = 0; i < _outgoingLinks.Count; i++)
                {
                    var link = _outgoingLinks[i];
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label(link.FieldLabel, _linkFieldLabelStyle, GUILayout.Width(155f));
                    if (GUILayout.Button($"→  {link.Target.Name}  ({link.Target.TypeName})", _linkBtnStyle, GUILayout.ExpandWidth(true)))
                    {
                        SelectEntry(link.Target, recordHistory: true, switchCategory: true);
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            if (_incomingLinks.Count > 0)
            {
                if (_outgoingLinks.Count > 0) EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField("Được dùng bởi (Referenced By):", EditorStyles.boldLabel);
                for (int i = 0; i < _incomingLinks.Count; i++)
                {
                    var src = _incomingLinks[i];
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label(src.TypeName, _linkFieldLabelStyle, GUILayout.Width(155f));
                    if (GUILayout.Button($"←  {src.Name}", _linkBtnStyle, GUILayout.ExpandWidth(true)))
                    {
                        SelectEntry(src, recordHistory: true, switchCategory: true);
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void RebuildLinksForSelected()
        {
            _outgoingLinks.Clear();
            _incomingLinks.Clear();
            if (_selectedEntry == null || _selectedEntry.Asset == null) return;

            // 1. Outgoing links từ các SerializedProperty dạng ObjectReference
            var seenOut = new HashSet<ScriptableObject>();
            var so = new SerializedObject(_selectedEntry.Asset);
            var it = so.GetIterator();
            bool enterChildren = true;
            while (it.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (it.propertyType == SerializedPropertyType.ObjectReference &&
                    it.objectReferenceValue is ScriptableObject refSo &&
                    refSo != _selectedEntry.Asset &&
                    _entryByAsset.TryGetValue(refSo, out var targetEntry) &&
                    seenOut.Add(refSo))
                {
                    _outgoingLinks.Add(new LinkEntry
                    {
                        FieldLabel = it.displayName,
                        Target = targetEntry,
                    });
                }
            }

            // 2. Incoming links (Reverse lookup) từ các asset khác trong danh mục
            for (int i = 0; i < _allEntries.Count; i++)
            {
                var candidate = _allEntries[i];
                if (candidate.Asset == null || candidate.Asset == _selectedEntry.Asset) continue;

                var cSo = new SerializedObject(candidate.Asset);
                var cit = cSo.GetIterator();
                bool cEnter = true;
                while (cit.NextVisible(cEnter))
                {
                    cEnter = true;
                    if (cit.propertyType == SerializedPropertyType.ObjectReference &&
                        cit.objectReferenceValue == _selectedEntry.Asset)
                    {
                        _incomingLinks.Add(candidate);
                        break;
                    }
                }
            }
        }

        private void SelectEntry(AssetEntry entry, bool recordHistory, bool switchCategory = false)
        {
            if (entry == null) return;

            if (switchCategory && _selectedCategory != DataCategory.All && _selectedCategory != entry.Category)
            {
                _selectedCategory = entry.Category;
                _searchQuery = string.Empty;
                ApplyFilterAndSort();
            }

            _selectedEntry = entry;
            _renameBuffer = entry.Name;
            _inspectorScroll = Vector2.zero;
            DestroyCachedInspector();
            GUI.FocusControl(null);

            if (recordHistory)
            {
                if (_navIndex < _navHistory.Count - 1)
                {
                    _navHistory.RemoveRange(_navIndex + 1, _navHistory.Count - 1 - _navIndex);
                }
                if (_navHistory.Count == 0 || _navHistory[_navHistory.Count - 1] != entry.Path)
                {
                    _navHistory.Add(entry.Path);
                    _navIndex = _navHistory.Count - 1;
                }
            }

            RebuildLinksForSelected();
            if (entry.Asset != null)
            {
                Selection.activeObject = entry.Asset;
            }
        }

        private void NavigateHistory(int targetIndex)
        {
            if (targetIndex < 0 || targetIndex >= _navHistory.Count) return;
            string path = _navHistory[targetIndex];
            var entry = _allEntries.FirstOrDefault(e => e.Path == path);
            if (entry == null) return;
            _navIndex = targetIndex;
            SelectEntry(entry, recordHistory: false, switchCategory: true);
        }

        private void ShowCreateMenu()
        {
            var menu = new GenericMenu();
            foreach (var cat in Categories)
            {
                if (cat.Category == DataCategory.All) continue;
                if (_selectedCategory != DataCategory.All && _selectedCategory != cat.Category) continue;

                foreach (Type baseType in cat.Types)
                {
                    if (!baseType.IsAbstract)
                    {
                        AddCreateMenuItem(menu, $"{cat.Label}/{baseType.Name}", baseType, cat.DefaultFolder);
                    }
                    else
                    {
                        var derived = TypeCache.GetTypesDerivedFrom(baseType);
                        foreach (Type sub in derived)
                        {
                            if (sub.IsAbstract || sub.IsGenericType) continue;
                            AddCreateMenuItem(menu, $"{cat.Label}/{baseType.Name}/{sub.Name}", sub, cat.DefaultFolder);
                        }
                    }
                }
            }
            menu.ShowAsContext();
        }

        private void AddCreateMenuItem(GenericMenu menu, string label, Type type, string folder)
        {
            menu.AddItem(new GUIContent(label), false, () =>
            {
                EnsureFolder(folder);
                var instance = ScriptableObject.CreateInstance(type);
                string uniquePath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/New_{type.Name}.asset");
                AssetDatabase.CreateAsset(instance, uniquePath);
                AssetDatabase.SaveAssets();
                RefreshCatalog();
                var created = _allEntries.FirstOrDefault(e => e.Path == uniquePath);
                if (created != null) SelectEntry(created, recordHistory: true);
            });
        }

        private void RenameSelected(string newName)
        {
            if (_selectedEntry == null || string.IsNullOrEmpty(_selectedEntry.Path)) return;
            string err = AssetDatabase.RenameAsset(_selectedEntry.Path, newName);
            if (!string.IsNullOrEmpty(err))
            {
                Debug.LogWarning($"[GameDataManager] Không thể đổi tên: {err}");
                return;
            }
            string dir = Path.GetDirectoryName(_selectedEntry.Path)?.Replace('\\', '/');
            string newPath = $"{dir}/{newName}.asset";
            AssetDatabase.SaveAssets();
            RefreshCatalog();
            var renamed = _allEntries.FirstOrDefault(e => e.Path == newPath);
            if (renamed != null) SelectEntry(renamed, recordHistory: true);
        }

        private void DuplicateSelected()
        {
            if (_selectedEntry == null || string.IsNullOrEmpty(_selectedEntry.Path)) return;
            string copyPath = AssetDatabase.GenerateUniqueAssetPath(_selectedEntry.Path);
            if (AssetDatabase.CopyAsset(_selectedEntry.Path, copyPath))
            {
                AssetDatabase.SaveAssets();
                RefreshCatalog();
                var created = _allEntries.FirstOrDefault(e => e.Path == copyPath);
                if (created != null) SelectEntry(created, recordHistory: true);
            }
        }

        private void DeleteSelected()
        {
            if (_selectedEntry == null || string.IsNullOrEmpty(_selectedEntry.Path)) return;
            if (!EditorUtility.DisplayDialog("Xác nhận xóa Asset",
                $"Bạn có chắc muốn xóa vĩnh viễn:\n{_selectedEntry.Path}?", "Xóa", "Hủy"))
            {
                return;
            }

            string path = _selectedEntry.Path;
            DestroyCachedInspector();
            _selectedEntry = null;
            _outgoingLinks.Clear();
            _incomingLinks.Clear();
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.SaveAssets();
            RefreshCatalog();
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder)?.Replace('\\', '/');
            string name = Path.GetFileName(assetFolder);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
#endif
