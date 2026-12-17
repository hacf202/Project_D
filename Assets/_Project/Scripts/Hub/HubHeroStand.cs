using UnityEngine;
using TMPro;
using Project_D.Core;
using Project_D.Meta;
using Project_D.Player.Data;

namespace Project_D.Hub
{
    /// <summary>
    /// Bệ chọn nhân vật trong Sảnh Chờ (kiểu Living Room của Soul Knight):
    /// người chơi lại gần và bấm [E] / chạm để đổi trực tiếp sang tướng đó.
    /// </summary>
    [RequireComponent(typeof(HubInteractionTrigger))]
    public class HubHeroStand : MonoBehaviour
    {
        [SerializeField] private HeroDataSO _heroData;
        [SerializeField] private SpriteRenderer _heroPreviewRenderer;
        [SerializeField] private SimpleSpriteStripAnimator _heroAnimator;
        [SerializeField] private TMP_Text _nameLabel;

        private HubInteractionTrigger _trigger;

        public void Configure(HeroDataSO heroData, SpriteRenderer heroPreviewRenderer, TMP_Text nameLabel, SimpleSpriteStripAnimator heroAnimator = null)
        {
            _heroData = heroData;
            _heroPreviewRenderer = heroPreviewRenderer;
            _heroAnimator = heroAnimator != null ? heroAnimator : (heroPreviewRenderer != null ? heroPreviewRenderer.GetComponent<SimpleSpriteStripAnimator>() : null);
            _nameLabel = nameLabel;
            if (_heroAnimator != null && _heroData != null && _heroData.Tier1Visuals.IdleFrames != null && _heroData.Tier1Visuals.IdleFrames.Length > 0)
            {
                _heroAnimator.Configure(_heroData.Tier1Visuals.IdleFrames, 6f, true);
            }
            RefreshVisual();
        }

        private void Awake()
        {
            _trigger = GetComponent<HubInteractionTrigger>();
        }

        private void OnEnable()
        {
            if (_trigger != null) _trigger.OnInteracted += HandleInteracted;
            MetaProgressionManager.OnSelectedHeroChanged += HandleSelectedHeroChanged;
            RefreshVisual();
        }

        private void OnDisable()
        {
            if (_trigger != null) _trigger.OnInteracted -= HandleInteracted;
            MetaProgressionManager.OnSelectedHeroChanged -= HandleSelectedHeroChanged;
        }

        private void HandleSelectedHeroChanged(string _)
        {
            RefreshVisual();
        }

        private void HandleInteracted()
        {
            if (_heroData == null) return;

            if (MetaProgressionManager.Instance != null)
            {
                MetaProgressionManager.Instance.SelectHero(_heroData.HeroId);
            }

            if (HubDialogueUI.Instance != null)
            {
                HubDialogueUI.Instance.ShowNotice(
                    _heroData.HeroName,
                    $"Đã chọn {_heroData.HeroName} ({_heroData.RoleTitle}). Tiến lên cổng phía trên để bắt đầu Run!");
            }
        }

        private void RefreshVisual()
        {
            if (_heroData == null) return;

            string activeId = MetaProgressionManager.Instance != null
                ? MetaProgressionManager.Instance.SelectedHeroId
                : string.Empty;
            bool isSelected = string.Equals(activeId, _heroData.HeroId, System.StringComparison.OrdinalIgnoreCase);

            if (_heroPreviewRenderer != null)
            {
                if (_heroData.Portrait != null) _heroPreviewRenderer.sprite = _heroData.Portrait;
                _heroPreviewRenderer.color = isSelected
                    ? new Color(1f, 1f, 1f, 0.28f)
                    : Color.white;
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = isSelected
                    ? $"<color=#69F0AE>{_heroData.HeroName} (Đang chọn)</color>"
                    : _heroData.HeroName;
            }

            if (_trigger != null)
            {
                _trigger.SetPromptText(isSelected ? $"{_heroData.HeroName} (Đang dùng)" : $"Chọn {_heroData.HeroName}");
            }
        }
    }
}
