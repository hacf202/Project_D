using UnityEngine;

namespace Project_D.Hub
{
    /// <summary>
    /// Dữ liệu hội thoại cho NPC tại Sảnh Chờ (Lobby).
    /// Tạo thêm NPC mới chỉ cần tạo asset ScriptableObject mới mà không cần sửa code.
    /// </summary>
    [CreateAssetMenu(fileName = "NpcDialogue_New", menuName = "Project_D/Hub/NPC Dialogue Data")]
    public class NpcDialogueDataSO : ScriptableObject
    {
        [SerializeField] private string _npcName = "NPC";
        [SerializeField] private string _roleTitle = "Cư dân Sảnh Chờ";
        [SerializeField] private Sprite _portrait;
        [TextArea(2, 4)]
        [SerializeField] private string[] _dialogueLines =
        {
            "Chào mừng chiến binh đến với Sảnh Chờ!",
            "Hãy chọn tướng ở cánh trái rồi tiến vào Cổng Hầm Ngục phía trên nhé."
        };

        public string NpcName => _npcName;
        public string RoleTitle => _roleTitle;
        public Sprite Portrait => _portrait;
        public string[] DialogueLines => _dialogueLines;
    }
}
