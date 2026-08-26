using UnityEngine;

[System.Serializable]
public class TileDefinition
{
    public FloorDefinition floor;
    public ObstacleDefinition obstacle;
    public int explosionDamage;
    public int explosionRadius;
}
