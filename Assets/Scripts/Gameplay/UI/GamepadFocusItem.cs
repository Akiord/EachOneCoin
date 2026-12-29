using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Items in the same row share a vertical stop. The row decides which child to enter.
[DisallowMultipleComponent, RequireComponent(typeof(Selectable))]
public sealed class GamepadFocusItem : MonoBehaviour, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [SerializeField] private int row;
    [SerializeField] private int column;
    private GamepadFocusScope scope;
    private IGamepadFocusRow owner;
    public int Row => row;
    public int Column => column;
    private Selectable control;
    public Selectable Control => control != null ? control : (control = GetComponent<Selectable>());
    public bool IsEntry => owner != null && owner.IsEntry(Control);
    internal bool Available => isActiveAndEnabled && GamepadNavigation.Eligible(Control);
    internal bool WasAvailable { get; set; }

    public void SetOrder(int vertical, int horizontal = 0)
    {
        if (row == vertical && column == horizontal) return;
        if (scope != null) scope.Unregister(this);
        row = vertical;
        column = horizontal;
        if (scope != null) scope.Register(this);
    }

    private void OnEnable() => BindScope();

    private void OnTransformParentChanged()
    {
        if (isActiveAndEnabled) BindScope();
    }

    private void BindScope()
    {
        owner = GetComponentInParent<IGamepadFocusRow>();
        var parent = GetComponentInParent<GamepadFocusScope>();
        if (scope == parent) return;
        if (scope != null) scope.Unregister(this);
        scope = parent;
        if (scope != null) scope.Register(this);
    }

    private void OnDisable()
    {
        if (scope != null) scope.Unregister(this);
        scope = null;
    }

    public void OnSelect(BaseEventData data)
    {
        if (scope != null && Available) scope.Track(this);
        if (!(data is PointerEventData) && scope != null && GamepadNavigation.Eligible(Control))
        {
            owner?.Focus(Control);
            owner?.ShowFocus(Control, true);
        }
    }

    public void OnDeselect(BaseEventData data) => owner?.ShowFocus(Control, false);

    public void OnSubmit(BaseEventData data)
    {
        if (scope != null && GamepadNavigation.Eligible(Control)) owner?.Confirm(Control);
    }
}

public interface IGamepadFocusRow
{
    bool IsEntry(Selectable control);
    void Focus(Selectable control);
    void ShowFocus(Selectable control, bool focused);
    void Confirm(Selectable control);
}
