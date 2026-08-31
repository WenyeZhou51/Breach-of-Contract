using UnityEngine;
using UnityEngine.UI;

public enum HudIconType
{
    Move,
    Attack,
    EndTurn,
    Damage,
    Kick,
    Grenade,
    Hunker,
    Equipment,
    Grapple,
    TeleGun,
    Augment,
    Flashbang,
    Gold,
    Quirk,
    BackMortar,
    Chronosphere,
    Beacon,
    Smoke,
    Fire,
    Shock,
    Armor,
    Psionic
}

[RequireComponent(typeof(CanvasRenderer))]
public class HudVectorIcon : MaskableGraphic
{
    [SerializeField] private HudIconType iconType = HudIconType.Move;
    [SerializeField] private float thickness = 5f;

    public HudIconType IconType
    {
        get => iconType;
        set
        {
            iconType = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        Vector2 center = rect.center;
        float size = Mathf.Min(rect.width, rect.height);
        float stroke = Mathf.Max(2f, thickness * size / 64f);
        Color32 tint = color;

        switch (iconType)
        {
            case HudIconType.Move:
                DrawMove(vh, center, size, stroke, tint);
                break;
            case HudIconType.Attack:
                DrawAttack(vh, center, size, stroke, tint);
                break;
            case HudIconType.Damage:
                DrawDamage(vh, center, size, tint);
                break;
            case HudIconType.Kick:
                DrawKick(vh, center, size, stroke, tint);
                break;
            case HudIconType.Grenade:
                DrawGrenade(vh, center, size, stroke, tint);
                break;
            case HudIconType.Hunker:
                DrawHunker(vh, center, size, stroke, tint);
                break;
            case HudIconType.Equipment:
                DrawEquipment(vh, center, size, stroke, tint);
                break;
            case HudIconType.Grapple:
                DrawGrapple(vh, center, size, stroke, tint);
                break;
            case HudIconType.TeleGun:
                DrawTeleGun(vh, center, size, stroke, tint);
                break;
            case HudIconType.Augment:
                DrawAugment(vh, center, size, stroke, tint);
                break;
            case HudIconType.Flashbang:
                DrawFlashbang(vh, center, size, stroke, tint);
                break;
            case HudIconType.Gold:
                DrawGold(vh, center, size, stroke, tint);
                break;
            case HudIconType.Quirk:
                DrawQuirk(vh, center, size, stroke, tint);
                break;
            case HudIconType.BackMortar:
                DrawBackMortar(vh, center, size, stroke, tint);
                break;
            case HudIconType.Chronosphere:
                DrawChronosphere(vh, center, size, stroke, tint);
                break;
            case HudIconType.Beacon:
                DrawBeacon(vh, center, size, stroke, tint);
                break;
            case HudIconType.Smoke:
                DrawSmoke(vh, center, size, stroke, tint);
                break;
            case HudIconType.Fire:
                DrawFire(vh, center, size, stroke, tint);
                break;
            case HudIconType.Shock:
                DrawShock(vh, center, size, stroke, tint);
                break;
            case HudIconType.Armor:
                DrawArmor(vh, center, size, stroke, tint);
                break;
            case HudIconType.Psionic:
                DrawPsionic(vh, center, size, stroke, tint);
                break;
            default:
                DrawEndTurn(vh, center, size, stroke, tint);
                break;
        }
    }

    private static void DrawMove(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.34f;
        DrawArrow(vh, center, Vector2.up, reach, stroke, tint);
        DrawArrow(vh, center, Vector2.down, reach, stroke, tint);
        DrawArrow(vh, center, Vector2.left, reach, stroke, tint);
        DrawArrow(vh, center, Vector2.right, reach, stroke, tint);
    }

    private static void DrawAttack(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.32f;
        Vector2 a = center + new Vector2(-reach, reach * 0.85f);
        Vector2 b = center + new Vector2(reach, -reach);
        Vector2 c = center + new Vector2(reach * 0.75f, reach);
        Vector2 d = center + new Vector2(-reach * 0.35f, -reach * 0.2f);
        DrawLine(vh, a, b, stroke, tint);
        DrawLine(vh, c, d, stroke * 0.85f, tint);
        DrawCircle(vh, b, stroke * 1.1f, tint);
    }

    private static void DrawDamage(VertexHelper vh, Vector2 center, float size, Color32 tint)
    {
        const int segments = 64;
        float outer = size * 0.46f;
        float inner = size * 0.2f;
        int i = vh.currentVertCount;
        vh.AddVert(center, tint, Vector2.zero);

        for (int s = 0; s <= segments; s++)
        {
            float angle = s * Mathf.PI * 2f / segments - Mathf.PI * 0.5f;
            float wave = Mathf.Pow(Mathf.Abs(Mathf.Cos(4f * angle)), 0.55f);
            float radius = Mathf.Lerp(inner, outer, wave);
            vh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
        }

        for (int s = 0; s < segments; s++)
        {
            vh.AddTriangle(i, i + s + 1, i + s + 2);
        }
    }

    private static void DrawKick(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.32f;
        Vector2 heel = center + new Vector2(-reach * 0.85f, -reach * 0.35f);
        Vector2 toe = center + new Vector2(reach * 0.95f, reach * 0.1f);
        Vector2 top = center + new Vector2(-reach * 0.15f, reach * 0.7f);
        DrawLine(vh, heel, toe, stroke, tint);
        DrawLine(vh, heel, top, stroke, tint);
        DrawLine(vh, top, toe, stroke * 0.85f, tint);
        DrawArrow(vh, center + new Vector2(reach * 0.15f, -reach * 0.05f), Vector2.right, reach * 0.7f, stroke * 0.85f, tint);
    }

    private static void DrawGrenade(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center + new Vector2(0f, -size * 0.06f), size * 0.22f, tint);
        Vector2 cap = center + new Vector2(0f, size * 0.18f);
        DrawLine(vh, center + new Vector2(0f, size * 0.08f), cap, stroke, tint);
        DrawLine(vh, cap, cap + new Vector2(size * 0.14f, size * 0.12f), stroke * 0.8f, tint);
    }

