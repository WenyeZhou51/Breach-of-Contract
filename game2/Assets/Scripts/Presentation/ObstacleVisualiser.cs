using System.Collections.Generic;
using UnityEngine;

public class ObstacleVisualiser : MonoBehaviour
{
    private GridRegistry gridRegistry;
    private VisionRegistry visionRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private Transform root;
    private readonly List<GameObject> occluders = new List<GameObject>();

    /// <summary>Spawned vision-blocking obstacles (walls) that can hide units from the camera.</summary>
    public IReadOnlyList<GameObject> Occluders => occluders;

    public void Initialise(
        GridRegistry gridRegistry,
        VisionRegistry visionRegistry,
        GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridRegistry = gridRegistry;
        this.visionRegistry = visionRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsureRoot();
    }

    public void Refresh(Team team)
    {
        EnsureRoot();
        Clear();

        if (gridRegistry == null || gridCoordinateSystem == null)
        {
            return;
        }

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            Vector3Int pos = kvp.Key;
            if (visionRegistry == null || visionRegistry.IsVisible(team, pos))
            {
                RenderTile(pos, kvp.Value);
            }
        }
    }

    public void RenderTile(Vector3Int pos, TileData tileData)
    {
        if (tileData.Obstacle != null && tileData.Obstacle.definition != null)
        {
            GameObject instance = WorldPresentationFactory.CreateObstacle(root, pos, gridCoordinateSystem, tileData.Obstacle.definition);
            if (tileData.Obstacle.definition.blocksVision)
            {
                occluders.Add(instance);
            }
        }
    }

    public void Clear()
    {
        EnsureRoot();
        occluders.Clear();
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Destroy(root.GetChild(i).gameObject);
        }
    }

    private void EnsureRoot()
    {
        if (root != null)
        {
            return;
        }

        GameObject rootObject = new GameObject("ObstacleRoot");
        rootObject.transform.SetParent(transform, false);
        root = rootObject.transform;
    }
}
