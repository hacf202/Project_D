using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.Core;

namespace Project_D.Hub
{
    /// <summary>
    /// Thành phần phát hiện người chơi lại gần + hiển thị bong bóng [E] / chạm mobile dùng chung cho các điểm tương tác ở Lobby.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HubInteractionTrigger : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<HubInteractionTrigger> _inRangeTriggers = new System.Collections.Generic.List<HubInteractionTrigger>(8);

        [SerializeField] private string _promptText = "Tương tác";
        [SerializeField] private Vector3 _bubbleOffset = new Vector3(0f, 1.35f, 0f);

        private GameObject _promptBubble;
        private TMP_Text _promptLabel;
        private Camera _mainCamera;
        private Transform _playerTransform;
        private bool _isPlayerInRange;

        public event Action OnInteracted;

        public void SetPromptText(string text)
        {
            _promptText = text;
            if (_promptLabel != null)
            {
                _promptLabel.text = $"<color=#FFD700><b>[E]</b></color> {_promptText}";
            }
        }

        private void Awake()
        {
            _mainCamera = Camera.main;
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            EnsurePromptBubble();
            if (_promptBubble != null)
            {
                _promptBubble.SetActive(false);
            }
        }

        private void EnsurePromptBubble()
        {
            if (_promptBubble != null) return;

            var bubbleGo = new GameObject("PromptBubble");
            bubbleGo.transform.SetParent(transform, false);
            bubbleGo.transform.localPosition = _bubbleOffset;

            var tmp = bubbleGo.AddComponent<TextMeshPro>();
            tmp.text = $"<color=#FFD700><b>[E]</b></color> {_promptText}";
            tmp.fontSize = 3.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 100;
            tmp.rectTransform.sizeDelta = new Vector2(4.5f, 1f);

            var boxCol = bubbleGo.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = true;
            boxCol.size = new Vector2(1.7f, 0.65f);

            _promptBubble = bubbleGo;
            _promptLabel = tmp;
        }

        private void OnDisable()
        {
            _inRangeTriggers.Remove(this);
            _isPlayerInRange = false;
            if (_promptBubble != null) _promptBubble.SetActive(false);
        }

        private bool IsClosestInRange()
        {
            if (!_isPlayerInRange || _playerTransform == null) return false;
            HubInteractionTrigger best = null;
            float bestDistSqr = float.MaxValue;
            Vector3 pPos = _playerTransform.position;

            for (int i = _inRangeTriggers.Count - 1; i >= 0; i--)
            {
                var t = _inRangeTriggers[i];
                if (t == null || !t._isPlayerInRange)
                {
                    _inRangeTriggers.RemoveAt(i);
                    continue;
                }
                float d = (t.transform.position - pPos).sqrMagnitude;
                if (d < bestDistSqr)
                {
                    bestDistSqr = d;
                    best = t;
                }
            }
            return best == this;
        }

        private void Update()
        {
            if (!_isPlayerInRange) return;
            if (PanelQueueManager.HasInstance && PanelQueueManager.Instance.IsPaused) return;
            if (HubDialogueUI.Instance != null && HubDialogueUI.Instance.IsOpen) return;

            bool isFocused = IsClosestInRange();
            if (_promptBubble != null && _promptBubble.activeSelf != isFocused)
            {
                _promptBubble.SetActive(isFocused);
            }

            if (!isFocused) return;

            bool triggered = false;

            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            {
                triggered = true;
            }

            if (!triggered && Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                if (_mainCamera == null) _mainCamera = Camera.main;
                if (_mainCamera != null && _promptBubble != null)
                {
                    Vector2 screenPos = Pointer.current.position.ReadValue();
                    Vector2 worldPos = _mainCamera.ScreenToWorldPoint(screenPos);
                    Collider2D hit = Physics2D.OverlapPoint(worldPos);
                    if (hit != null && (hit.gameObject == _promptBubble || hit.gameObject == gameObject))
                    {
                        triggered = true;
                    }
                }
            }

            if (triggered)
            {
                OnInteracted?.Invoke();
            }
        }

        private static bool IsPlayerCollider(Collider2D other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<Project_D.Player.PlayerController>() != null;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;
            _playerTransform = other.transform;
            _isPlayerInRange = true;
            if (!_inRangeTriggers.Contains(this)) _inRangeTriggers.Add(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;
            _isPlayerInRange = false;
            _inRangeTriggers.Remove(this);
            if (_promptBubble != null) _promptBubble.SetActive(false);
        }
    }
}
