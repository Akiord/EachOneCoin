using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One linked node per vertical stop. Columns within a stop are ordered independently of layout.
[DisallowMultipleComponent]
public sealed class GamepadFocusScope : MonoBehaviour
{
    private sealed class Row
    {
        public readonly int Order;
        public readonly List<GamepadFocusItem> Items = new List<GamepadFocusItem>();
        public GamepadFocusItem Last;

        public Row(int order) => Order = order;

        public Selectable Entry()
        {
            GamepadFocusItem fallback = null;
            foreach (var item in Items)
            {
                if (!item.Available) continue;
                if (item.IsEntry) return item.Control;
                if (fallback == null || item == Last) fallback = item;
            }
            return fallback == null ? null : fallback.Control;
        }
    }

    private readonly LinkedList<Row> rows = new LinkedList<Row>();
    private readonly Dictionary<GamepadFocusItem, LinkedListNode<Row>> locations =
        new Dictionary<GamepadFocusItem, LinkedListNode<Row>>();
    private LinkedListNode<Row> current;
    private bool dirty = true;
    internal Selectable First { get; private set; }
    private Selectable Current => current?.Value.Entry();

    public void Register(GamepadFocusItem item)
    {
        if (locations.ContainsKey(item)) return;
        var node = rows.First;
        while (node != null && node.Value.Order < item.Row) node = node.Next;
        if (node == null) node = rows.AddLast(new Row(item.Row));
        else if (node.Value.Order != item.Row) node = rows.AddBefore(node, new Row(item.Row));
        var columns = node.Value.Items;
        int index = columns.FindIndex(other => other.Column > item.Column);
        columns.Insert(index < 0 ? columns.Count : index, item);
        locations.Add(item, node);
        dirty = true;
    }

    public void Unregister(GamepadFocusItem item)
    {
        if (!locations.TryGetValue(item, out var node)) return;
        locations.Remove(item);
        var row = node.Value;
        row.Items.Remove(item);
        if (row.Last == item) row.Last = null;
        if (row.Items.Count == 0)
        {
            if (current == node) current = node.Next ?? node.Previous;
            rows.Remove(node);
        }
        dirty = true;
    }

    public void Track(GamepadFocusItem item)
    {
        if (!locations.TryGetValue(item, out var node)) return;
        current = node;
        if (node.Value.Last == item) return;
        node.Value.Last = item;
        if (node.Value.Items.Count > 1) Relink();
    }

    public void Rebuild()
    {
        // EditMode prefab inspection does not run OnEnable.
        foreach (var child in GetComponentsInChildren<GamepadFocusItem>())
            if (child.isActiveAndEnabled && child.GetComponentInParent<GamepadFocusScope>() == this)
                Register(child);
        Relink();
    }

    private void LateUpdate()
    {
        // CanvasGroup and interactable changes do not send OnDisable to the focus item.
        if (!dirty)
            foreach (var item in locations.Keys)
                if (item.Available != item.WasAvailable) { dirty = true; break; }
        if (dirty) Relink();
    }

    private static Selectable Neighbour(LinkedListNode<Row> node, bool down)
    {
        for (var other = down ? node.Next : node.Previous; other != null; other = down ? other.Next : other.Previous)
        {
            var entry = other.Value.Entry();
            if (entry != null) return entry;
        }
        return null;
    }

    public void Relink()
    {
        dirty = false;
        First = null;
        for (var node = rows.First; node != null; node = node.Next)
        {
            var row = node.Value;
            if (First == null) First = row.Entry();
            Selectable left = null;
            foreach (var item in row.Items)
            {
                item.WasAvailable = item.Available;
                if (!item.WasAvailable) continue;
                var control = item.Control;
                control.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = Neighbour(node, false),
                    selectOnDown = Neighbour(node, true),
                    selectOnLeft = left
                };
                if (left != null)
                {
                    var links = left.navigation;
                    links.selectOnRight = control;
                    left.navigation = links;
                }
                left = control;
            }
        }
    }

    public Selectable Restore()
    {
        if (dirty) Relink();
        if (current == null) return First;
        return Current ?? Neighbour(current, true) ?? Neighbour(current, false) ?? First;
    }
}
