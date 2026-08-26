using UnityEngine;
using UnityEngine.Tilemaps;

public class RememberedObstacleVisualiser : MonoBehaviour
{
    [SerializeField] private Tilemap rememberedObstacleTilemap;

    private GridRegistry gridRegistry;
    private MemoryRegistry memoryRegistry;

    public void Initialise(GridRegistry gridRegistry, MemoryRegistry memoryRegistry)
    {
        this.gridRegistry = gridRegistry;
        this.memoryRegistry = memoryRegistry;
    }

    public void Refresh(Team team)
    {
        rememberedObstacleTilemap.ClearAllTiles();

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            Vector3Int pos = kvp.Key;
            TileData data = kvp.Value;

            if (memoryRegistry.HasSeen(team, pos))
            {
                RenderTile(pos, data);
            }
        }
    }

    public void RenderTile(Vector3Int pos, TileData tileData)
    {
        if (tileData.Obstacle != null)
        {
            rememberedObstacleTilemap.SetTile(pos, tileData.Obstacle.definition.tile);
        }
    }
}
