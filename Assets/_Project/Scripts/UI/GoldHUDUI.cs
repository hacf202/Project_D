using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Meta;

namespace Project_D.UI
{
    public class GoldHUDUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _coinIconImage;
        [SerializeField] private TMP_Text _goldText;

        private void OnEnable()
        {
            MetaProgressionManager.OnGoldChanged += HandleGoldChanged;
            RefreshDisplay();
        }

        private void OnDisable()
        {
            MetaProgressionManager.OnGoldChanged -= HandleGoldChanged;
        }

        private void Start()
        {
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            int gold = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.Gold : 0;
            HandleGoldChanged(gold);
        }

        private void HandleGoldChanged(int newGold)
        {
            if (_goldText != null)
            {
                _goldText.text = newGold.ToString();
            }
        }

        public void Configure(Image coinIconImage, TMP_Text goldText)
        {
            _coinIconImage = coinIconImage;
            _goldText = goldText;
            RefreshDisplay();
        }
    }
}
