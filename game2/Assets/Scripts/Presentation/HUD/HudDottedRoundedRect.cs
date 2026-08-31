using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class HudDottedRoundedRect : MaskableGraphic
{
    [SerializeField] private float cornerRadius = 10f;
    [SerializeField] private float thickness = 2.2f;
    [SerializeField] private float dashLength = 7f;
    [SerializeField] private float gapLength = 5f;
    [SerializeField] private int cornerSegments = 8;

    public float CornerRadius
    {
        get => cornerRadius;
        set
        {
            cornerRadius = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        float radius = Mathf.Min(cornerRadius, rect.width * 0.5f, rect.height * 0.5f);
        float stroke = Mathf.Max(1.2f, thickness);
        Color32 tint = color;

        Vector2[] path = BuildPath(rect, radius);
        float dash = Mathf.Max(2f, dashLength);
        float gap = Mathf.Max(1f, gapLength);
        bool drawing = true;
        float drawn = 0f;

        for (int i = 0; i < path.Length; i++)
        {
            Vector2 a = path[i];
            Vector2 b = path[(i + 1) % path.Length];
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                continue;
            }

            Vector2 direction = delta / length;
            Vector2 normal = new Vector2(-direction.y, direction.x) * (stroke * 0.5f);
            float remaining = length;
            Vector2 cursor = a;

            while (remaining > 0.01f)
            {
                float budget = drawing ? dash - drawn : gap - drawn;
                float step = Mathf.Min(remaining, budget);
                Vector2 next = cursor + direction * step;

                if (drawing)
                {
                    AddQuad(vh, cursor - normal, next - normal, next + normal, cursor + normal, tint);
                }

                cursor = next;
                remaining -= step;
                drawn += step;

                if (drawn >= budget - 0.01f)
                {
                    drawing = !drawing;
                    drawn = 0f;
                }
            }
        }
    }

    private Vector2[] BuildPath(Rect rect, float radius)
    {
        int segments = Mathf.Max(2, cornerSegments);
        Vector2[] path = new Vector2[4 * (segments + 1)];
        int index = 0;
        index = AddCorner(path, index, new Vector2(rect.xMax - radius, rect.yMax - radius), radius, 0f, segments);
        index = AddCorner(path, index, new Vector2(rect.xMin + radius, rect.yMax - radius), radius, 90f, segments);
        index = AddCorner(path, index, new Vector2(rect.xMin + radius, rect.yMin + radius), radius, 180f, segments);
        AddCorner(path, index, new Vector2(rect.xMax - radius, rect.yMin + radius), radius, 270f, segments);
        return path;
    }

    private static int AddCorner(Vector2[] path, int index, Vector2 origin, float radius, float startDeg, int segments)
    {
        for (int i = 0; i <= segments; i++)
        {
            float angle = (startDeg + 90f * i / segments) * Mathf.Deg2Rad;
            path[index++] = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        return index;
    }

    private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
    {
        int start = vh.currentVertCount;
        vh.AddVert(a, tint, Vector2.zero);
        vh.AddVert(b, tint, Vector2.zero);
        vh.AddVert(c, tint, Vector2.zero);
        vh.AddVert(d, tint, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
