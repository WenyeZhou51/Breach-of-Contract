using UnityEngine;

public class TileData
{
    public ChunkNode ParentChunk;

    public GameEntity Occupant = null;

    public FloorDefinition Floor;

    public ObstacleInstance Obstacle;

    public CoverData Cover
    {
        get
        {
            if (Obstacle == null)
            {
                return CoverData.None;
            }

            return Obstacle.definition.cover;
        }
    }

    public bool BlocksMovement
    {
        get
        {
            if (Obstacle != null && Obstacle.definition.blocksMovement)
            {
                return true;
            }

            if (Occupant != null)
            {
                return true;
            }

            return false;
        }
    }

    public bool BlocksVision
    {
        get
        {
            if (Obstacle != null && Obstacle.definition.blocksVision)
            {
                return true;
            }

            return false;
        }
    }
}
