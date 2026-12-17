using UnityEngine;

namespace Project_D.Hub
{
    /// <summary>
    /// NPC giao tiếp tại Sảnh Chờ. Đọc dữ liệu từ NpcDialogueDataSO để dễ mở rộng thêm NPC mới.
    /// </summary>
    [RequireComponent(typeof(HubInteractionTrigger))]
    public class HubNpcController : MonoBehaviour
    {
        [SerializeField] private NpcDialogueDataSO _dialogueData;

        private HubInteractionTrigger _trigger;

        public void Configure(NpcDialogueDataSO data)
        {
            _dialogueData = data;
            if (_trigger == null) _trigger = GetComponent<HubInteractionTrigger>();
            if (_trigger != null && _dialogueData != null)
            {
                _trigger.SetPromptText($"Nói chuyện với {_dialogueData.NpcName}");
            }
        }

        private void Awake()
        {
            _trigger = GetComponent<HubInteractionTrigger>();
        }

        private void OnEnable()
        {
            if (_trigger != null) _trigger.OnInteracted += HandleInteracted;
            if (_trigger != null && _dialogueData != null)
            {
                _trigger.SetPromptText($"Nói chuyện với {_dialogueData.NpcName}");
            }
        }

        private void OnDisable()
        {
            if (_trigger != null) _trigger.OnInteracted -= HandleInteracted;
        }

        private void HandleInteracted()
        {
            if (_dialogueData == null || HubDialogueUI.Instance == null) return;
            HubDialogueUI.Instance.ShowDialogue(
                _dialogueData.NpcName,
                _dialogueData.RoleTitle,
                _dialogueData.Portrait,
                _dialogueData.DialogueLines);
        }
    }
}
