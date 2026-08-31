using UnityEngine;

/// <summary>
/// Comic fire tongues on a burning unit. Presentation only.
/// </summary>
public class BurningView : MonoBehaviour
{
    private const int FlameCount = 5;
    private const float OrbitRadius = 0.28f;
    private const float BaseHeight = 1.15f;

    private static readonly Color FlameColor = new Color(1f, 0.42f, 0.08f, 0.95f);
    private static readonly Color CoreColor = new Color(1f, 0.82f, 0.28f, 0.9f);

    private Transform flameRoot;
    private Transform[] flames;
    private float spin;

    public void Show()
    {
        EnsureFlames();
        flameRoot.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (flameRoot != null)
        {
            flameRoot.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (flameRoot == null || !flameRoot.gameObject.activeSelf || flames == null)
        {
            return;
        }

        spin += Time.deltaTime * 3.2f;
        for (int i = 0; i < flames.Length; i++)
        {
            float angle = spin + i * Mathf.PI * 2f / flames.Length;
            float bob = 0.12f * Mathf.Abs(Mathf.Sin(spin * 2.4f + i));
            flames[i].localPosition = new Vector3(
                Mathf.Cos(angle) * OrbitRadius,
                bob,
                Mathf.Sin(angle) * OrbitRadius);
            flames[i].localScale = Vector3.one * (0.16f + bob * 0.35f);
        }
    }

    private void EnsureFlames()
    {
        if (flameRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("BurningFlames");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, BaseHeight, 0f);
        flameRoot = root.transform;
        flames = new Transform[FlameCount];
        Mesh mesh = BuildFlameMesh();
        Material outer = PresentationMaterials.CreateUnlit(FlameColor, true);
        Material inner = PresentationMaterials.CreateUnlit(CoreColor, true);
        for (int i = 0; i < FlameCount; i++)
        {
            GameObject flame = new GameObject("Flame_" + i);
            flame.transform.SetParent(flameRoot, false);
            flame.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = flame.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = i % 2 == 0 ? outer : inner;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            flames[i] = flame.transform;
        }

        flameRoot.gameObject.SetActive(false);
    }

    private static Mesh BuildFlameMesh()
    {
        Vector3[] vertices =
        {
            new Vector3(0f, 0.7f, 0f),
            new Vector3(-0.28f, 0f, 0f),
            new Vector3(0.28f, 0f, 0f),
            new Vector3(0f, -0.12f, 0f)
        };
        int[] triangles = { 0, 1, 2, 1, 3, 2 };
        Mesh mesh = new Mesh { name = "BurnFlame" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
