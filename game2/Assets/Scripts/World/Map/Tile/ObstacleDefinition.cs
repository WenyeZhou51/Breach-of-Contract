using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "ObstacleDefinition", menuName = "Map/ObstacleDefinition")]
public class ObstacleDefinition : ScriptableObject
{
    public TileBase tile;

    public bool blocksMovement;
    public bool blocksVision;
    public CoverData cover;

    public int maxHP;
    public bool destructible;

    public bool explosive;
    public int explosionDamage = 4;
    public int explosionRadius = 1;
}
