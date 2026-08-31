using UnityEngine;

/// <summary>
/// The colour language for a top-down chunk read-out. Shared by the map editor
/// grid and the runtime contract board preview so the two never drift.
/// </summary>
public static class ChunkPreviewPalette
{
    public static readonly Color Void = new Color(0.12f, 0.12f, 0.13f, 1f);
    public static readonly Color Floor = new Color(0.72f, 0.68f, 0.58f, 1f);
    public static readonly Color CostlyFloor = new Color(0.25f, 0.48f, 0.82f, 1f);
    public static readonly Color Cover = new Color(0.45f, 0.52f, 0.28f, 1f);
    public static readonly Color Wall = new Color(0.28f, 0.28f, 0.3f, 1f);
    public static readonly Color Explosive = new Color(0.92f, 0.42f, 0.12f, 1f);
    public static readonly Color Spawn = new Color(1f, 0.85f, 0.2f, 1f);

    public static Color CellColor(ChunkDefinition chunk, int x, int y)
    {
        return CellColor(chunk != null ? chunk.GetTile(x, y) : null);
    }

    public static Color CellColor(TileDefinition tile)
    {
        if (tile == null || tile.floor == null)
        {
            return Void;
        }

        if (tile.obstacle != null && tile.obstacle.explosive)
        {
            return Explosive;
        }

        if (tile.obstacle != null && tile.obstacle.blocksVision)
        {
            return Wall;
        }

        if (tile.obstacle != null)
        {
            return Cover;
        }

        if (tile.floor.movementCost > 1)
        {
            return CostlyFloor;
        }

        return Floor;
    }
}
