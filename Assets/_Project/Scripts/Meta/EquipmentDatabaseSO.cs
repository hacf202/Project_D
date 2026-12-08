using System.Collections.Generic;
using UnityEngine;

namespace Project_D.Meta
{
    [CreateAssetMenu(fileName = "EquipmentDatabase", menuName = "Project_D/Meta/Equipment Database")]
    public class EquipmentDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<EquipmentDataSO> _items = new List<EquipmentDataSO>();

        public IReadOnlyList<EquipmentDataSO> Items => _items;

        public EquipmentDataSO GetById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;

            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (item != null && item.ItemId == itemId)
                {
                    return item;
                }
            }
            return null;
        }

        public void SetItems(List<EquipmentDataSO> items)
        {
            _items = items ?? new List<EquipmentDataSO>();
        }
    }
}
