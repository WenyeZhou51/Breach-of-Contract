using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ChunkDefinition")]
public class ChunkDefinition : ScriptableObject
{
    public ChunkType Type;
    public string Name;
    public int Width;
    public int Height;

    public List<Vector3Int> SpawnableTiles;
    public List<EncounterDefinition> EncounterPool;

    public TileDefinition[] Tiles;

    public TileDefinition GetTile(int x, int y)
    {
        if (Tiles == null || Width <= 0 || Height <= 0)
        {
            return null;
        }

        if (x < 0 || y < 0 || x >= Width || y >= Height)
        {
            return null;
        }

        int index = (y * Width) + x;
        if (index < 0 || index >= Tiles.Length)
        {
            return null;
        }

        return Tiles[index];
    }

    public void SetTile(int x, int y, TileDefinition tile)
    {
        if (Tiles == null || Tiles.Length != Width * Height)
        {
            Resize(Width, Height);
        }

        if (x < 0 || y < 0 || x >= Width || y >= Height)
        {
            return;
        }

        Tiles[(y * Width) + x] = tile;
    }

    public bool IsPainted(int x, int y)
    {
        TileDefinition tile = GetTile(x, y);
        return tile != null && tile.floor != null;
    }

    public void Resize(int newWidth, int newHeight)
    {
        int oldWidth = Width;
        int oldHeight = Height;
        TileDefinition[] oldTiles = Tiles;

        Width = Mathf.Max(1, newWidth);
        Height = Mathf.Max(1, newHeight);
        Tiles = new TileDefinition[Width * Height];

        if (oldTiles == null || oldWidth <= 0)
        {
            return;
        }

        int copyWidth = Mathf.Min(Width, oldWidth);
        int copyHeight = Mathf.Min(Height, oldHeight);
        for (int y = 0; y < copyHeight; y++)
        {
            for (int x = 0; x < copyWidth; x++)
            {
                int oldIndex = (y * oldWidth) + x;
                if (oldIndex < oldTiles.Length)
                {
                    Tiles[(y * Width) + x] = oldTiles[oldIndex];
                }
            }
        }
    }
}
