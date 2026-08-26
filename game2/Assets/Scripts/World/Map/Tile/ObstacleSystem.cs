using System;
using UnityEngine;

public class ObstacleSystem
{
    private readonly GridRegistry gridRegistry;

    public event Action<Vector3Int> OnObstacleChanged;

    public ObstacleSystem(GridRegistry gridRegistry)
    {
        this.gridRegistry = gridRegistry;
    }

    public bool HasCover(Vector3Int pos)
    {
        return TryGetCoverObstacle(pos, out _);
    }

    public bool DestroyCover(Vector3Int pos)
    {
        if (!TryGetCoverObstacle(pos, out TileData tile))
        {
            return false;
        }

        tile.Obstacle = null;
        OnObstacleChanged?.Invoke(pos);
        return true;
    }

    public bool DestroyObstacle(Vector3Int pos)
    {
        if (!gridRegistry.TryGetTile(pos, out TileData tile) || tile.Obstacle == null)
        {
            return false;
        }

        tile.Obstacle = null;
        OnObstacleChanged?.Invoke(pos);
        return true;
    }

    public bool IsExplosive(Vector3Int pos)
    {
        return TryGetExplosive(pos, out _);
    }

    public bool TryGetExplosive(Vector3Int pos, out ObstacleInstance obstacle)
    {
        obstacle = null;
        if (!gridRegistry.TryGetTile(pos, out TileData tile) || tile.Obstacle == null)
        {
            return false;
        }

        if (!tile.Obstacle.IsExplosive)
        {
            return false;
        }

        obstacle = tile.Obstacle;
        return true;
    }

    private bool TryGetCoverObstacle(Vector3Int pos, out TileData tile)
    {
        if (!gridRegistry.TryGetTile(pos, out tile) || tile.Obstacle == null)
        {
            return false;
        }

        ObstacleDefinition definition = tile.Obstacle.definition;
        return definition != null && definition.cover.HasCover && !definition.blocksVision;
    }
}
