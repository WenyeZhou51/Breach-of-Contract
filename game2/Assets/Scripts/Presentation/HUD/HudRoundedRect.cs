using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class HudRoundedRect : MaskableGraphic
{
    [SerializeField] private float cornerRadius = 12f;
    [SerializeField] private int cornerSegments = 10;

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
        int segments = Mathf.Max(2, cornerSegments);
        Color32 tint = color;

        int center = 0;
        vh.AddVert(rect.center, tint, Vector2.zero);

        AddCorner(vh, tint, new Vector2(rect.xMax - radius, rect.yMax - radius), radius, 0f);
        AddCorner(vh, tint, new Vector2(rect.xMin + radius, rect.yMax - radius), radius, 90f);
        AddCorner(vh, tint, new Vector2(rect.xMin + radius, rect.yMin + radius), radius, 180f);
        AddCorner(vh, tint, new Vector2(rect.xMax - radius, rect.yMin + radius), radius, 270f);

        int rimCount = 4 * (segments + 1);
        for (int i = 0; i < rimCount; i++)
        {
            int next = i + 1 < rimCount ? i + 2 : 1;
            vh.AddTriangle(center, i + 1, next);
        }
    }

    private void AddCorner(VertexHelper vh, Color32 tint, Vector2 origin, float radius, float startDeg)
    {
        int segments = Mathf.Max(2, cornerSegments);
        for (int i = 0; i <= segments; i++)
        {
            float angle = (startDeg + 90f * i / segments) * Mathf.Deg2Rad;
            Vector2 point = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            vh.AddVert(point, tint, Vector2.zero);
        }
    }
}
