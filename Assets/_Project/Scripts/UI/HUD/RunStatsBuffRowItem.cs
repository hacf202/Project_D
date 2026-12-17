using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Project_D.UI
{
    /// <summary>
    /// Component đại diện cho một dòng Buff / Nội tại trong RunStatsPanel (Zero-GC pooling).
    /// Toàn bộ tham chiếu UI được bind sẵn trong Prefab qua RunStatsPanelBuilderEditor.
    /// </summary>
    public class RunStatsBuffRowItem : MonoBehaviour
    {
        [SerializeField] private Image _accentBar;
        [SerializeField] private GameObject _iconSocket;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private GameObject _badgeObj;
        [SerializeField] private Image _badgeBg;
        [SerializeField] private TMP_Text _badgeText;
        [SerializeField] private TMP_Text _descText;
        [SerializeField] private Sprite _fallbackIcon;

        public void Configure(
            Image accentBar,
            GameObject iconSocket,
            Image iconImage,
            TMP_Text titleText,
            GameObject badgeObj,
            Image badgeBg,
            TMP_Text badgeText,
            TMP_Text descText)
        {
            _accentBar = accentBar;
            _iconSocket = iconSocket;
            _iconImage = iconImage;
            _titleText = titleText;
            _badgeObj = badgeObj;
            _badgeBg = badgeBg;
            _badgeText = badgeText;
            _descText = descText;
        }

        public void SetFallbackIcon(Sprite fallbackIcon)
        {
            _fallbackIcon = fallbackIcon;
        }

        public void Bind(Sprite icon, string title, string description, string badgeText, Color accentColor)
        {
            if (_accentBar != null) _accentBar.color = accentColor;

            Sprite displayIcon = icon != null ? icon : _fallbackIcon;
            bool hasIcon = displayIcon != null;
            if (_iconSocket != null) _iconSocket.SetActive(hasIcon);
            if (_iconImage != null && hasIcon)
            {
                _iconImage.sprite = displayIcon;
                _iconImage.enabled = true;
            }

            if (_titleText != null)
            {
                _titleText.text = string.IsNullOrEmpty(title) ? "Nâng cấp" : title;
            }

            if (_descText != null)
            {
                bool hasDesc = !string.IsNullOrEmpty(description);
                _descText.gameObject.SetActive(hasDesc);
                if (hasDesc) _descText.text = description;
            }

            bool showBadge = !string.IsNullOrEmpty(badgeText);
            if (_badgeObj != null) _badgeObj.SetActive(showBadge);
            if (showBadge)
            {
                if (_badgeText != null)
                {
                    _badgeText.text = badgeText;
                    _badgeText.color = new Color(0.98f, 0.95f, 0.88f, 1f);
                }
                if (_badgeBg != null)
                {
                    _badgeBg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.96f);
                }
            }
        }
    }
}
