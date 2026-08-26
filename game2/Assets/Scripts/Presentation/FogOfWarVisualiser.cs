using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.WSA;

public class FogOfWarVisualiser: MonoBehaviour
{
    [SerializeField] private Tilemap fogTilemap;
    [SerializeField] private TileBase hiddenFogTile;
    [SerializeField] private TileBase exploredFogTile;

    private GridRegistry gridRegistry;
    private VisionRegistry visionRegistry;

    public void Initialise(GridRegistry gridRegistry, VisionRegistry visionRegistry, ChunkManager chunkManager)
    {
        this.gridRegistry = gridRegistry;
        this.visionRegistry = visionRegistry;

        chunkManager.OnChunkUnload += ClearChunk;
    }

    public void Refresh(Team team)
    {
        foreach (Vector3Int tile in gridRegistry.GetAllTilePositions())
        {
            if (visionRegistry.IsVisible(team, tile))
            {
                fogTilemap.SetTile(tile, null);
            }
            else if (visionRegistry.IsExplored(team, tile))
            {
                fogTilemap.SetTile(tile, exploredFogTile);
            }
            else
            {
                fogTilemap.SetTile(tile, hiddenFogTile);
            }
        }
    }

    public void ClearChunk(ChunkNode chunkNode)
    {
        for (int x = 0; x < chunkNode.Instance.Definition.Width; x++)
        {
            for (int y = 0; y < chunkNode.Instance.Definition.Height; y++)
            {
                Vector3Int worldPos = chunkNode.Instance.Origin + new Vector3Int(x, y, 0);

                fogTilemap.SetTile(worldPos, null);
            }
        }
    }
}
