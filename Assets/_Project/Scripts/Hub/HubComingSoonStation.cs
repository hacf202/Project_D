using UnityEngine;

namespace Project_D.Hub
{
    /// <summary>
    /// Điểm chức năng dự định phát triển sau tại Sảnh Chờ (Bàn Chế Tạo, Khu Vườn, Bảng Thử Thách...).
    /// </summary>
    [RequireComponent(typeof(HubInteractionTrigger))]
    public class HubComingSoonStation : MonoBehaviour
    {
        [SerializeField] private string _featureTitle = "Khu vực đang xây dựng";
        [TextArea(2, 3)]
        [SerializeField] private string _plannedDescription = "Tính năng này đang được phát triển và sẽ mở khóa ở bản cập nhật tới.";

        private HubInteractionTrigger _trigger;

        public void Configure(string featureTitle, string plannedDescription)
        {
            _featureTitle = featureTitle;
            _plannedDescription = plannedDescription;
            if (_trigger == null) _trigger = GetComponent<HubInteractionTrigger>();
            if (_trigger != null)
            {
                _trigger.SetPromptText($"{_featureTitle} (Sắp ra mắt)");
            }
        }

        private void Awake()
        {
            _trigger = GetComponent<HubInteractionTrigger>();
        }

        private void OnEnable()
        {
            if (_trigger != null) _trigger.OnInteracted += HandleInteracted;
            if (_trigger != null)
            {
                _trigger.SetPromptText($"{_featureTitle} (Sắp ra mắt)");
            }
        }

        private void OnDisable()
        {
            if (_trigger != null) _trigger.OnInteracted -= HandleInteracted;
        }

        private void HandleInteracted()
        {
            if (HubDialogueUI.Instance == null) return;
            HubDialogueUI.Instance.ShowNotice(_featureTitle, _plannedDescription);
        }
    }
}
