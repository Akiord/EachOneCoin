using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Navigation is scoped to the visible page so automatic navigation cannot reach controls
// behind a modal panel. Input fields remain available to mouse and keyboard.
public static class GamepadNavigation
{
    // Read once per menu owner, on the press edge. Both shoulders together are neutral.
    public static int ReadPageStep()
    {
        bool left = Input.GetKeyDown(KeyCode.JoystickButton4);
        bool right = Input.GetKeyDown(KeyCode.JoystickButton5);
        return left == right ? 0 : left ? -1 : 1;
    }

    internal static bool Eligible(Selectable item)
        => item != null && item.isActiveAndEnabled && item.IsInteractable()
            && item.navigation.mode != Navigation.Mode.None
            && !(item is TMPro.TMP_InputField) && !(item is InputField);

    private readonly struct Target
    {
        public readonly Selectable Control;
        public readonly Vector2 Center;
        public readonly Vector2 HalfSize;

        public Target(Selectable control, Transform root, Vector3[] corners)
        {
            Control = control;
            var rect = (RectTransform)control.transform;
            rect.GetWorldCorners(corners);
            var bounds = new Bounds(root.InverseTransformPoint(corners[0]), Vector3.zero);
            for (int i = 1; i < corners.Length; i++) bounds.Encapsulate(root.InverseTransformPoint(corners[i]));
            Center = bounds.center;
            HalfSize = bounds.extents;
        }
    }

    public static void Configure(GameObject page)
    {
        if (page == null || !page.activeInHierarchy) return;
        if (!CanvasUpdateRegistry.IsRebuildingLayout() && !CanvasUpdateRegistry.IsRebuildingGraphics())
            Canvas.ForceUpdateCanvases();
        if (page.TryGetComponent<GamepadFocusScope>(out var scope))
        {
            scope.Rebuild();
            return;
        }
        if (GamepadDropdownFocus.Owns(page)) return;
        var controls = page.GetComponentsInChildren<Selectable>(false);
        var targets = new List<Target>(controls.Length);
        var corners = new Vector3[4];
        foreach (var item in controls)
        {
            if (item is TMPro.TMP_InputField || item is InputField)
            {
                var navigation = item.navigation;
                navigation.mode = Navigation.Mode.None;
                item.navigation = navigation;
            }
            else if (Eligible(item)) targets.Add(new Target(item, page.transform, corners));
        }
        foreach (var source in targets)
        {
            var item = source.Control;
            var slider = item as Slider;
            bool horizontal = slider != null && (slider.direction == Slider.Direction.LeftToRight || slider.direction == Slider.Direction.RightToLeft);
            var navigation = item.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            // Unity adjusts a slider only if there is no neighbour along its value axis.
            navigation.selectOnLeft = horizontal ? null : Find(targets, source, Vector2.left);
            navigation.selectOnRight = horizontal ? null : Find(targets, source, Vector2.right);
            navigation.selectOnUp = slider != null && !horizontal ? null : Find(targets, source, Vector2.up);
            navigation.selectOnDown = slider != null && !horizontal ? null : Find(targets, source, Vector2.down);
            item.navigation = navigation;
        }
        foreach (var difficulty in page.GetComponentsInChildren<MatchDifficultyDropdownView>(false))
            difficulty.LinkOptionRows();
    }

    private static Selectable Find(List<Target> targets, Target source, Vector2 direction)
    {
        Selectable best = null;
        float bestCost = float.PositiveInfinity;
        bool aligned = false;
        bool horizontal = direction.x != 0;
        foreach (var candidate in targets)
        {
            if (candidate.Control == source.Control) continue;
            Vector2 delta = candidate.Center - source.Center;
            float forward = Vector2.Dot(delta, direction);
            float sideways = Mathf.Abs(horizontal ? delta.y : delta.x);
            var combined = source.HalfSize + candidate.HalfSize;
            float overlap = (horizontal ? combined.y : combined.x) - sideways;
            // Ignore tiny offsets caused by a selected card lifting or tilting.
            float span = horizontal ? Mathf.Min(source.HalfSize.x, candidate.HalfSize.x)
                                    : Mathf.Min(source.HalfSize.y, candidate.HalfSize.y);
            if (forward <= Mathf.Max(0.001f, span * 0.15f)) continue;
            bool inLane = overlap > 0f;
            // A wide footer may be diagonally below a short row even when its centre is far away.
            if (!inLane && (aligned || -overlap > forward)) continue;
            float cost = forward + sideways * 2f;
            if (inLane == aligned && cost >= bestCost) continue;
            best = candidate.Control;
            bestCost = cost;
            aligned = inLane;
        }
        return best;
    }

