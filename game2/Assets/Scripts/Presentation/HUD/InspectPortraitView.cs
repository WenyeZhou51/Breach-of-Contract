using UnityEngine;
using UnityEngine.UI;

public class InspectPortraitView : MonoBehaviour
{
    private const int PreviewLayer = 31;
    private const int TextureSize = 256;
    private const float ModelHeight = 2.89f;

    private static int stageSerial;

    private Camera previewCamera;
    private Transform stage;
    private RenderTexture renderTexture;
    private GameObject currentModel;
    private RawImage target;

    public void Bind(RawImage targetImage)
    {
        target = targetImage;
        EnsureStage();
    }

    public void Show(Unit unit)
    {
        EnsureStage();
        ClearModel();

        if (unit == null || target == null)
        {
            Hide();
            return;
        }

        GameObject source = UnitPresentationAssets.LoadModel(unit.Team);
        GameObject model;
        if (source != null &&
            (source.GetComponentInChildren<SkinnedMeshRenderer>(true) != null ||
             source.GetComponentInChildren<MeshRenderer>(true) != null))
        {
            model = Instantiate(source, stage, false);
            model.name = "PortraitModel";
        }
        else
        {
            model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            model.name = "PortraitPlaceholder";
            Object.Destroy(model.GetComponent<Collider>());
            model.GetComponent<MeshRenderer>().material = PresentationMaterials.CreateLit(
                unit.Team == Team.Player
                    ? new Color(0.35f, 0.62f, 0.85f, 1f)
                    : new Color(0.72f, 0.22f, 0.2f, 1f));
            model.transform.SetParent(stage, false);
            model.transform.localPosition = new Vector3(0f, 1f, 0f);
        }

        StripImportJunk(model);
        PresentationMaterials.StyliseRenderers(model);
        SnapFeet(model);

        Animator animator = model.GetComponent<Animator>();
        if (animator == null)
        {
            animator = model.GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }

        UnitAnimationDriver driver = model.GetComponent<UnitAnimationDriver>();
        if (driver == null)
        {
            driver = model.AddComponent<UnitAnimationDriver>();
        }

        UnitAnimationSettings settings = unit.Team == Team.Enemy
            ? UnitAnimationSettings.CreateEnemy()
            : UnitAnimationSettings.CreatePlayer();
        driver.Configure(animator, UnitPresentationAssets.LoadClips(unit.Team), settings);
        SetLayer(model, PreviewLayer);

        currentModel = model;
        previewCamera.enabled = true;
        target.enabled = true;
        target.texture = renderTexture;
    }

    public void Hide()
    {
        ClearModel();
        if (previewCamera != null)
        {
            previewCamera.enabled = false;
        }

        if (target != null)
        {
            target.enabled = false;
        }
    }

    private void OnDestroy()
    {
        ClearModel();
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
    }

    private void EnsureStage()
    {
        if (previewCamera != null)
        {
            return;
        }

        GameObject root = new GameObject("InspectPortraitStage");
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(stageSerial * 24f, -250f, 0f);
        stageSerial++;

        GameObject stageObject = new GameObject("Stage");
        stageObject.transform.SetParent(root.transform, false);
        stage = stageObject.transform;

        renderTexture = new RenderTexture(TextureSize, TextureSize, 16)
        {
            antiAliasing = 2,
            filterMode = FilterMode.Bilinear
        };
        renderTexture.Create();

        GameObject cameraObject = new GameObject("PortraitCamera");
        cameraObject.transform.SetParent(root.transform, false);
        previewCamera = cameraObject.AddComponent<Camera>();
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.08f, 0.08f, 0.09f, 1f);
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = 1.45f;
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 12f;
        previewCamera.cullingMask = 1 << PreviewLayer;
        previewCamera.depth = -20;
        previewCamera.targetTexture = renderTexture;
        previewCamera.enabled = false;
        cameraObject.transform.localRotation = Quaternion.Euler(18f, 32f, 0f);
        cameraObject.transform.localPosition = cameraObject.transform.localRotation * new Vector3(0f, 0.2f, -4.2f)
            + new Vector3(0f, 1.15f, 0f);

        SetLayer(root, PreviewLayer);
    }

    private void ClearModel()
    {
        if (currentModel != null)
        {
            Destroy(currentModel);
            currentModel = null;
        }
    }

    private static void SetLayer(GameObject root, int layer)
    {
        root.layer = layer;
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            children[i].gameObject.layer = layer;
        }
    }

    private static void StripImportJunk(GameObject model)
    {
        Camera[] cameras = model.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            Destroy(cameras[i].gameObject);
        }

        Light[] lights = model.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            Destroy(lights[i]);
        }
    }

    private static void SnapFeet(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        float height = bounds.size.y;
        if (height > 0.01f)
        {
            model.transform.localScale *= ModelHeight / height;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
        }

        Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        Vector3 localFeet = model.transform.parent.InverseTransformPoint(feet);
        model.transform.localPosition -= localFeet;
    }
}
