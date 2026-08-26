using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class AttackTargetVisualiser : MonoBehaviour
{
    private Tilemap reachTilemap;
    private Tilemap targetTilemap;
    private TileBase yellowBorderTile;
    private TileBase redTile;

    public void Initialise(PreviewVisualiser previewVisualiser)
    {
        reachTilemap = previewVisualiser.CreateOverlayTilemap("AttackReachTilemap", 1);
        targetTilemap = previewVisualiser.CreateOverlayTilemap("AttackTargetTilemap", 2);
        yellowBorderTile = previewVisualiser.CreateTileOutlineTile(new Color(1f, 0.88f, 0.1f, 1f));
        redTile = previewVisualiser.CreateTintedTile(new Color(0.86f, 0.12f, 0.1f, 0.88f));
    }

    public void Show(IReadOnlyList<Vector3Int> reachTiles, IReadOnlyList<Vector3Int> targetTiles)
    {
        Clear();

        if (reachTilemap != null && yellowBorderTile != null && reachTiles != null)
        {
            foreach (Vector3Int tile in reachTiles)
            {
                reachTilemap.SetTile(tile, yellowBorderTile);
            }
        }

        if (targetTilemap != null && redTile != null && targetTiles != null)
        {
            foreach (Vector3Int tile in targetTiles)
            {
                targetTilemap.SetTile(tile, redTile);
            }
        }
    }

    public void Clear()
    {
        if (reachTilemap != null)
        {
            reachTilemap.ClearAllTiles();
        }

        if (targetTilemap != null)
        {
            targetTilemap.ClearAllTiles();
        }
    }
}
