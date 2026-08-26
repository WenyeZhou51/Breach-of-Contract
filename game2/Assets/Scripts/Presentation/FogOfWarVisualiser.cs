using UnityEngine;

public class FogOfWarVisualiser : MonoBehaviour
{
    private GridRegistry gridRegistry;
    private VisionRegistry visionRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private Transform root;

    public void Initialise(
        GridRegistry gridRegistry,
        VisionRegistry visionRegistry,
        ChunkManager chunkManager,
        GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridRegistry = gridRegistry;
        this.visionRegistry = visionRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        EnsureRoot();

        chunkManager.OnChunkUnload += ClearChunk;
    }

    public void Refresh(Team team)
    {
        EnsureRoot();
        Clear();

        if (gridRegistry == null || visionRegistry == null || gridCoordinateSystem == null)
        {
            return;
        }

        foreach (Vector3Int tile in gridRegistry.GetAllTilePositions())
        {
            if (visionRegistry.IsVisible(team, tile))
            {
                continue;
            }

            WorldPresentationFactory.CreateFog(
                root,
                tile,
                gridCoordinateSystem,
                visionRegistry.IsExplored(team, tile));
        }
    }

    public void ClearChunk(ChunkNode chunkNode)
    {
        Clear();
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

        GameObject rootObject = new GameObject("FogRoot");
        rootObject.transform.SetParent(transform, false);
        root = rootObject.transform;
    }
}
