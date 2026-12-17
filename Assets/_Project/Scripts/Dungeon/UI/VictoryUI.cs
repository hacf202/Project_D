using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Project_D.Player;
using Project_D.Dungeon.Run;
using Project_D.UI;

namespace Project_D.Dungeon.UI
{
    public class VictoryUI : MonoBehaviour
    {
        public static VictoryUI Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Summary Info")]
        [SerializeField] private TMP_Text _timeSummaryText;
        [SerializeField] private TMP_Text _levelSummaryText;
        [SerializeField] private TMP_Text _soulsSummaryText;
        [SerializeField] private TMP_Text _goldRewardSummaryText;

        [Header("Navigation & Buttons")]
        [SerializeField] private string _lobbySceneName = "Lobby";
        [SerializeField] private Button _restartRunButton;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_canvasGroup == null && _panel != null)
            {
                _canvasGroup = _panel.GetComponent<CanvasGroup>();
            }

            HidePanel();

            if (_restartRunButton != null)
            {
                _restartRunButton.onClick.AddListener(OnRestartRunClicked);
            }
        }

        private void OnEnable()
        {
            RunManager.OnRunCompleted += HandleRunCompleted;
        }

        private void OnDisable()
        {
            RunManager.OnRunCompleted -= HandleRunCompleted;
        }

        private void HandleRunCompleted()
        {
            ShowPanel();

            // Tạm dừng thế giới game qua Critical Pause (Dọn sạch các modal đang chờ)
            Project_D.Core.PanelQueueManager.Instance.RequestCriticalPause(this, "RunCompleted");

            // 1. Thời gian hoàn thành
            int totalSeconds = (int)Time.timeSinceLevelLoad;
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            if (_timeSummaryText != null)
            {
                _timeSummaryText.text = $"Thời Gian: {minutes:00}:{seconds:00}";
            }

            // 2. Cấp độ đạt được
            int level = PlayerStats.Instance != null ? PlayerStats.Instance.CurrentLevel : 1;
            if (_levelSummaryText != null)
            {
                _levelSummaryText.text = $"Cấp Độ: Cấp {level}";
            }

            // 3. Tổng số Souls thu thập (game dùng Souls thay vì tiền)
            int souls = RunManager.Instance != null ? RunManager.Instance.CurrentSouls : 0;
            if (_soulsSummaryText != null)
            {
                _soulsSummaryText.text = souls.ToString();
            }
            if (_goldRewardSummaryText != null)
            {
                _goldRewardSummaryText.gameObject.SetActive(false);
            }

            Debug.Log("<color=gold><b>[VICTORY POPUP]</b></color> Hiển thị bảng vinh danh chiến thắng Run 13 tầng!");
        }

        private void OnRestartRunClicked()
        {
            // BẮT BUỘC khôi phục timeScale = 1 trước khi chuyển Scene
            Project_D.Core.PanelQueueManager.Instance.ForceResumeAll("VictoryReturnLobby");

            if (!string.IsNullOrWhiteSpace(_lobbySceneName) && Application.CanStreamedLevelBeLoaded(_lobbySceneName))
            {
                Debug.Log($"<color=green>[VICTORY -> LOBBY]</color> Quay về Lobby ({_lobbySceneName})...");
                SceneManager.LoadScene(_lobbySceneName);
            }
            else
            {
                Debug.LogWarning($"[VictoryUI] Không tìm thấy Scene '{_lobbySceneName}' trong Build Settings, tải lại Scene hiện tại.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void ShowPanel()
        {
            SubCanvasPanelUtility.SetVisible(_panel != null ? _panel : gameObject, true, UILayerOrder.CRITICAL_OVERRIDE, _canvasGroup);
        }

        private void HidePanel()
        {
            SubCanvasPanelUtility.SetVisible(_panel != null ? _panel : gameObject, false, UILayerOrder.CRITICAL_OVERRIDE, _canvasGroup);
        }
    }
}
