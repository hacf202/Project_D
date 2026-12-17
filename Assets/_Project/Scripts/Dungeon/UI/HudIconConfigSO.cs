using System;
using System.Collections.Generic;
using UnityEngine;
using Project_D.Dungeon.Run;

namespace Project_D.Dungeon.UI
{
    /// <summary>
    /// Data container mapping HUD indicators and RunNodeType categories to pixel-art sprites.
    /// </summary>
    [CreateAssetMenu(fileName = "HudIconConfigSO", menuName = "Project_D/UI/HUD Icon Config")]
    public class HudIconConfigSO : ScriptableObject
    {
        [Serializable]
        public struct RoomTypeIconEntry
        {
            public RunNodeType NodeType;
            public Sprite Icon;
        }

        [Header("Core HUD Indicators")]
        [SerializeField] private Sprite _soulIcon;
        [SerializeField] private Sprite _enemyIcon;
        [SerializeField] private Sprite _waveFilledIcon;
        [SerializeField] private Sprite _waveEmptyIcon;

        [Header("Room Type Icons")]
        [SerializeField] private List<RoomTypeIconEntry> _roomIcons = new List<RoomTypeIconEntry>();

        private Dictionary<RunNodeType, Sprite> _roomIconLookup;

        public Sprite SoulIcon => _soulIcon;
        public Sprite EnemyIcon => _enemyIcon;
        public Sprite WaveFilledIcon => _waveFilledIcon;
        public Sprite WaveEmptyIcon => _waveEmptyIcon;

        private void OnEnable()
        {
            RebuildLookup();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            RebuildLookup();
        }
#endif

        public void RebuildLookup()
        {
            if (_roomIconLookup == null)
            {
                _roomIconLookup = new Dictionary<RunNodeType, Sprite>();
            }
            else
            {
                _roomIconLookup.Clear();
            }

            if (_roomIcons == null) return;
            for (int i = 0; i < _roomIcons.Count; i++)
            {
                var entry = _roomIcons[i];
                if (entry.Icon != null)
                {
                    _roomIconLookup[entry.NodeType] = entry.Icon;
                }
            }
        }

        public Sprite GetRoomIcon(RunNodeType nodeType)
        {
            if (_roomIconLookup == null)
            {
                RebuildLookup();
            }

            return _roomIconLookup != null && _roomIconLookup.TryGetValue(nodeType, out var sprite)
                ? sprite
                : null;
        }
    }
}
