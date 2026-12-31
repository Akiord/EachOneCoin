using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class ResetSettingsView : MonoBehaviour
    {
        [SerializeField] private Button resetButton;
        [SerializeField] private GameObject confirmationPanel;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button confirmButton;
        private BootMenu owner;

        public bool IsConfirmOpen => confirmationPanel != null && confirmationPanel.activeSelf;
        public GameObject ConfirmationPanel => confirmationPanel;

        public void Initialize(BootMenu host)
        {
            owner = host;
            if (resetButton != null) resetButton.onClick.AddListener(OpenConfirmation);
            if (cancelButton != null) cancelButton.onClick.AddListener(CancelConfirmation);
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (confirmationPanel != null) confirmationPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (resetButton != null) resetButton.onClick.RemoveListener(OpenConfirmation);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelConfirmation);
            if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
        }

        private void OnDisable()
        {
            if (confirmationPanel != null) confirmationPanel.SetActive(false);
        }

        public void OpenConfirmation()
        {
            if (owner == null || owner.CurrentPage != BootMenuPage.Settings || confirmationPanel == null) return;
            confirmationPanel.SetActive(true);
            owner.RefreshHistoryNavigation();
            if (owner.UsingGamepad && cancelButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
        }

        public void CancelConfirmation()
        {
            if (!IsConfirmOpen) return;
            confirmationPanel.SetActive(false);
            if (owner != null) owner.RefreshHistoryNavigation();
            if (owner != null && owner.UsingGamepad && resetButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resetButton.gameObject);
        }

        private void Confirm()
        {
            if (!IsConfirmOpen || owner == null) return;
            owner.ResetSettings();
            CancelConfirmation();
        }
    }
}
