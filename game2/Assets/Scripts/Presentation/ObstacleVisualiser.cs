using Unity.VisualScripting;
using UnityEditor.SearchService;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.WSA;

public class ObstacleVisualiser: MonoBehaviour
{
    [SerializeField] private Tilemap obstacleTilemap;

    private GridRegistry gridRegistry;
    private VisionRegistry visionRegistry;

    public void Initialise(GridRegistry gridRegistry, VisionRegistry visionRegistry)
    {
        this.gridRegistry = gridRegistry;
        this.visionRegistry = visionRegistry;
    }

    public void Refresh(Team team)
    {
        obstacleTilemap.ClearAllTiles();

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            Vector3Int pos = kvp.Key;
            TileData data = kvp.Value;

            if (visionRegistry.IsVisible(team, pos))
            {
                RenderTile(pos, data);
            }
        }
    }

    public void RenderTile(Vector3Int pos, TileData tileData)
    {
        if (tileData.Obstacle != null)
        {
            obstacleTilemap.SetTile(pos, tileData.Obstacle.definition.tile);
        }
    }

    public void Clear()
    {
        obstacleTilemap.ClearAllTiles();
    }
}
