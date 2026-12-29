using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A non-interactive overlay in the prefab, independent of equipped/selected artwork.
[RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
public sealed class GamepadFocusRing : MaskableGraphic
{
    private readonly Vector3[] corners = new Vector3[4];
    private Rect outline;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    private void LateUpdate()
    {
        var events = EventSystem.current;
        var selected = events != null && events.sendNavigationEvents ? events.currentSelectedGameObject : null;
        Rect next = default;
        if (selected != null && selected.transform.IsChildOf(transform.parent)
            && selected.TryGetComponent<GamepadFocusItem>(out var item) && item.Available)
        {
            ((RectTransform)selected.transform).GetWorldCorners(corners);
            var min = rectTransform.InverseTransformPoint(corners[0]);
            var max = rectTransform.InverseTransformPoint(corners[2]);
            next = Rect.MinMaxRect(min.x - 4, min.y - 4, max.x + 4, max.y + 4);
        }
        if (outline == next) return;
        outline = next;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (outline.width <= 0 || outline.height <= 0) return;
        // Two strokes remain visible on both light paper and dark equipped cards.
        DrawBorder(mesh, outline, 4f, new Color32(36, 29, 23, 255));
        var inner = Rect.MinMaxRect(outline.xMin + 1, outline.yMin + 1, outline.xMax - 1, outline.yMax - 1);
        DrawBorder(mesh, inner, 2f, new Color32(255, 201, 54, 255));
    }

    private static void DrawBorder(VertexHelper mesh, Rect r, float width, Color32 ink)
    {
        void Strip(float x, float y, float w, float h)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), ink, Vector2.zero);
            mesh.AddVert(new Vector3(x, y + h), ink, Vector2.zero);
            mesh.AddVert(new Vector3(x + w, y + h), ink, Vector2.zero);
            mesh.AddVert(new Vector3(x + w, y), ink, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
        Strip(r.xMin, r.yMin, r.width, width);
        Strip(r.xMin, r.yMax - width, r.width, width);
        Strip(r.xMin, r.yMin + width, width, r.height - 2 * width);
        Strip(r.xMax - width, r.yMin + width, width, r.height - 2 * width);
    }
}
