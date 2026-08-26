using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] float moveSpeed = 10f;
    [SerializeField] float scrollFactor = 1f;

    private Camera cam;

    private void Awake()
    {
        cam = Camera.main;
    }

    public void Move(Vector3 camMoveDir)
    {
        transform.position += camMoveDir * moveSpeed * Time.deltaTime;
    }

    public void Zoom(float camZoom)
    {
        cam.orthographicSize -= scrollFactor * camZoom;

        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, 2f, 7f);
    }

    public void PanByScreenDelta(Vector2 screenDelta)
    {
        if (cam == null || screenDelta.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 from = cam.ScreenToWorldPoint(Vector3.zero);
        Vector3 to = cam.ScreenToWorldPoint(new Vector3(screenDelta.x, screenDelta.y, 0f));
        Vector3 worldDelta = from - to;
        worldDelta.z = 0f;
        transform.position += worldDelta;
    }

    public void FocusOn(Vector3 worldPos)
    {
        Vector3 position = transform.position;
        transform.position = new Vector3(worldPos.x, worldPos.y, position.z);
    }
}
