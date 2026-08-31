using UnityEngine;

/// <summary>
/// Bakes a top-down thumbnail of a chunk for the contract board. One texel per
/// tile; the RawImage that shows it does the scaling with point filtering.
/// </summary>
public static class ChunkPreviewTextureFactory
{
    public static Texture2D Create(ChunkDefinition chunk)
    {
        if (chunk == null || chunk.Width <= 0 || chunk.Height <= 0)
        {
            return null;
        }

        Texture2D texture = new Texture2D(chunk.Width, chunk.Height, TextureFormat.RGBA32, false)
        {
            name = $"ChunkPreview_{chunk.name}",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        for (int y = 0; y < chunk.Height; y++)
        {
            for (int x = 0; x < chunk.Width; x++)
            {
                // Grid y grows upward, texture rows do too, so no flip is needed.
                texture.SetPixel(x, y, ChunkPreviewPalette.CellColor(chunk, x, y));
            }
        }

        if (chunk.SpawnableTiles != null)
        {
            foreach (Vector3Int spawn in chunk.SpawnableTiles)
            {
                if (spawn.x >= 0 && spawn.x < chunk.Width && spawn.y >= 0 && spawn.y < chunk.Height)
                {
                    texture.SetPixel(spawn.x, spawn.y, ChunkPreviewPalette.Spawn);
                }
            }
        }

        texture.Apply();
        return texture;
    }
}