    private static void DrawHunker(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float w = size * 0.28f;
        float h = size * 0.22f;
        Vector2 left = center + new Vector2(-w, h * 0.15f);
        Vector2 right = center + new Vector2(w, h * 0.15f);
        Vector2 peak = center + new Vector2(0f, h);
        Vector2 baseLeft = center + new Vector2(-w * 0.95f, -h);
        Vector2 baseRight = center + new Vector2(w * 0.95f, -h);
        DrawLine(vh, left, peak, stroke, tint);
        DrawLine(vh, right, peak, stroke, tint);
        DrawLine(vh, left, right, stroke * 0.85f, tint);
        DrawLine(vh, baseLeft, baseRight, stroke, tint);
        DrawLine(vh, baseLeft, left, stroke * 0.8f, tint);
        DrawLine(vh, baseRight, right, stroke * 0.8f, tint);
    }

    private static void DrawEquipment(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float w = size * 0.22f;
        float h = size * 0.18f;
        DrawLine(vh, center + new Vector2(-w, -h), center + new Vector2(w, -h), stroke, tint);
        DrawLine(vh, center + new Vector2(-w, h), center + new Vector2(w, h), stroke, tint);
        DrawLine(vh, center + new Vector2(-w, -h), center + new Vector2(-w, h), stroke, tint);
        DrawLine(vh, center + new Vector2(w, -h), center + new Vector2(w, h), stroke, tint);
        DrawLine(vh, center, center + new Vector2(0f, -h), stroke * 0.8f, tint);
    }

    private static void DrawGrapple(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.32f;
        Vector2 start = center + new Vector2(-reach * 0.7f, reach * 0.55f);
        Vector2 mid = center + new Vector2(reach * 0.05f, -reach * 0.05f);
        Vector2 tip = center + new Vector2(reach * 0.75f, -reach * 0.55f);
        DrawLine(vh, start, mid, stroke, tint);
        DrawLine(vh, mid, tip, stroke, tint);
        Vector2 hookDir = (tip - mid).normalized;
        Vector2 hookSide = new Vector2(-hookDir.y, hookDir.x);
        DrawLine(vh, tip, tip - hookDir * reach * 0.42f + hookSide * reach * 0.38f, stroke, tint);
        DrawLine(vh, tip, tip - hookDir * reach * 0.22f - hookSide * reach * 0.32f, stroke * 0.85f, tint);
    }

    private static void DrawTeleGun(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.28f;
        Vector2 left = center + new Vector2(-reach, -reach * 0.15f);
        Vector2 right = center + new Vector2(reach, reach * 0.15f);
        DrawArrow(vh, left, Vector2.right, reach * 1.35f, stroke, tint);
        DrawArrow(vh, right, Vector2.left, reach * 1.35f, stroke, tint);
        DrawCircle(vh, center, size * 0.07f, tint);
    }

