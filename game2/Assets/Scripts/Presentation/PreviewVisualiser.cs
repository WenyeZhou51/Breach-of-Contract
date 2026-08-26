using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class PreviewVisualiser : MonoBehaviour
{
    [SerializeField] private Tilemap previewTilemap;
    [SerializeField] private TileBase highlightTile;

    public Tilemap CreateOverlayTilemap(string objectName, int sortingOrderOffset)
    {
        Transform parent = previewTilemap != null ? previewTilemap.transform.parent : transform;
        GameObject overlay = new GameObject(objectName);
        overlay.transform.SetParent(parent, false);

        Tilemap tilemap = overlay.AddComponent<Tilemap>();
        TilemapRenderer renderer = overlay.AddComponent<TilemapRenderer>();

        if (previewTilemap != null)
        {
            tilemap.tileAnchor = previewTilemap.tileAnchor;
            tilemap.orientation = previewTilemap.orientation;
        }

        if (previewTilemap != null && previewTilemap.TryGetComponent(out TilemapRenderer sourceRenderer))
        {
            renderer.sortingLayerID = sourceRenderer.sortingLayerID;
            renderer.sortingOrder = sourceRenderer.sortingOrder + sortingOrderOffset;
            renderer.mode = sourceRenderer.mode;
        }

        return tilemap;
    }

    public TileBase CreateTintedTile(Color color)
    {
        if (highlightTile is Tile source)
        {
            Tile copy = ScriptableObject.CreateInstance<Tile>();
            copy.sprite = source.sprite;
            copy.color = color;
            copy.colliderType = Tile.ColliderType.None;
            return copy;
        }

        return highlightTile;
    }

    public TileBase CreateTileOutlineTile(Color color)
    {
        if (highlightTile is not Tile source || source.sprite == null)
        {
            return highlightTile;
        }

        Sprite sprite = source.sprite;
        int width = Mathf.Max(1, Mathf.RoundToInt(sprite.rect.width));
        int height = Mathf.Max(1, Mathf.RoundToInt(sprite.rect.height));
        Color[] sourcePixels = ReadSpritePixels(sprite, width, height);

        const int scale = 4;
        int texW = width * scale;
        int texH = height * scale;
        bool[] opaque = new bool[texW * texH];

        for (int y = 0; y < texH; y++)
        {
            int srcY = Mathf.Min(height - 1, y / scale);
            for (int x = 0; x < texW; x++)
            {
                int srcX = Mathf.Min(width - 1, x / scale);
                opaque[y * texW + x] = sourcePixels[srcY * width + srcX].a > 0.15f;
            }
        }

        float thickness = Mathf.Max(10f, Mathf.Min(texW, texH) * 0.2f);
        Texture2D texture = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < texH; y++)
        {
            for (int x = 0; x < texW; x++)
            {
                int index = y * texW + x;
                if (!opaque[index])
                {
                    texture.SetPixel(x, y, Color.clear);
                    continue;
                }

                float distance = DistanceToTransparent(opaque, texW, texH, x, y, thickness);
                if (distance > thickness)
                {
                    texture.SetPixel(x, y, Color.clear);
                    continue;
                }

                Color pixel = color;
                pixel.a *= Mathf.Clamp01(1.2f - distance / thickness);
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();

        Vector2 pivot = sprite.pivot;
        pivot.x /= sprite.rect.width;
        pivot.y /= sprite.rect.height;

        Sprite outlined = Sprite.Create(
            texture,
            new Rect(0f, 0f, texW, texH),
            pivot,
            sprite.pixelsPerUnit * scale);

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = outlined;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private static Color[] ReadSpritePixels(Sprite sprite, int width, int height)
    {
        Texture2D source = sprite.texture;
        Rect rect = sprite.rect;
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        readable.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
        readable.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Color[] pixels = readable.GetPixels((int)rect.x, (int)rect.y, width, height);
        Object.Destroy(readable);
        return pixels;
    }

    private static float DistanceToTransparent(bool[] opaque, int width, int height, int x, int y, float maxDistance)
    {
        int radius = Mathf.CeilToInt(maxDistance);
        float best = maxDistance + 1f;

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int nx = x + dx;
                int ny = y + dy;
                bool outside = nx < 0 || ny < 0 || nx >= width || ny >= height;
                if (!outside && opaque[ny * width + nx])
                {
                    continue;
                }

                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance < best)
                {
                    best = distance;
                }
            }
        }

        return best;
    }

    public void Show(IPreviewData previewData)
    {
        Clear();
        
        switch(previewData)
        {
            case PathPreviewData pathPreviewData:
                DrawPath(pathPreviewData);
                break;

            case AttackTargetPreviewData attackTargetPreviewData:
                DrawSingle(attackTargetPreviewData);
                break;

            case AreaPreviewData areaPreviewData:
                DrawArea(areaPreviewData);
                break;

            case KnockbackPreviewData knockbackPreviewData:
                DrawKnockback(knockbackPreviewData);
                break;
        }
    }

    public void DrawPath(PathPreviewData pathPreviewData)
    {
        foreach (Vector3Int tile in pathPreviewData.Path)
        {
            previewTilemap.SetTile(tile, highlightTile);
        }
    }

    public void DrawSingle(AttackTargetPreviewData targetPreviewData)
    {
        previewTilemap.SetTile(targetPreviewData.Target.GridPos, highlightTile);
    }

    public void DrawArea(AreaPreviewData areaPreviewData)
    {
        if (areaPreviewData.Tiles == null)
        {
            return;
        }

        foreach (Vector3Int tile in areaPreviewData.Tiles)
        {
            previewTilemap.SetTile(tile, highlightTile);
        }
    }

    public void DrawKnockback(KnockbackPreviewData knockbackPreviewData)
    {
        previewTilemap.SetTile(knockbackPreviewData.TargetPos, highlightTile);
        previewTilemap.SetTile(knockbackPreviewData.DestinationPos, highlightTile);
    }

    public void Clear()
    {
        previewTilemap.ClearAllTiles();
    }
}
