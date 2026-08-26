using UnityEngine;

public static class WorldPresentationFactory
{
    private const float FloorThickness = 0.05f;

    public static GameObject CreateFloor(Transform parent, Vector3Int gridPos, GridCoordinateSystem grid, FloorDefinition floor)
    {
        bool water = floor != null && floor.movementCost > 1;
        bool checker = ((gridPos.x + gridPos.y) & 1) == 0;
        Color tint = water
            ? (checker ? new Color(0.70f, 0.84f, 0.96f, 1f) : new Color(0.62f, 0.78f, 0.92f, 1f))
            : (checker ? Color.white : new Color(0.94f, 0.94f, 0.94f, 1f));

        GameObject tile = new GameObject(water ? "WaterTile" : "FloorTile");
        tile.transform.SetParent(parent, false);
        tile.transform.position = grid.GridToWorld(gridPos) + Vector3.up * (FloorThickness * 0.5f);
        tile.transform.localScale = new Vector3(grid.CellSize, 1f, grid.CellSize);

        MeshFilter filter = tile.AddComponent<MeshFilter>();
        filter.sharedMesh = PresentationMaterials.WorldQuad();
        MeshRenderer renderer = tile.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = PresentationMaterials.SharedFloor();

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        PresentationMaterials.ApplyBlock(renderer, block, tint, PresentationMaterials.TileTexture());
        return tile;
    }

    public static GameObject CreateObstacle(Transform parent, Vector3Int gridPos, GridCoordinateSystem grid, ObstacleDefinition obstacle)
    {
        Vector3 origin = grid.GridToWorld(gridPos);
        float cell = grid.CellSize;

        if (obstacle != null && obstacle.explosive)
        {
            return CreateBarrel(parent, origin, cell);
        }

        if (obstacle != null && obstacle.blocksVision)
        {
            return CreateBox(parent, origin, cell * 0.86f, 1.7f, new Color(0.22f, 0.22f, 0.22f, 1f), "Wall");
        }

        return CreateBox(parent, origin, cell * 0.7f, 0.48f, new Color(0.55f, 0.55f, 0.55f, 1f), "Cover");
    }

    public static GameObject CreateFog(Transform parent, Vector3Int gridPos, GridCoordinateSystem grid, bool explored)
    {
        GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tile.name = explored ? "ExploredFog" : "HiddenFog";
        tile.transform.SetParent(parent, false);
        tile.transform.position = grid.GridToWorld(gridPos) + Vector3.up * 0.9f;
        tile.transform.localScale = new Vector3(grid.CellSize * 1.02f, 1.9f, grid.CellSize * 1.02f);
        Object.Destroy(tile.GetComponent<Collider>());
        Color color = explored
            ? new Color(0.05f, 0.06f, 0.08f, 0.28f)
            : new Color(0.02f, 0.02f, 0.03f, 0.72f);
        MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.material = PresentationMaterials.CreateUnlit(color, true);
        return tile;
    }

    public static GameObject CreateGhostObstacle(Transform parent, Vector3Int gridPos, GridCoordinateSystem grid, ObstacleDefinition obstacle)
    {
        GameObject instance = CreateObstacle(parent, gridPos, grid, obstacle);
        instance.name = "RememberedObstacle";
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        Color ghost = new Color(0.45f, 0.45f, 0.48f, 0.35f);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderers[i].material = PresentationMaterials.CreateUnlit(ghost, true);
        }

        return instance;
    }

    private static GameObject CreateBarrel(Transform parent, Vector3 origin, float cell)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Barrel";
        barrel.transform.SetParent(parent, false);
        barrel.transform.position = origin + Vector3.up * 0.42f;
        barrel.transform.localScale = new Vector3(cell * 0.34f, 0.42f, cell * 0.34f);
        Object.Destroy(barrel.GetComponent<Collider>());
        ApplyColor(barrel, new Color(0.78f, 0.22f, 0.1f, 1f));

        GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        band.name = "Band";
        band.transform.SetParent(barrel.transform, false);
        band.transform.localPosition = Vector3.zero;
        band.transform.localScale = new Vector3(1.06f, 0.12f, 1.06f);
        Object.Destroy(band.GetComponent<Collider>());
        ApplyColor(band, new Color(0.08f, 0.08f, 0.08f, 1f));
        return barrel;
    }

    private static GameObject CreateBox(Transform parent, Vector3 origin, float width, float height, Color color, string objectName)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = objectName;
        box.transform.SetParent(parent, false);
        box.transform.position = origin + Vector3.up * (height * 0.5f);
        box.transform.localScale = new Vector3(width, height, width);
        Object.Destroy(box.GetComponent<Collider>());
        ApplyColor(box, color);
        return box;
    }

    private static void ApplyColor(GameObject instance, Color color)
    {
        MeshRenderer renderer = instance.GetComponent<MeshRenderer>();
        renderer.material = PresentationMaterials.CreateUnlit(color);
    }
}
