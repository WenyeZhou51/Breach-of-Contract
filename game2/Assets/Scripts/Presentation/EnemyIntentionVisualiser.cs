using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws an inspected enemy's plan: a semi-transparent red arrow that follows
/// its move path, and when it intends to attack, a pulsing red target mark on
/// the victim's tile, a scrolling yellow dashed arrow from the attack origin to
/// the victim, and a yellow outline around the victim's tile.
/// </summary>
public class EnemyIntentionVisualiser : MonoBehaviour
{
    private static readonly Color MoveArrowColor = new Color(0.93f, 0.2f, 0.16f, 0.5f);
    private static readonly Color AttackDashColor = new Color(1f, 0.85f, 0.25f, 0.85f);
    private static readonly Color TargetMarkColor = new Color(0.95f, 0.15f, 0.1f, 0.6f);
    private static readonly Color TargetOutlineColor = new Color(1f, 0.85f, 0.25f, 0.9f);

    private const float MoveArrowWidth = 0.34f;
    private const float MoveHeadLength = 0.5f;
    private const float MoveHeadWidth = 0.68f;
    private const float DashWidth = 0.16f;
    private const float DashHeadLength = 0.38f;
    private const float DashHeadWidth = 0.42f;
    private const float DashesPerUnit = 1.4f;

    private GridCoordinateSystem gridCoordinateSystem;

