using UnityEngine;

public class FloorVisualiser : MonoBehaviour
{
    private GridRegistry gridRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private Transform root;

    public void Initialise(GridRegistry gridRegistry, GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridRegistry = gridRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsureRoot();
    }

    public void Refresh()
    {
        EnsureRoot();
        Clear();

        if (gridRegistry == null || gridCoordinateSystem == null)
        {
            return;
        }

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            RenderTile(kvp.Key, kvp.Value);
        }
    }

    public void RenderTile(Vector3Int pos, TileData tileData)
    {
        if (tileData.Floor != null)
        {
            WorldPresentationFactory.CreateFloor(root, pos, gridCoordinateSystem, tileData.Floor);
        }
    }

    public void Clear()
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

        GameObject rootObject = new GameObject("FloorRoot");
        rootObject.transform.SetParent(transform, false);
        root = rootObject.transform;
    }
}
