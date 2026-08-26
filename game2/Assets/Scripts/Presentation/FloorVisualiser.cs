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
            WorldPresentationFactory.CreateFloor(root, pos, gridCoordinateSystem, tileData.Floor, ExposedSides(pos));
        }
    }

    /// <summary>
    /// A tile only needs a side face where the neighbouring cell is void, so the
    /// map reads as one solid slab with cube faces around its edge.
    /// </summary>
    private int ExposedSides(Vector3Int pos)
    {
        int sides = 0;
        if (!HasFloor(pos + new Vector3Int(1, 0, 0)))
        {
            sides |= PresentationMaterials.TileSideEast;
        }

        if (!HasFloor(pos + new Vector3Int(-1, 0, 0)))
        {
            sides |= PresentationMaterials.TileSideWest;
        }

        if (!HasFloor(pos + new Vector3Int(0, 1, 0)))
        {
            sides |= PresentationMaterials.TileSideNorth;
        }

        if (!HasFloor(pos + new Vector3Int(0, -1, 0)))
        {
            sides |= PresentationMaterials.TileSideSouth;
        }

        return sides;
    }

    private bool HasFloor(Vector3Int pos)
    {
        return gridRegistry.TryGetTile(pos, out TileData tileData) && tileData.Floor != null;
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