    private static void DrawAugment(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.28f;
        DrawLine(vh, center + new Vector2(-reach, 0f), center + new Vector2(reach, 0f), stroke, tint);
        DrawLine(vh, center + new Vector2(0f, -reach), center + new Vector2(0f, reach), stroke, tint);
        DrawLine(vh, center + new Vector2(-reach * 0.7f, -reach * 0.7f), center + new Vector2(reach * 0.7f, reach * 0.7f), stroke * 0.75f, tint);
        DrawLine(vh, center + new Vector2(-reach * 0.7f, reach * 0.7f), center + new Vector2(reach * 0.7f, -reach * 0.7f), stroke * 0.75f, tint);
    }

    private static void DrawFlashbang(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center, size * 0.12f, tint);

        const int spokes = 8;
        float inner = size * 0.19f;
        float outer = size * 0.38f;

        for (int i = 0; i < spokes; i++)
        {
            float angle = i * Mathf.PI * 2f / spokes;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float reach = i % 2 == 0 ? outer : outer * 0.72f;
            DrawLine(vh, center + direction * inner, center + direction * reach, stroke * 0.8f, tint);
        }
    }

    private static void DrawGold(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center, size * 0.34f, tint);
    }

    private static void DrawQuirk(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.3f;
        DrawLine(vh, center + new Vector2(0f, reach), center + new Vector2(0f, -reach * 0.15f), stroke, tint);
        DrawCircle(vh, center + new Vector2(0f, -reach * 0.65f), stroke * 0.75f, tint);
    }

    private static void DrawBackMortar(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.28f;
        DrawLine(vh, center + new Vector2(-reach, 0f), center + new Vector2(reach, 0f), stroke, tint);
        DrawLine(vh, center + new Vector2(0f, -reach), center + new Vector2(0f, reach), stroke, tint);
        DrawCircle(vh, center, size * 0.08f, tint);
    }

    private static void DrawChronosphere(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center, size * 0.16f, tint);
        float reach = size * 0.32f;
        DrawLine(vh, center + new Vector2(0f, -reach), center + new Vector2(0f, reach * 0.15f), stroke * 0.8f, tint);
        DrawLine(vh, center + new Vector2(-reach * 0.35f, reach * 0.15f), center + new Vector2(reach * 0.35f, reach * 0.15f), stroke * 0.8f, tint);
    }

    private static void DrawBeacon(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.28f;
        DrawLine(vh, center + new Vector2(0f, -reach), center + new Vector2(0f, reach), stroke, tint);
        DrawCircle(vh, center + new Vector2(0f, reach), size * 0.1f, tint);
        DrawLine(vh, center + new Vector2(-reach * 0.55f, -reach), center + new Vector2(reach * 0.55f, -reach), stroke, tint);
    }

    private static void DrawSmoke(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center + new Vector2(-size * 0.12f, -size * 0.08f), size * 0.16f, tint);
        DrawCircle(vh, center + new Vector2(size * 0.14f, -size * 0.02f), size * 0.14f, tint);
        DrawCircle(vh, center + new Vector2(0f, size * 0.16f), size * 0.18f, tint);
    }

    private static void DrawFire(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float w = size * 0.18f;
        Vector2 baseLeft = center + new Vector2(-w, -size * 0.22f);
        Vector2 baseRight = center + new Vector2(w, -size * 0.22f);
        Vector2 peak = center + new Vector2(0f, size * 0.32f);
        Vector2 inner = center + new Vector2(0f, -size * 0.02f);
        DrawLine(vh, baseLeft, peak, stroke, tint);
        DrawLine(vh, baseRight, peak, stroke, tint);
        DrawLine(vh, baseLeft, baseRight, stroke, tint);
        DrawLine(vh, inner, peak, stroke * 0.7f, tint);
    }

    private static void DrawShock(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float reach = size * 0.3f;
        DrawLine(vh, center + new Vector2(-reach * 0.2f, reach), center + new Vector2(reach * 0.15f, reach * 0.15f), stroke, tint);
        DrawLine(vh, center + new Vector2(reach * 0.15f, reach * 0.15f), center + new Vector2(-reach * 0.12f, 0f), stroke, tint);
        DrawLine(vh, center + new Vector2(-reach * 0.12f, 0f), center + new Vector2(reach * 0.22f, -reach), stroke, tint);
        DrawCircle(vh, center + new Vector2(-reach * 0.55f, 0f), size * 0.05f, tint);
        DrawCircle(vh, center + new Vector2(reach * 0.55f, 0f), size * 0.05f, tint);
    }

    private static void DrawArmor(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float w = size * 0.24f;
        float h = size * 0.26f;
        Vector2 topLeft = center + new Vector2(-w, h * 0.35f);
        Vector2 topRight = center + new Vector2(w, h * 0.35f);
        Vector2 peak = center + new Vector2(0f, h);
        Vector2 bottom = center + new Vector2(0f, -h);
        DrawLine(vh, topLeft, peak, stroke, tint);
        DrawLine(vh, topRight, peak, stroke, tint);
        DrawLine(vh, topLeft, bottom, stroke, tint);
        DrawLine(vh, topRight, bottom, stroke, tint);
        DrawLine(vh, topLeft, topRight, stroke * 0.8f, tint);
    }

    private static void DrawPsionic(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        DrawCircle(vh, center, size * 0.1f, tint);
        DrawCircle(vh, center, size * 0.22f, tint);
        float reach = size * 0.34f;
        DrawLine(vh, center + new Vector2(-reach, 0f), center + new Vector2(-size * 0.22f, 0f), stroke * 0.75f, tint);
        DrawLine(vh, center + new Vector2(reach, 0f), center + new Vector2(size * 0.22f, 0f), stroke * 0.75f, tint);
        DrawLine(vh, center + new Vector2(0f, -reach), center + new Vector2(0f, -size * 0.22f), stroke * 0.75f, tint);
        DrawLine(vh, center + new Vector2(0f, reach), center + new Vector2(0f, size * 0.22f), stroke * 0.75f, tint);
    }

    private static void DrawEndTurn(VertexHelper vh, Vector2 center, float size, float stroke, Color32 tint)
    {
        float w = size * 0.22f;
        float h = size * 0.28f;
        DrawLine(vh, center + new Vector2(-w, h), center + new Vector2(w, h), stroke, tint);
        DrawLine(vh, center + new Vector2(-w, -h), center + new Vector2(w, -h), stroke, tint);
        DrawLine(vh, center + new Vector2(-w, h), center + new Vector2(w, -h), stroke, tint);
        DrawLine(vh, center + new Vector2(w, h), center + new Vector2(-w, -h), stroke, tint);
        DrawLine(vh, center + new Vector2(-w, h), center + new Vector2(-w, -h), stroke * 0.7f, tint);
        DrawLine(vh, center + new Vector2(w, h), center + new Vector2(w, -h), stroke * 0.7f, tint);
    }

    private static void DrawArrow(VertexHelper vh, Vector2 origin, Vector2 direction, float reach, float stroke, Color32 tint)
    {
        Vector2 tip = origin + direction * reach;
        Vector2 tail = origin + direction * (reach * 0.15f);
        Vector2 side = new Vector2(-direction.y, direction.x);
        DrawLine(vh, tail, tip, stroke, tint);
        DrawLine(vh, tip, tip - direction * reach * 0.38f + side * reach * 0.28f, stroke, tint);
        DrawLine(vh, tip, tip - direction * reach * 0.38f - side * reach * 0.28f, stroke, tint);
    }

    private static void DrawLine(VertexHelper vh, Vector2 start, Vector2 end, float stroke, Color32 tint)
    {
        Vector2 delta = end - start;
        if (delta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector2 dir = delta.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x) * (stroke * 0.5f);
        int i = vh.currentVertCount;
        vh.AddVert(start - normal, tint, Vector2.zero);
        vh.AddVert(start + normal, tint, Vector2.zero);
        vh.AddVert(end + normal, tint, Vector2.zero);
        vh.AddVert(end - normal, tint, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    private static void DrawCircle(VertexHelper vh, Vector2 center, float radius, Color32 tint)
    {
        const int segments = 14;
        int i = vh.currentVertCount;
        vh.AddVert(center, tint, Vector2.zero);
        for (int s = 0; s <= segments; s++)
        {
            float angle = s * Mathf.PI * 2f / segments;
            vh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
        }

        for (int s = 0; s < segments; s++)
        {
            vh.AddTriangle(i, i + s + 1, i + s + 2);
        }
    }
}
