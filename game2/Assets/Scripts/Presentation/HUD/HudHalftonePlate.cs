using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class HudHalftonePlate : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        Color32 tint = color;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, new Vector2(0f, 0f));
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, new Vector2(0f, 1f));
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, new Vector2(1f, 1f));
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, new Vector2(1f, 0f));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(0, 2, 3);
    }
}
