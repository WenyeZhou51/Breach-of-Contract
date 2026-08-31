using System.Collections;
using UnityEngine;

/// <summary>
/// Comic stun stars that orbit a unit's head. Presentation only.
/// </summary>
public class StunStarsView : MonoBehaviour
{
    private const int StarCount = 4;
    private const float OrbitRadius = 0.42f;
    private const float OrbitHeight = 2.72f;
    private const float OrbitSpeed = 2.4f;
    private const float BobAmount = 0.06f;

    private static readonly Color StarColor = new Color(1f, 0.88f, 0.28f, 1f);

    private Transform starRoot;
    private Transform[] stars;
    private Coroutine showRoutine;
    private float spin;

    public void Show(float delay)
    {
        EnsureStars();
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        if (delay > 0f && isActiveAndEnabled)
        {
            starRoot.gameObject.SetActive(false);
            showRoutine = StartCoroutine(ShowAfterDelay(delay));
            return;
        }

        starRoot.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        if (starRoot != null)
        {
            starRoot.gameObject.SetActive(false);
        }
    }

    private IEnumerator ShowAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (starRoot != null)
        {
            starRoot.gameObject.SetActive(true);
        }

        showRoutine = null;
    }

    private void LateUpdate()
    {
        if (starRoot == null || !starRoot.gameObject.activeSelf || stars == null)
        {
            return;
        }

        spin += Time.deltaTime * OrbitSpeed;
        Camera camera = Camera.main;
        for (int i = 0; i < stars.Length; i++)
        {
            float angle = spin + i * Mathf.PI * 2f / stars.Length;
            Vector3 local = new Vector3(
                Mathf.Cos(angle) * OrbitRadius,
                BobAmount * Mathf.Sin(spin * 2f + i),
                Mathf.Sin(angle) * OrbitRadius);
            stars[i].localPosition = local;
            if (camera != null)
            {
                stars[i].rotation = Quaternion.LookRotation(camera.transform.forward, Vector3.up);
            }
        }
    }

    private void EnsureStars()
    {
        if (starRoot != null)
        {
            return;
        }

        GameObject root = new GameObject("StunStars");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, OrbitHeight, 0f);
        starRoot = root.transform;
        stars = new Transform[StarCount];
        Mesh starMesh = BuildStarMesh();
        Material material = PresentationMaterials.CreateUnlit(StarColor, true);
        for (int i = 0; i < StarCount; i++)
        {
            GameObject star = new GameObject("StunStar_" + i);
            star.transform.SetParent(starRoot, false);
            star.AddComponent<MeshFilter>().sharedMesh = starMesh;
            MeshRenderer renderer = star.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            star.transform.localScale = Vector3.one * 0.22f;
            stars[i] = star.transform;
        }

        starRoot.gameObject.SetActive(false);
    }

    private static Mesh BuildStarMesh()
    {
        const int points = 5;
        const float outer = 0.5f;
        const float inner = 0.22f;
        Vector3[] vertices = new Vector3[points * 2 + 1];
        vertices[0] = Vector3.zero;
        for (int i = 0; i < points; i++)
        {
            float outerAngle = -Mathf.PI * 0.5f + i * Mathf.PI * 2f / points;
            float innerAngle = outerAngle + Mathf.PI / points;
            vertices[1 + i * 2] = new Vector3(Mathf.Cos(outerAngle) * outer, Mathf.Sin(outerAngle) * outer, 0f);
            vertices[2 + i * 2] = new Vector3(Mathf.Cos(innerAngle) * inner, Mathf.Sin(innerAngle) * inner, 0f);
        }

        int[] triangles = new int[points * 2 * 3];
        int write = 0;
        for (int i = 0; i < points * 2; i++)
        {
            triangles[write++] = 0;
            triangles[write++] = 1 + i;
            triangles[write++] = 1 + (i + 1) % (points * 2);
        }

        Mesh mesh = new Mesh { name = "StunStar" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
