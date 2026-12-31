using System;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// DisplaySettingsView sets platform-specific row visibility before tabs choose their first page.
[DefaultExecutionOrder(100), DisallowMultipleComponent, RequireComponent(typeof(GamepadFocusScope))]
public sealed class SettingsTabsView : MonoBehaviour
{
    [Serializable]
    public sealed class Tab
    {
        public Button button;
        public TMP_Text label;
        public Image underline;
        public GameObject content;
        [NonSerialized] public GamepadFocusItem[] items;
        [NonSerialized] public GameObject saved;

        public void SetSelected(bool selected, Color inactive)
        {
            underline.enabled = selected;
            label.color = selected ? underline.color : inactive;
        }
    }

    [SerializeField] private Tab[] tabs;
    [SerializeField] private GameObject shoulderHint;
    [SerializeField] private Color inactiveInk;
    private GamepadFocusScope scope;
    private PlayerHistorySettingsView history;
    private ResetSettingsView resetSettings;
    private int index;
    public int ActiveIndex => index;

    private void Awake()
    {
        scope = GetComponent<GamepadFocusScope>();
        history = GetComponent<PlayerHistorySettingsView>();
        resetSettings = GetComponent<ResetSettingsView>();
        if (DisplaySettings.IsMobile || TouchSettings.TouchControlsAvailable) ApplyTouchLayout();
        for (int i = 0; i < tabs.Length; i++)
        {
            int slot = i;
            var tab = tabs[i];
            tab.items = tab.content.GetComponentsInChildren<GamepadFocusItem>(true);
            tab.button.onClick.AddListener(() =>
            {
                var events = EventSystem.current;
                Activate(slot, events != null && events.sendNavigationEvents);
            });
        }
    }

    // Use the bindings panel's safe-area scale even during touch preview.
    private void ApplyTouchLayout()
    {
        // Expand keycap artwork to the full row without hitting adjacent rows.
        foreach (var section in tabs)
        {
            foreach (var item in section.content.GetComponentsInChildren<GamepadFocusItem>(true))
            {
                var control = item.Control;
                if ((control is TMP_Dropdown || control.name.StartsWith("AimSeg", StringComparison.Ordinal))
                    && control.TryGetComponent<Graphic>(out var hit))
                    hit.raycastPadding = new Vector4(0, -7, 0, -7);
            }
        }
    }

    private void OnEnable()
    {
        // Reopening from key binding or touch layout preserves the opener's section.
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].button.gameObject.SetActive(HasOptions(tabs[i]));
        int start = tabs[index].button.gameObject.activeSelf ? index : FindNext(1);
        Activate(start, false);
        UpdateHint();
    }

    // Inactive sections have inactive children. Check each row's own platform visibility
    // without temporarily enabling its handlers or overriding DisplaySettingsView.
    private static bool HasOptions(Tab tab)
    {
        foreach (var item in tab.items)
        {
            if (!item.enabled || !item.Control.enabled || !item.Control.interactable) continue;
            Transform row = item.transform;
            while (row != null && row != tab.content.transform && row.gameObject.activeSelf)
                row = row.parent;
            if (row == tab.content.transform) return true;
        }
        return false;
    }

    private int FindNext(int direction)
    {
        for (int step = 1; step <= tabs.Length; step++)
        {
            int candidate = (index + step * direction + tabs.Length) % tabs.Length;
            if (tabs[candidate].button.gameObject.activeSelf && tabs[candidate].button.interactable)
                return candidate;
        }
        return index;
    }

    private bool Blocked => !isActiveAndEnabled || GamepadDropdownFocus.Owns(gameObject)
        || (history != null && history.IsConfirmOpen)
        || (resetSettings != null && resetSettings.IsConfirmOpen);

    public bool ChangeTab(int direction)
    {
        if (direction == 0 || Blocked) return false;
        int next = FindNext(Math.Sign(direction));
        if (next == index) return false;
        Activate(next, true);
        return true;
    }

    private void Activate(int next, bool navigate)
    {
        if (Blocked) return;
        var events = EventSystem.current;
        SaveCurrent(events);

        index = next;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool selected = i == index;
            var tab = tabs[i];
            tab.content.SetActive(selected && tab.button.gameObject.activeSelf);
            tab.SetSelected(selected, inactiveInk);
        }
        scope.Rebuild();
        if (!navigate || events == null) return;
        var remembered = tabs[index].saved;
        if (remembered != null)
        {
            var segments = remembered.GetComponentInParent<EachOneCoin.Gameplay.UI.AimAssistSegmentedView>();
            if (segments != null)
                foreach (var button in segments.GetComponentsInChildren<Button>())
                    if (segments.IsEntry(button)) { remembered = button.gameObject; break; }
        }
        var target = GamepadNavigation.OnPage(gameObject, remembered) ? remembered
            : scope.First != null ? scope.First.gameObject : null;
        events.SetSelectedGameObject(target);
    }

    private void UpdateHint()
    {
        if (shoulderHint == null) return;
        var events = EventSystem.current;
        bool show = events != null && events.sendNavigationEvents && !Blocked;
        if (shoulderHint.activeSelf != show) shoulderHint.SetActive(show);
    }

    private void SaveCurrent(EventSystem events)
    {
        var tab = tabs[index];
        var selected = events != null ? events.currentSelectedGameObject : null;
        if (selected != null && tab.saved != selected && selected.transform.IsChildOf(tab.content.transform)
            && selected.TryGetComponent<GamepadFocusItem>(out var item) && item.Available)
            tab.saved = selected;
    }

    private void LateUpdate()
    {
        SaveCurrent(EventSystem.current);
        UpdateHint();
    }

#if UNITY_EDITOR
    public void Bind(Tab[] sections, GameObject hint, Color inactive)
    {
        tabs = sections;
        shoulderHint = hint;
        inactiveInk = inactive;
        for (int i = 0; i < tabs.Length; i++) tabs[i].SetSelected(i == 0, inactiveInk);
    }
#endif
}
