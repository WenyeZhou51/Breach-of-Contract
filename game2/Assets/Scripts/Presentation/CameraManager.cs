using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] float moveSpeed = 12f;
    [SerializeField] float scrollFactor = 1f;
    [SerializeField] float pitch = 30f;
    [SerializeField] float yaw = 45f;
    [SerializeField] float rotateSpeed = 360f;
    [SerializeField] float rigDistance = 48f;
    [SerializeField] float minOrthoSize = 4f;
    [SerializeField] float maxOrthoSize = 22f;
    [SerializeField] float defaultOrthoSize = 10f;
    [SerializeField] float defaultTilesInView = 10f;

    private Camera cam;
    private Vector3 lookTarget;
    private Light sun;
    private float yawTarget;
    private bool rigReady;

    private void Awake()
    {
        cam = Camera.main;
        lookTarget = Vector3.zero;
    }

    public void ConfigureIsometric(float tileWorldSize = 0f)
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null)
        {
            return;
        }

        cam.orthographic = true;
        cam.orthographicSize = ResolveDefaultOrthoSize(tileWorldSize);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.042f, 0.048f, 0.082f, 1f);
        lookTarget = Flatten(transform.position);
        yawTarget = yaw;
        ApplyRig();
        EnsureSun();
        rigReady = true;
    }

    public void RotateYaw(float degrees)
    {
        yawTarget += degrees;
    }

    private float ResolveDefaultOrthoSize(float tileWorldSize)
    {
        if (tileWorldSize <= 0f || defaultTilesInView <= 0f)
        {
            return defaultOrthoSize;
        }

        // Orthographic size is half the vertical view height in world units, so
        // horizontal span = 2 * size * aspect. Size the view to fit roughly
        // defaultTilesInView tiles across the screen width.
        float aspect = cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
        float size = defaultTilesInView * tileWorldSize / (2f * aspect);
        return Mathf.Clamp(size, minOrthoSize, maxOrthoSize);
    }

    private void EnsureSun()
    {
        if (sun == null)
        {
            GameObject sunObject = new GameObject("IsometricSun");
            sun = sunObject.AddComponent<Light>();
        }

        ConfigureSun(sun);
    }

    public void Move(Vector3 camMoveDir)
    {
        Vector3 right = GroundRight();
        Vector3 forward = GroundForward();
        lookTarget += (right * camMoveDir.x + forward * camMoveDir.y) * moveSpeed * Time.deltaTime;
    }

    public void Zoom(float camZoom)
    {
        if (cam == null || Mathf.Abs(camZoom) < 0.0001f)
        {
            return;
        }

        float delta = camZoom;
        if (Mathf.Abs(delta) > 2f)
        {
            delta = Mathf.Sign(delta) * 1.15f;
        }

        cam.orthographicSize = Mathf.Clamp(
            cam.orthographicSize - scrollFactor * delta,
            minOrthoSize,
            maxOrthoSize);
    }

    public void PanByScreenDelta(Vector2 screenDelta)
    {
        if (cam == null || screenDelta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        float worldPerPixel = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
        lookTarget -= GroundRight() * screenDelta.x * worldPerPixel;
        lookTarget -= GroundScreenUp() * screenDelta.y * worldPerPixel;
    }

    public void FocusOn(Vector3 worldPos)
    {
        lookTarget = Flatten(worldPos);
    }

    private void LateUpdate()
    {
        if (!rigReady || cam == null)
        {
            return;
        }

        yaw = Mathf.MoveTowardsAngle(yaw, yawTarget, rotateSpeed * Time.deltaTime);
        ApplyRig();
    }

    private void ApplyRig()
    {
        if (cam == null)
        {
            return;
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rotation;
        transform.position = lookTarget + rotation * new Vector3(0f, 0f, -rigDistance);
    }

    private Vector3 GroundRight()
    {
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up);
        return right.sqrMagnitude < 0.0001f ? Vector3.right : right.normalized;
    }

    private Vector3 GroundForward()
    {
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        return forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
    }

    private Vector3 GroundScreenUp()
    {
        Vector3 up = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        return up.sqrMagnitude < 0.0001f ? Vector3.forward : up.normalized;
    }

    private static Vector3 Flatten(Vector3 worldPos)
    {
        return new Vector3(worldPos.x, 0f, worldPos.z);
    }

    private static void ConfigureSun(Light light)
    {
        // Warm key from a shallow angle so the cel band split lands across the
        // side faces of the tile blocks rather than straight down onto the tops.
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.color = new Color(1f, 0.94f, 0.84f, 1f);
        light.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
    }
}
