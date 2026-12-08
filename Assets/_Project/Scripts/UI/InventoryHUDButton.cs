using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Project_D.UI
{
    public class InventoryHUDButton : MonoBehaviour
    {
        [SerializeField] private Button _openInventoryButton;
        [SerializeField] private bool _enableKeyboardShortcut = true;

        private void Awake()
        {
            if (_openInventoryButton == null)
            {
                _openInventoryButton = GetComponent<Button>();
            }
        }

        private void OnEnable()
        {
            if (_openInventoryButton != null)
            {
                _openInventoryButton.onClick.RemoveListener(OnOpenClicked);
                _openInventoryButton.onClick.AddListener(OnOpenClicked);
            }
        }

        private void OnDisable()
        {
            if (_openInventoryButton != null)
            {
                _openInventoryButton.onClick.RemoveListener(OnOpenClicked);
            }
        }

        private void Update()
        {
            if (!_enableKeyboardShortcut) return;

            if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
            {
                OnOpenClicked();
            }
        }

        private void OnOpenClicked()
        {
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ToggleInventory();
            }
            else
            {
                Debug.LogWarning("[InventoryHUDButton] Không tìm thấy InventoryUI trong Scene!");
            }
        }

        public void Configure(Button openButton)
        {
            _openInventoryButton = openButton;
        }
    }
}
