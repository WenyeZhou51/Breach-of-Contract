using System.Collections;
using UnityEngine;

public class UnitView : MonoBehaviour, ISelectable
{
    private static Sprite shadowSprite;
    private static Sprite ringSprite;

    private GridCoordinateSystem gridCoordinateSystem;
    private Unit unit;

    [SerializeField] private GameObject selectIndication;

    private SpriteRenderer bodyRenderer;
    private SpriteRenderer shadowRenderer;
    private SpriteRenderer ringRenderer;
    private HealthPipView healthPips;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        bodyRenderer = GetComponent<SpriteRenderer>();

        if (selectIndication != null)
        {
            selectIndication.SetActive(false);
        }

        EnsureMarkers();
        SetSelection(false);
        SetVisible(false);
    }

    public void SetPosition(Vector3Int pos)
    {
        transform.position = gridCoordinateSystem.GridToWorld(pos);
    }

    public void Bind(Unit unit)
    {
        this.unit = unit;
        ApplyTeamTint();

        if (healthPips == null)
        {
            healthPips = gameObject.AddComponent<HealthPipView>();
        }

        healthPips.Bind(unit, bodyRenderer);
        SetHunkered(unit != null && unit.IsHunkered);
    }

    public IEnumerator MoveTo(Vector3 targetPos, float speed = 5f)
    {
        float step = Mathf.Max(0.4f, speed);
        while ((transform.position - targetPos).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, step * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPos;
    }

    public void PlayFallAndDestroy()
    {
        StopAllCoroutines();
        StartCoroutine(FallAndDestroy());
    }

    private IEnumerator FallAndDestroy()
    {
        Vector3 start = transform.position;
        Vector3 end = start + new Vector3(0f, -1.4f, 0f);
        const float duration = 0.4f;
        float elapsed = 0f;
        Color bodyColor = bodyRenderer != null ? bodyRenderer.color : Color.white;
        Color shadowColor = shadowRenderer != null ? shadowRenderer.color : Color.black;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = Vector3.Lerp(start, end, t * t);
            float alpha = 1f - t;
            if (bodyRenderer != null)
            {
                Color color = bodyColor;
                color.a = alpha;
                bodyRenderer.color = color;
            }

            if (shadowRenderer != null)
            {
                Color color = shadowColor;
                color.a = shadowColor.a * alpha;
                shadowRenderer.color = color;
            }

            if (ringRenderer != null)
            {
                ringRenderer.enabled = false;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    public void SetHunkered(bool value)
    {
        transform.localScale = value ? new Vector3(1f, 0.82f, 1f) : Vector3.one;
    }

    public void SetSelection(bool value)
    {
        if (ringRenderer != null)
        {
            ringRenderer.enabled = value;
        }
    }

    public void SetVisible(bool value)
    {
        gameObject.SetActive(value);
    }

    public Unit GetUnit()
    {
        return unit;
    }

    private void ApplyTeamTint()
    {
        if (shadowRenderer == null || unit == null)
        {
            return;
        }

        shadowRenderer.color = unit.Team == Team.Player
            ? new Color(0.35f, 0.72f, 0.95f, 0.45f)
            : new Color(0.85f, 0.2f, 0.18f, 0.45f);

        if (ringRenderer != null)
        {
            ringRenderer.color = unit.Team == Team.Player
                ? new Color(0.95f, 0.82f, 0.28f, 0.95f)
                : new Color(1f, 0.45f, 0.2f, 0.95f);
        }
    }

    private void EnsureMarkers()
    {
        if (shadowRenderer != null)
        {
            return;
        }

        shadowSprite ??= CreateEllipseSprite(128, 64, new Color(0f, 0f, 0f, 0.45f), Color.clear, 0);
        ringSprite ??= CreateEllipseSprite(128, 64, new Color(0f, 0f, 0f, 0f), Color.white, 5);

        int sortingLayer = bodyRenderer != null ? bodyRenderer.sortingLayerID : 0;
        int sortingOrder = bodyRenderer != null ? bodyRenderer.sortingOrder : 0;

        shadowRenderer = CreateMarker("GroundShadow", shadowSprite, sortingLayer, sortingOrder - 2);
        ringRenderer = CreateMarker("SelectionRing", ringSprite, sortingLayer, sortingOrder - 1);
        ringRenderer.enabled = false;
    }

    private SpriteRenderer CreateMarker(string markerName, Sprite sprite, int sortingLayer, int sortingOrder)
    {
        GameObject marker = new GameObject(markerName);
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = Vector3.zero;
        marker.transform.localScale = new Vector3(1.05f, 0.55f, 1f);

        SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private static Sprite CreateEllipseSprite(int width, int height, Color fill, Color outline, int outlineWidth)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float cx = (width - 1) * 0.5f;
        float cy = (height - 1) * 0.5f;
        float rx = cx - 1f;
        float ry = cy - 1f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x - cx) / rx;
                float ny = (y - cy) / ry;
                float d = nx * nx + ny * ny;

                if (d > 1f)
                {
                    texture.SetPixel(x, y, Color.clear);
                    continue;
                }

                float edge = 1f - Mathf.Sqrt(d);
                float outlineNorm = outlineWidth / rx;
                if (outlineWidth > 0 && edge <= outlineNorm)
                {
                    Color color = outline;
                    color.a *= Mathf.Clamp01(edge / outlineNorm * 3f);
                    texture.SetPixel(x, y, color);
                }
                else
                {
                    texture.SetPixel(x, y, fill);
                }
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 64f);
    }
}
