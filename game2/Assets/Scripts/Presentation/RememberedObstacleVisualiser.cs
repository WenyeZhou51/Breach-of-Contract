using UnityEngine;

public class RememberedObstacleVisualiser : MonoBehaviour
{
    private GridRegistry gridRegistry;
    private MemoryRegistry memoryRegistry;
    private VisionRegistry visionRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private Transform root;

    public void Initialise(
        GridRegistry gridRegistry,
        MemoryRegistry memoryRegistry,
        VisionRegistry visionRegistry,
        GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridRegistry = gridRegistry;
        this.memoryRegistry = memoryRegistry;
        this.visionRegistry = visionRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsureRoot();
    }

    public void Refresh(Team team)
    {
        EnsureRoot();
        Clear();

        if (gridRegistry == null || memoryRegistry == null || gridCoordinateSystem == null)
        {
            return;
        }

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            Vector3Int pos = kvp.Key;
            TileData data = kvp.Value;
            if (data.Obstacle == null || data.Obstacle.definition == null)
            {
                continue;
            }

            if (visionRegistry != null && visionRegistry.IsVisible(team, pos))
            {
                continue;
            }

            if (memoryRegistry.HasSeen(team, pos))
            {
                WorldPresentationFactory.CreateGhostObstacle(root, pos, gridCoordinateSystem, data.Obstacle.definition);
            }
        }
    }

    private void Clear()
    {
        EnsureRoot();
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

        GameObject rootObject = new GameObject("RememberedObstacleRoot");
        rootObject.transform.SetParent(transform, false);
        root = rootObject.transform;
    }
}