    internal static bool OnPage(GameObject page, GameObject target)
    {
        if (target == null || page == null || !target.transform.IsChildOf(page.transform)
            || !Eligible(target.GetComponent<Selectable>())) return false;
        return !page.TryGetComponent<GamepadFocusScope>(out var scope)
            || (target.TryGetComponent<GamepadFocusItem>(out var item) && item.isActiveAndEnabled
                && item.GetComponentInParent<GamepadFocusScope>() == scope);
    }

    public static void EnsureFocus(GameObject page, bool usingGamepad)
    {
        var events = EventSystem.current;
        if (!usingGamepad || !Application.isFocused || events == null || page == null || !page.activeInHierarchy) return;
        if (GamepadDropdownFocus.Owns(page) || OnPage(page, events.currentSelectedGameObject)) return;
        SelectDefault(page, events, null);
    }

    private static void SelectDefault(GameObject page, EventSystem events, GameObject preferred)
    {
        if (OnPage(page, preferred))
        {
            events.SetSelectedGameObject(preferred);
            return;
        }

        if (page.TryGetComponent<GamepadFocusScope>(out var scope))
        {
            var target = scope.Restore();
            events.SetSelectedGameObject(target == null ? null : target.gameObject);
            return;
        }
        foreach (var candidate in page.GetComponentsInChildren<Selectable>(false))
        {
            if (!Eligible(candidate)) continue;
            events.SetSelectedGameObject(candidate.gameObject);
            return;
        }
        if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);
    }

    // One instance per menu owner. A parent can remain visible while its child modal owns input.
    public sealed class PageFocus
    {
        private sealed class Frame
        {
            public readonly GameObject Page;
            public readonly GamepadFocusScope Scope;
            public GameObject Selected;

            public readonly bool IsList;

            public Frame(GameObject page, GamepadFocusScope list = null)
            {
                Page = page;
                IsList = list != null;
                Scope = IsList ? list : page.GetComponent<GamepadFocusScope>();
            }
        }

        private readonly Stack<Frame> pages = new Stack<Frame>();
        private Frame Top => pages.Count == 0 ? null : pages.Peek();
        private GameObject active => Top?.Page;
        internal GamepadFocusScope ActiveScope => Top?.Scope;

        // A TMP list is destroyed after its fade. The frame below owns the opener throughout.
        private bool SyncOptions(GameObject page)
        {
            var list = GamepadDropdownFocus.ListScope(page);
            if (Top != null && Top.IsList && (list == null || Top.Scope != list)) pages.Pop();
            if (list != null && !Top.IsList) pages.Push(new Frame(page, list));
            return GamepadDropdownFocus.Owns(page);
        }

        private void SwitchTo(GameObject page)
        {
            if (Top != null && Top.IsList) pages.Pop();
            if (page == null) { pages.Clear(); return; }
            foreach (var frame in pages)
            {
                if (frame.Page != page) continue;
                while (pages.Peek() != frame) pages.Pop();
                return;
            }
            pages.Push(new Frame(page));
        }

        private bool wasNavigating;

        public void Remember()
        {
            var events = EventSystem.current;
            if (!wasNavigating || active == null || events == null) return;
            var selected = events.currentSelectedGameObject;
            if (!SyncOptions(active) && OnPage(active, selected)) Top.Selected = selected;
        }

        public void Refresh(GameObject page, bool canNavigate, GameObject preferred = null)
        {
            var events = EventSystem.current;
            bool changed = active != page;
            // Some child dialogs explicitly select Cancel before their parent notices the transition.
            bool selectedOnTarget = events != null && OnPage(page, events.currentSelectedGameObject);
            if (changed && !selectedOnTarget) Remember();
            if (changed) SwitchTo(page);
            wasNavigating = canNavigate;
            if (events == null || !canNavigate) return;
            if (page == null || !page.activeInHierarchy)
            {
                if (changed) events.SetSelectedGameObject(null);
                return;
            }
            if (SyncOptions(page)) return;
            Configure(page);
            if (selectedOnTarget && (!changed || preferred == null))
            {
                Remember();
                return;
            }
            if (preferred == null) preferred = Top.Selected;
            SelectDefault(page, events, preferred);
            Remember();
        }

        public void Maintain(GameObject page, bool canNavigate)
        {
            if (active != page || canNavigate != wasNavigating)
            {
                Refresh(page, canNavigate);
                return;
            }
            if (!canNavigate || EventSystem.current == null || page == null || !page.activeInHierarchy) return;
            if (SyncOptions(page)) return;
            var current = EventSystem.current.currentSelectedGameObject;
            if (OnPage(page, current))
            {
                Top.Selected = current;
                return;
            }
            var previous = Top.Selected;
            if (ActiveScope == null && (current != null || (previous != null && !OnPage(page, previous))))
            {
                Configure(page);
                Top.Selected = null;
            }
            SelectDefault(page, EventSystem.current, previous);
        }
    }
}
