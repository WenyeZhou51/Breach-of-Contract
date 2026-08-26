using System.Collections.Generic;
using UnityEngine;

public class EnemyIntentionVisualiser : MonoBehaviour
{
    private static readonly Color OutlineColor = new Color(0.1f, 0.02f, 0.02f, 1f);
    private static readonly Color MoveColor = new Color(0.93f, 0.2f, 0.16f, 1f);
    private static readonly Color AttackColor = new Color(1f, 0.58f, 0.22f, 1f);

    private GridCoordinateSystem gridCoordinateSystem;
    private UnitViewRegistry unitViewRegistry;
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    private int used;
    private Sprite discSprite;
    private Sprite barSprite;
    private Sprite triangleSprite;
    private int sortingLayerId;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem, UnitViewRegistry unitViewRegistry)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.unitViewRegistry = unitViewRegistry;
        discSprite = CreateDiscSprite();
        barSprite = CreateBarSprite();
        triangleSprite = CreateTriangleSprite();
        Clear();
    }

    public void Show(EnemyIntention intention)
    {
        Clear();

        if (intention == null || gridCoordinateSystem == null)
        {
            return;
        }

        CacheSortingLayer(intention.Actor);

        List<Vector3> moveCurve = null;
        if (intention.HasMove)
        {
            moveCurve = BuildBentPath(ToWorld(intention.MovePath));
            DrawOutlinedStroke(moveCurve, 0.13f, MoveColor, 18, 0.26f);
            PlaceOutlinedHead(moveCurve, 0.3f, 0.2f, MoveColor, 20);
        }

        if (intention.HasAttack)
        {
            GetAttackEndpoints(intention, moveCurve, out Vector3 from, out Vector3 to);
            DrawOutlinedDash(from, to, 0.07f, 0.13f, 0.1f, AttackColor, 22);
            PlaceOutlinedHead(to, to - from, 0.24f, 0.16f, AttackColor, 24);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
            {
                pool[i].gameObject.SetActive(false);
            }
        }

        used = 0;
    }

    private void CacheSortingLayer(Unit actor)
    {
        if (unitViewRegistry != null && actor != null)
        {
            UnitView view = unitViewRegistry.GetUnitView(actor);
            if (view != null && view.TryGetComponent(out SpriteRenderer body))
            {
                sortingLayerId = body.sortingLayerID;
                return;
            }
        }

        TilemapRendererHint(out sortingLayerId);
    }

    private void TilemapRendererHint(out int layerId)
    {
        layerId = sortingLayerId;
        UnityEngine.Tilemaps.TilemapRenderer tilemapRenderer =
            GetComponentInParent<UnityEngine.Tilemaps.TilemapRenderer>();
        if (tilemapRenderer == null)
        {
            tilemapRenderer = GetComponentInChildren<UnityEngine.Tilemaps.TilemapRenderer>();
        }

        if (tilemapRenderer != null)
        {
            layerId = tilemapRenderer.sortingLayerID;
        }
    }

    private List<Vector3> ToWorld(IReadOnlyList<Vector3Int> path)
    {
        List<Vector3> points = new List<Vector3>();
        if (path == null)
        {
            return points;
        }

        for (int i = 0; i < path.Count; i++)
        {
            Vector3 world = gridCoordinateSystem.GridToWorld(path[i]);
            if (points.Count == 0 || (world - points[points.Count - 1]).sqrMagnitude > 0.0001f)
            {
                points.Add(world);
            }
        }

        return points;
    }

    private static List<Vector3> BuildBentPath(IReadOnlyList<Vector3> points)
    {
        List<Vector3> simple = CollapseColinear(points);
        List<Vector3> curve = new List<Vector3>();
        if (simple.Count == 0)
        {
            return curve;
        }

        if (simple.Count <= 2)
        {
            curve.AddRange(simple);
            return curve;
        }

        curve.Add(simple[0]);
        for (int i = 1; i < simple.Count - 1; i++)
        {
            Vector3 prev = simple[i - 1];
            Vector3 curr = simple[i];
            Vector3 next = simple[i + 1];
            Vector3 incoming = curr - prev;
            Vector3 outgoing = next - curr;
            float inLen = incoming.magnitude;
            float outLen = outgoing.magnitude;
            if (inLen < 0.0001f || outLen < 0.0001f)
            {
                continue;
            }

            Vector3 inDir = incoming / inLen;
            Vector3 outDir = outgoing / outLen;
            float inset = Mathf.Min(0.3f, inLen * 0.42f, outLen * 0.42f);
            if (Vector3.Dot(inDir, outDir) > 0.97f || inset < 0.05f)
            {
                AppendUnique(curve, curr);
                continue;
            }

            Vector3 start = curr - inDir * inset;
            Vector3 end = curr + outDir * inset;
            const int samples = 6;
            for (int s = 0; s <= samples; s++)
            {
                float t = s / (float)samples;
                AppendUnique(curve, QuadBezier(start, curr, end, t));
            }
        }

        AppendUnique(curve, simple[simple.Count - 1]);
        return curve;
    }

    private static List<Vector3> CollapseColinear(IReadOnlyList<Vector3> points)
    {
        List<Vector3> result = new List<Vector3>();
        if (points == null)
        {
            return result;
        }

        for (int i = 0; i < points.Count; i++)
        {
            AppendUnique(result, points[i]);
        }

        int index = 1;
        while (index < result.Count - 1)
        {
            Vector3 ab = (result[index] - result[index - 1]).normalized;
            Vector3 bc = (result[index + 1] - result[index]).normalized;
            if (Vector3.Dot(ab, bc) > 0.994f)
            {
                result.RemoveAt(index);
                continue;
            }

            index++;
        }

        return result;
    }

    private static void AppendUnique(List<Vector3> points, Vector3 point)
    {
        if (points.Count == 0 || (point - points[points.Count - 1]).sqrMagnitude > 0.00025f)
        {
            points.Add(point);
        }
    }

    private static Vector3 QuadBezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return (u * u * a) + (2f * u * t * b) + (t * t * c);
    }

    private void GetAttackEndpoints(
        EnemyIntention intention,
        List<Vector3> moveCurve,
        out Vector3 from,
        out Vector3 to)
    {
        from = gridCoordinateSystem.GridToWorld(intention.AttackOrigin);
        to = gridCoordinateSystem.GridToWorld(intention.AttackTarget.GridPos);
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 dir = delta.normalized;
        Vector3 side = new Vector3(-dir.y, dir.x, 0f);
        if (moveCurve != null && moveCurve.Count >= 2)
        {
            Vector3 moveDir = moveCurve[moveCurve.Count - 1] - moveCurve[moveCurve.Count - 2];
            if (Vector3.Dot(side, moveDir) > 0f)
            {
                side = -side;
            }

            from += dir * 0.26f + side * 0.15f;
            to += side * 0.15f - dir * 0.2f;
            return;
        }

        from += dir * 0.2f;
        to -= dir * 0.2f;
    }

    private void DrawOutlinedStroke(
        IReadOnlyList<Vector3> curve,
        float radius,
        Color color,
        int order,
        float tailReserve)
    {
        if (curve == null || curve.Count < 2)
        {
            return;
        }

        float drawable = Mathf.Max(0f, GetLength(curve) - tailReserve);
        List<Vector3> trimmed = TrimCurve(curve, drawable);
        DrawStroke(trimmed, radius * 1.55f, OutlineColor, order);
        DrawStroke(trimmed, radius, color, order + 1);
    }

    private void DrawStroke(IReadOnlyList<Vector3> curve, float radius, Color color, int order)
    {
        if (curve == null || curve.Count < 2)
        {
            return;
        }

        for (int i = 0; i < curve.Count; i++)
        {
            PlaceDisc(curve[i], radius, color, order);
        }

        for (int i = 0; i < curve.Count - 1; i++)
        {
            PlaceBar(curve[i], curve[i + 1], radius * 2f, color, order);
        }
    }

    private void DrawOutlinedDash(
        Vector3 start,
        Vector3 end,
        float radius,
        float dash,
        float gap,
        Color color,
        int order)
    {
        Vector3 delta = end - start;
        float length = delta.magnitude;
        if (length < 0.05f)
        {
            return;
        }

        Vector3 dir = delta / length;
        float traveled = 0f;
        bool drawing = true;
        while (traveled < length)
        {
            float span = drawing ? dash : gap;
            float next = Mathf.Min(length, traveled + span);
            if (drawing)
            {
                Vector3 a = start + dir * traveled;
                Vector3 b = start + dir * next;
                PlaceDisc(a, radius * 1.55f, OutlineColor, order);
                PlaceDisc(b, radius * 1.55f, OutlineColor, order);
                PlaceBar(a, b, radius * 3.1f, OutlineColor, order);
                PlaceDisc(a, radius, color, order + 1);
                PlaceDisc(b, radius, color, order + 1);
                PlaceBar(a, b, radius * 2f, color, order + 1);
            }

            traveled = next;
            drawing = !drawing;
        }
    }

    private static List<Vector3> TrimCurve(IReadOnlyList<Vector3> curve, float length)
    {
        List<Vector3> trimmed = new List<Vector3> { curve[0] };
        float remaining = length;
        for (int i = 0; i < curve.Count - 1; i++)
        {
            float segment = Vector3.Distance(curve[i], curve[i + 1]);
            if (segment < 0.0001f)
            {
                continue;
            }

            if (remaining <= segment)
            {
                trimmed.Add(Vector3.Lerp(curve[i], curve[i + 1], remaining / segment));
                return trimmed;
            }

            trimmed.Add(curve[i + 1]);
            remaining -= segment;
        }

        return trimmed;
    }

    private static float GetLength(IReadOnlyList<Vector3> curve)
    {
        float length = 0f;
        for (int i = 0; i < curve.Count - 1; i++)
        {
            length += Vector3.Distance(curve[i], curve[i + 1]);
        }

        return length;
    }

    private void PlaceOutlinedHead(IReadOnlyList<Vector3> curve, float length, float width, Color color, int order)
    {
        if (curve == null || curve.Count < 2)
        {
            return;
        }

        Vector3 tip = curve[curve.Count - 1];
        Vector3 dir = tip - curve[curve.Count - 2];
        PlaceOutlinedHead(tip, dir, length, width, color, order);
    }

    private void PlaceOutlinedHead(Vector3 tip, Vector3 direction, float length, float width, Color color, int order)
    {
        PlaceHead(tip, direction, length * 1.2f, width * 1.35f, OutlineColor, order);
        PlaceHead(tip, direction, length, width, color, order + 1);
    }

    private void PlaceDisc(Vector3 position, float radius, Color color, int order)
    {
        SpriteRenderer renderer = Rent(discSprite, color, order);
        renderer.transform.position = position;
        renderer.transform.rotation = Quaternion.identity;
        renderer.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
    }

    private void PlaceBar(Vector3 start, Vector3 end, float thickness, Color color, int order)
    {
        Vector3 delta = end - start;
        float length = delta.magnitude;
        if (length < 0.0001f)
        {
            return;
        }

        SpriteRenderer renderer = Rent(barSprite, color, order);
        renderer.transform.position = (start + end) * 0.5f;
        renderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        renderer.transform.localScale = new Vector3(length, thickness, 1f);
    }

    private void PlaceHead(Vector3 tip, Vector3 direction, float length, float width, Color color, int order)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.right;
        }

        SpriteRenderer renderer = Rent(triangleSprite, color, order);
        renderer.transform.position = tip;
        renderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        renderer.transform.localScale = new Vector3(length, width, 1f);
    }

    private SpriteRenderer Rent(Sprite sprite, Color color, int order)
    {
        SpriteRenderer renderer;
        if (used < pool.Count)
        {
            renderer = pool[used];
        }
        else
        {
            GameObject part = new GameObject("IntentionPart");
            part.transform.SetParent(transform, false);
            renderer = part.AddComponent<SpriteRenderer>();
            pool.Add(renderer);
        }

        used++;
        renderer.gameObject.SetActive(true);
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite CreateDiscSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - center) / center;
                float ny = (y - center) / center;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01((1f - d) / 0.12f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite CreateBarSprite()
    {
        Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                texture.SetPixel(x, y, Color.white);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
    }

    private static Sprite CreateTriangleSprite()
    {
        const int size = 24;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float ny = (y + 0.5f) / size;
                float maxX = 1f - Mathf.Abs(ny - 0.5f) * 2f;
                float nx = (x + 0.5f) / size;
                float edge = Mathf.Clamp01((maxX - nx) * 10f);
                texture.SetPixel(x, y, nx <= maxX ? new Color(1f, 1f, 1f, edge) : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(1f, 0.5f), size);
    }
}
