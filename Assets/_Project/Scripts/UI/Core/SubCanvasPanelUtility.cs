using UnityEngine;
using UnityEngine.UI;

namespace Project_D.UI
{
    /// <summary>
    /// Thứ tự lớp hiển thị (Sorting Order) chuẩn cho toàn bộ Sub-Canvas Panel.
    /// Giúp kiểm soát thứ tự đè rõ ràng mà không cần sắp xếp lại sibling hierarchy.
    /// </summary>
    public static class UILayerOrder
    {
        public const int HUD_OVERLAY = 10;
        public const int NORMAL_PANEL = 40;
        public const int SETTINGS_PANEL = 50;
        public const int QUEUED_MODAL = 70;
        public const int CRITICAL_OVERRIDE = 100;
    }

    /// <summary>
    /// Helper dùng chung giúp tách các Panel thành Sub-Canvas riêng biệt (Batch Isolation)
    /// và đóng/mở bằng Canvas.enabled + GraphicRaycaster.enabled thay vì làm mờ CanvasGroup.alpha = 0
    /// hay SetActive(false) gây rebuild toàn bộ GameCanvas tổng.
    /// </summary>
    public static class SubCanvasPanelUtility
    {
        public static void SetVisible(
            GameObject panelTarget,
            bool visible,
            int sortingOrder = UILayerOrder.NORMAL_PANEL,
            CanvasGroup legacyCanvasGroup = null)
        {
            if (panelTarget == null) return;

            if (!panelTarget.activeSelf)
            {
                panelTarget.SetActive(true);
            }

            if (!panelTarget.TryGetComponent<Canvas>(out var subCanvas))
            {
                subCanvas = panelTarget.AddComponent<Canvas>();
            }
            subCanvas.overrideSorting = true;
            subCanvas.sortingOrder = sortingOrder;
            subCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            subCanvas.enabled = visible;

            if (!panelTarget.TryGetComponent<GraphicRaycaster>(out var raycaster))
            {
                raycaster = panelTarget.AddComponent<GraphicRaycaster>();
            }
            raycaster.enabled = visible;

            // Đảm bảo CanvasGroup cũ (nếu còn gắn trên Prefab/Scene) không giữ alpha=0 hoặc chặn raycast
            CanvasGroup cg = legacyCanvasGroup != null ? legacyCanvasGroup : panelTarget.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
    }
}