    private MeshFilter moveArrowFilter;
    private MeshRenderer moveArrowRenderer;
    private MeshFilter attackDashFilter;
    private MeshRenderer attackDashRenderer;
    private MeshFilter attackHeadFilter;
    private MeshRenderer attackHeadRenderer;
    private GameObject targetMark;
    private GameObject targetOutline;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem, UnitViewRegistry unitViewRegistry)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        Clear();
    }

    public void Show(EnemyIntention intention)
    {
        Clear();

        if (intention == null || gridCoordinateSystem == null)
        {
            return;
        }

        if (intention.HasMove)
        {
            ShowMoveArrow(BuildBentPath(ToWorld(intention.MovePath)));
        }

        if (intention.HasAttack)
        {
            ShowAttack(intention);
        }
    }

    public void Clear()
    {
        SetActive(moveArrowRenderer, false);
        SetActive(attackDashRenderer, false);
        SetActive(attackHeadRenderer, false);
        if (targetMark != null)
        {
            targetMark.SetActive(false);
        }

        if (targetOutline != null)
        {
            targetOutline.SetActive(false);
        }
    }

    private void ShowMoveArrow(List<Vector3> curve)
    {
        if (curve == null || curve.Count < 2)
        {
            return;
        }

        EnsureMoveArrow();

        float length = GetLength(curve);
        Vector3 tip = curve[curve.Count - 1];
        List<Vector3> body = TrimCurve(curve, Mathf.Max(0.05f, length - MoveHeadLength));
        Vector3 headBase = body[body.Count - 1];
        Vector3 headDir = tip - headBase;

        Mesh mesh = moveArrowFilter.sharedMesh;
        BuildArrowMesh(mesh, body, MoveArrowWidth, headBase, headDir, MoveHeadWidth);
        SetActive(moveArrowRenderer, true);
    }

    private void ShowAttack(EnemyIntention intention)
    {
        Vector3 from = Lift(gridCoordinateSystem.GridToWorld(intention.AttackOrigin));
        Vector3 to = Lift(gridCoordinateSystem.GridToWorld(intention.AttackTarget.GridPos));
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.1f)
        {
            return;
        }

        Vector3 dir = delta / distance;
        float cell = gridCoordinateSystem.CellSize;

        EnsureTargetMark();
        targetMark.transform.position = to + Vector3.up * 0.06f;
        targetMark.transform.localScale = new Vector3(cell * 1.25f, 1f, cell * 1.25f);
        targetMark.SetActive(true);

        EnsureTargetOutline();
        targetOutline.transform.position = to + Vector3.up * 0.045f;
        targetOutline.transform.localScale = new Vector3(cell * 0.98f, 1f, cell * 0.98f);
        targetOutline.SetActive(true);

        // Keep the dashed arrow clear of the move arrowhead on one side and the
        // target mark on the other.
        Vector3 dashStart = from + dir * Mathf.Min(0.6f, distance * 0.25f);
        Vector3 headTip = to - dir * (cell * 0.55f);
        Vector3 headBase = headTip - dir * DashHeadLength;
        float dashLength = Vector3.Distance(dashStart, headBase);
        if (dashLength < 0.15f)
        {
            return;
        }

        EnsureAttackDash();
        BuildRibbonMesh(
            attackDashFilter.sharedMesh,
            new List<Vector3> { dashStart, headBase },
            DashWidth);
        attackDashRenderer.material.SetFloat(
            Shader.PropertyToID("_DashCount"),
            Mathf.Max(2f, Mathf.Round(dashLength * DashesPerUnit)));
        SetActive(attackDashRenderer, true);

        BuildHeadMesh(attackHeadFilter.sharedMesh, headBase, headTip - headBase, DashHeadWidth);
        SetActive(attackHeadRenderer, true);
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
            Vector3 world = Lift(gridCoordinateSystem.GridToWorld(path[i]));
            if (points.Count == 0 || (world - points[points.Count - 1]).sqrMagnitude > 0.0001f)
            {
                points.Add(world);
            }
        }

        return points;
    }

    private static Vector3 Lift(Vector3 world)
    {
        world.y += 0.12f;
        return world;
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

    /// <summary>Ribbon along the polyline plus an arrowhead triangle, in one mesh.</summary>
    private static void BuildArrowMesh(
        Mesh mesh,
        IReadOnlyList<Vector3> body,
        float width,
        Vector3 headBase,
        Vector3 headDir,
        float headWidth)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        AppendRibbon(vertices, uv, triangles, body, width);
        AppendHead(vertices, uv, triangles, headBase, headDir, headWidth);
        Commit(mesh, vertices, uv, triangles);
    }

    private static void BuildRibbonMesh(Mesh mesh, IReadOnlyList<Vector3> points, float width)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        AppendRibbon(vertices, uv, triangles, points, width);
        Commit(mesh, vertices, uv, triangles);
    }

    private static void BuildHeadMesh(Mesh mesh, Vector3 headBase, Vector3 headDir, float headWidth)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        AppendHead(vertices, uv, triangles, headBase, headDir, headWidth);
        Commit(mesh, vertices, uv, triangles);
    }

    private static void AppendRibbon(
        List<Vector3> vertices,
        List<Vector2> uv,
        List<int> triangles,
        IReadOnlyList<Vector3> points,
        float width)
    {
        if (points == null || points.Count < 2)
        {
            return;
        }

        float total = GetLength(points);
        if (total < 0.001f)
        {
            return;
        }

        int baseIndex = vertices.Count;
        float travelled = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 forward;
            if (i == 0)
            {
                forward = points[1] - points[0];
            }
            else if (i == points.Count - 1)
            {
                forward = points[i] - points[i - 1];
                travelled += Vector3.Distance(points[i - 1], points[i]);
            }
            else
            {
                forward = points[i + 1] - points[i - 1];
                travelled += Vector3.Distance(points[i - 1], points[i]);
            }

            forward.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, forward.normalized) * (width * 0.5f);
            float u = travelled / total;
            vertices.Add(points[i] - side);
            vertices.Add(points[i] + side);
            uv.Add(new Vector2(u, 0f));
            uv.Add(new Vector2(u, 1f));
        }

        for (int i = 0; i < points.Count - 1; i++)
        {
            int a = baseIndex + i * 2;
            triangles.Add(a);
            triangles.Add(a + 2);
            triangles.Add(a + 1);
            triangles.Add(a + 1);
            triangles.Add(a + 2);
            triangles.Add(a + 3);
        }
    }

    private static void AppendHead(
        List<Vector3> vertices,
        List<Vector2> uv,
        List<int> triangles,
        Vector3 headBase,
        Vector3 headDir,
        float headWidth)
    {
        headDir.y = 0f;
        if (headDir.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 tip = headBase + headDir;
        Vector3 side = Vector3.Cross(Vector3.up, headDir.normalized) * (headWidth * 0.5f);

        int baseIndex = vertices.Count;
        vertices.Add(headBase - side);
        vertices.Add(headBase + side);
        vertices.Add(tip);
        // uv.y fades the barbs while keeping the centre line solid.
        uv.Add(new Vector2(0f, 0f));
        uv.Add(new Vector2(0f, 1f));
        uv.Add(new Vector2(1f, 0.5f));
        triangles.Add(baseIndex);
        triangles.Add(baseIndex + 2);
        triangles.Add(baseIndex + 1);
    }

    private static void Commit(Mesh mesh, List<Vector3> vertices, List<Vector2> uv, List<int> triangles)
    {
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    private void EnsureMoveArrow()
    {
        if (moveArrowFilter != null)
        {
            return;
        }

        CreateMeshObject("MoveArrow", "Breach/IntentionArrow", MoveArrowColor,
            out moveArrowFilter, out moveArrowRenderer);
    }

    private void EnsureAttackDash()
    {
        if (attackDashFilter == null)
        {
            CreateMeshObject("AttackDash", "Breach/DashedLine", AttackDashColor,
                out attackDashFilter, out attackDashRenderer);
        }

        if (attackHeadFilter == null)
        {
            CreateMeshObject("AttackHead", "Breach/IntentionArrow", AttackDashColor,
                out attackHeadFilter, out attackHeadRenderer);
        }
    }

    private void EnsureTargetMark()
    {
        if (targetMark != null)
        {
            return;
        }

        targetMark = CreateQuadObject("TargetMark", "Breach/TargetMark", TargetMarkColor);
    }

    private void EnsureTargetOutline()
    {
        if (targetOutline != null)
        {
            return;
        }

        targetOutline = CreateQuadObject("TargetOutline", "Breach/TileOutline", TargetOutlineColor);
    }

    private void CreateMeshObject(
        string objectName,
        string shaderName,
        Color color,
        out MeshFilter filter,
        out MeshRenderer renderer)
    {
        GameObject instance = new GameObject(objectName);
        instance.transform.SetParent(transform, false);
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.identity;

        filter = instance.AddComponent<MeshFilter>();
        filter.sharedMesh = new Mesh { name = objectName + "Mesh" };
        renderer = instance.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.material = PresentationMaterials.CreateFromShader(shaderName, color);
        instance.SetActive(false);
    }

    private GameObject CreateQuadObject(string objectName, string shaderName, Color color)
    {
        GameObject instance = new GameObject(objectName);
        instance.transform.SetParent(transform, false);
        instance.transform.rotation = Quaternion.identity;

        MeshFilter filter = instance.AddComponent<MeshFilter>();
        filter.sharedMesh = PresentationMaterials.WorldQuad();
        MeshRenderer renderer = instance.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.material = PresentationMaterials.CreateFromShader(shaderName, color);
        instance.SetActive(false);
        return instance;
    }

    private static void SetActive(MeshRenderer renderer, bool value)
    {
        if (renderer != null)
        {
            renderer.gameObject.SetActive(value);
        }
    }
}
