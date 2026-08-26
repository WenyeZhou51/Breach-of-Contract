using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MapBuilder
{
    private GridRegistry gridRegistry;

    public MapBuilder(GridRegistry gridRegistry)
    {
        this.gridRegistry = gridRegistry;
    }

    public void BuildChunk(ChunkNode node)
    {
        for (int x = 0; x < node.Instance.Definition.Width; x++)
        {
            for (int y = 0; y < node.Instance.Definition.Height; y++)
            {
                TileDefinition tileDef = node.Instance.Definition.GetTile(x, y);
                if (tileDef == null || tileDef.floor == null)
                {
                    continue;
                }

                TileData tileData = CreateTileData(tileDef, node);

                Vector3Int origin = new(
                    node.GridPosition.x * node.Instance.Definition.Width, 
                    node.GridPosition.y * node.Instance.Definition.Height, 
                    0);
                Vector3Int worldPos = origin + new Vector3Int(x, y, 0);

                gridRegistry.SetTile(worldPos, tileData);
            }
        }
    }

    public void DestroyChunk(ChunkNode node)
    {
        for (int x = 0; x < node.Instance.Definition.Width; x++)
        {
            for (int y = 0; y < node.Instance.Definition.Height; y++)
            {
                Vector3Int origin = new(
                    node.GridPosition.x * node.Instance.Definition.Width,
                    node.GridPosition.y * node.Instance.Definition.Height,
                    0);
                Vector3Int worldPos = origin + new Vector3Int(x, y, 0);

                gridRegistry.RemoveTile(worldPos);
            }
        }
    }

    private TileData CreateTileData(TileDefinition tileDef, ChunkNode parentChunk)
    {
        TileData tileData = new TileData();

        tileData.ParentChunk = parentChunk;
        tileData.Occupant = null;
        tileData.Floor = tileDef.floor;

        if (tileDef.obstacle != null)
        {
            tileData.Obstacle = new ObstacleInstance
            {
                definition = tileDef.obstacle,
                currentHP = Mathf.Max(0, tileDef.obstacle.maxHP),
                explosionDamage = tileDef.explosionDamage > 0
                    ? tileDef.explosionDamage
                    : tileDef.obstacle.explosionDamage,
                explosionRadius = tileDef.explosionDamage > 0 || tileDef.explosionRadius > 0
                    ? tileDef.explosionRadius
                    : tileDef.obstacle.explosionRadius
            };
        }

        return tileData;
    }
}
