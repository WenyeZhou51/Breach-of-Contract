using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class MovementRangeVisualiser : MonoBehaviour
{
    private Tilemap rangeTilemap;
    private TileBase rangeTile;

    public void Initialise(PreviewVisualiser previewVisualiser)
    {
        rangeTilemap = previewVisualiser.CreateOverlayTilemap("MovementRangeTilemap", 0);
        rangeTile = previewVisualiser.CreateTintedTile(new Color(0.86f, 0.72f, 0.22f, 0.42f));
    }

    public void Show(IReadOnlyList<Vector3Int> tiles)
    {
        Clear();

        if (rangeTilemap == null || rangeTile == null || tiles == null)
        {
            return;
        }

        foreach (Vector3Int tile in tiles)
        {
            rangeTilemap.SetTile(tile, rangeTile);
        }
    }

    public void Clear()
    {
        if (rangeTilemap != null)
        {
            rangeTilemap.ClearAllTiles();
        }
    }
}
