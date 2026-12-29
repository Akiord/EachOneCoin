using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// TMP creates a separate, transient ScrollRect. Keep its toggles out of page history.
[RequireComponent(typeof(TMP_Dropdown)), DisallowMultipleComponent]
public sealed class GamepadDropdownFocus : MonoBehaviour, ISubmitHandler, IPointerClickHandler
{
    private static GamepadDropdownFocus active;
    private TMP_Dropdown dropdown;
    private ScrollRect list;
    private Toggle[] options;
    private GameObject last;
    private int closedFrame = -1;

    private GamepadFocusScope optionScope;
    internal static GamepadFocusScope ListScope(GameObject page) => Owns(page) ? active.optionScope : null;

    public static bool Owns(GameObject page)
        => active != null && page != null && active.transform.IsChildOf(page.transform)
            && (active.dropdown.IsExpanded || active.closedFrame == Time.frameCount);

    public static bool HandleBack(GameObject page)
    {
        if (!Owns(page)) return false;
        // TMP also handles Cancel. Hide is idempotent while its fade is running.
        active.dropdown.Hide();
        return true;
    }

    private void Awake() => dropdown = GetComponent<TMP_Dropdown>();
    public void OnSubmit(BaseEventData data) => Acquire();
    public void OnPointerClick(PointerEventData data) => Acquire();

    private void Acquire()
    {
        if (!dropdown.IsExpanded || (active == this && closedFrame < 0)) return;
        closedFrame = -1;
        active = this;
        list = dropdown.GetComponentInChildren<ScrollRect>();
        if (list == null || list.content == null) return;
        options = list.content.GetComponentsInChildren<Toggle>();
        optionScope = list.gameObject.AddComponent<GamepadFocusScope>();
        for (int i = 0; i < options.Length; i++)
        {
            var toggle = options[i];
            var navigation = toggle.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            toggle.navigation = navigation;
            var item = toggle.gameObject.AddComponent<GamepadFocusItem>();
            item.SetOrder(i);
        }
        optionScope.Relink();
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected != null && selected.TryGetComponent<GamepadFocusItem>(out var current)) optionScope.Track(current);
        // TMP invokes Select() before positioning its items. Wait for final layout.
        Canvas.ForceUpdateCanvases();
        RevealCurrent(true);
    }

    private void LateUpdate()
    {
        if (dropdown.IsExpanded)
        {
            if (active != this || closedFrame >= 0) Acquire();
            var events = EventSystem.current;
            if (events != null && events.sendNavigationEvents) RevealCurrent(false);
        }
        else if (active == this && closedFrame < 0)
        {
            closedFrame = Time.frameCount;
            ClearList();
            if (EventSystem.current != null && EventSystem.current.sendNavigationEvents && dropdown.IsInteractable())
                EventSystem.current.SetSelectedGameObject(gameObject);
        }
        else if (active == this && closedFrame < Time.frameCount) active = null;
    }

    private void OnDisable()
    {
        if (active == this) active = null;
        ClearList();
    }

    private void ClearList()
    {
        optionScope = null;
        list = null;
        last = null;
        options = null;
    }

    private void RevealCurrent(bool opening)
    {
        var events = EventSystem.current;
        if (events == null || list == null || options == null || options.Length == 0) return;
        var target = events.currentSelectedGameObject;
        if (target == gameObject && !opening) return; // TMP has begun closing.
        if (target == null || !target.transform.IsChildOf(list.content))
        {
            target = options[Mathf.Clamp(dropdown.value, 0, options.Length - 1)].gameObject;
            if (events.sendNavigationEvents) events.SetSelectedGameObject(target);
        }
        if (last == target) return;
        last = target;
        var viewport = list.viewport != null ? list.viewport : (RectTransform)list.transform;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target.transform);
        var rect = viewport.rect;
        float range = list.content.rect.height - rect.height;
        if (range <= 0f) return;
        float offset = opening ? rect.center.y - bounds.center.y
            : Mathf.Max(0f, rect.yMin - bounds.min.y) + Mathf.Min(0f, rect.yMax - bounds.max.y);
        list.StopMovement();
        list.verticalNormalizedPosition = Mathf.Clamp01(list.verticalNormalizedPosition - offset / range);
    }
}
