using System.Collections.Generic;
using UnityEngine;

namespace Project_D.Player.Data
{
    /// <summary>
    /// Danh mục tập trung toàn bộ Tướng Chính khả dụng (đặt trong Resources/Heroes/HeroDatabase).
    /// </summary>
    [CreateAssetMenu(fileName = "HeroDatabase", menuName = "Project_D/Player/Hero Database")]
    public class HeroDatabaseSO : ScriptableObject
    {
        public const string DEFAULT_RESOURCE_PATH = "Heroes/HeroDatabase";

        [SerializeField] private List<HeroDataSO> _heroes = new List<HeroDataSO>();

        public IReadOnlyList<HeroDataSO> Heroes => _heroes;

        public HeroDataSO GetHero(string heroId)
        {
            if (_heroes == null || _heroes.Count == 0) return null;
            if (!string.IsNullOrEmpty(heroId))
            {
                for (int i = 0; i < _heroes.Count; i++)
                {
                    if (_heroes[i] != null && string.Equals(_heroes[i].HeroId, heroId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return _heroes[i];
                    }
                }
            }
            return DefaultHero;
        }

        public HeroDataSO DefaultHero
        {
            get
            {
                if (_heroes == null) return null;
                for (int i = 0; i < _heroes.Count; i++)
                {
                    if (_heroes[i] != null) return _heroes[i];
                }
                return null;
            }
        }

        public static HeroDatabaseSO LoadDefault()
        {
            var db = Resources.Load<HeroDatabaseSO>(DEFAULT_RESOURCE_PATH);
#if UNITY_EDITOR
            if (db == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:HeroDatabaseSO");
                if (guids.Length > 0)
                {
                    db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroDatabaseSO>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
#endif
            return db;
        }
    }
}
