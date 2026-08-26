using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "FloorDefinition", menuName = "Map/FloorDefinition")]
public class FloorDefinition : ScriptableObject
{
    public TileBase tile;
    public int movementCost = 1;
}
