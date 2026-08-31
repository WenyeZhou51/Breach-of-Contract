using System.Collections.Generic;
using UnityEngine;

public class GridRegistry
{
    private readonly Dictionary<Vector3Int, TileData> tiles;

    public GridRegistry()
    {
        tiles = new Dictionary<Vector3Int, TileData>();
    }

    public void SetTile(Vector3Int pos, TileData tileData)
    {
        tiles[pos] = tileData;
    }

    public void RemoveTile(Vector3Int pos)
    {
        tiles.Remove(pos);
    }

    public bool IsValidTile(Vector3Int pos)
    {
        return tiles.ContainsKey(pos);
    }

    public bool TryGetTile(Vector3Int pos, out TileData tile)
    {
        return tiles.TryGetValue(pos, out tile);
    }

    public IEnumerable<Vector3Int> GetAllTilePositions()
    {
        return tiles.Keys;
    }

    public IEnumerable<KeyValuePair<Vector3Int, TileData>> GetAllTiles()
    {
        return tiles;
    }

    public GameEntity GetOccupant(Vector3Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData))
        {
            return null;
        }
        return tileData.Occupant;
    }

    public void SetOccupant(Vector3Int pos, GameEntity occupant)
    {
        if (tiles.TryGetValue(pos, out TileData tileData))
        {
            tileData.Occupant = occupant;
            tiles[pos] = tileData;
        }
    }

    public void MoveOccupant(Vector3Int oldPos, Vector3Int newPos, GameEntity occupant)
    {
        // Remove from old position
        if (tiles.TryGetValue(oldPos, out TileData oldTile))
        {
            if (oldTile.Occupant == occupant)
            {
                oldTile.Occupant = null;
                tiles[oldPos] = oldTile;
            }
        }

        // Add to new position
        if (tiles.TryGetValue(newPos, out TileData newTile))
        {
            newTile.Occupant = occupant;
            tiles[newPos] = newTile;
        }
    }

    public int GetEnterCost(Vector3Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData) || tileData.Floor == null)
        {
            return 1;
        }

        return Mathf.Max(1, tileData.Floor.movementCost);
    }

    public bool IsWalkable(Vector3Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData))
        {
            return false;
        }
        return !tileData.BlocksMovement;
    }

    public bool CanLand(Vector3Int pos, GameEntity mover)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData))
        {
            return false;
        }

        if (tileData.Obstacle != null &&
            tileData.Obstacle.definition != null &&
            tileData.Obstacle.definition.blocksMovement)
        {
            return false;
        }

        return tileData.Occupant == null || tileData.Occupant == mover;
    }

    public bool TryGetBounds(out Vector3Int min, out Vector3Int max)
    {
        min = Vector3Int.zero;
        max = Vector3Int.zero;
        bool any = false;

        foreach (Vector3Int pos in tiles.Keys)
        {
            if (!any)
            {
                min = pos;
                max = pos;
                any = true;
                continue;
            }

            min = Vector3Int.Min(min, pos);
            max = Vector3Int.Max(max, pos);
        }

        return any;
    }

    public bool IsInExpandedBounds(Vector3Int pos, int expand)
    {
        if (!TryGetBounds(out Vector3Int min, out Vector3Int max))
        {
            return false;
        }

        int pad = Mathf.Max(0, expand);
        return pos.x >= min.x - pad &&
               pos.x <= max.x + pad &&
               pos.y >= min.y - pad &&
               pos.y <= max.y + pad;
    }

    public bool IsTransparent(Vector3Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData))
        {
            return false;
        }
        return !tileData.BlocksVision;
    }

    public CoverData GetCoverData(Vector3Int pos)
    {
        if (!tiles.TryGetValue(pos, out TileData tileData))
        {
            return CoverData.None;
        }
        return tileData.Cover;
    }

    public List<Vector3Int> GetNeighbours(Vector3Int pos)
    {
        List<Vector3Int> neighbours = new List<Vector3Int>
        {
            pos + new Vector3Int(0, 1, 0),
            pos + new Vector3Int(0, -1, 0),
            pos + new Vector3Int(-1, 0, 0),
            pos + new Vector3Int( 1, 0, 0),

            pos + new Vector3Int(1, 1, 0),
            pos + new Vector3Int(1, -1, 0),
            pos + new Vector3Int(-1, 1, 0),
            pos + new Vector3Int(-1, -1, 0),
        };

        return neighbours;
    }
}
