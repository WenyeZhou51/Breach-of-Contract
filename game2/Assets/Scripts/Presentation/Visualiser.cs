using UnityEngine;

public class Visualiser: MonoBehaviour
{
    [SerializeField] private FogOfWarVisualiser fogOfWarVisualiser;
    [SerializeField] private ObstacleVisualiser obstacleVisualiser;
    [SerializeField] private FloorVisualiser floorVisualiser;
    [SerializeField] private RememberedObstacleVisualiser rememberedObstacleVisualiser;
    [SerializeField] private UnitVisualiser unitVisualiser;
    [SerializeField] private Team team;

    private GridRegistry gridRegistry;
    private GridCoordinateSystem gridCoordinateSystem;

    public void Initialise(
        GridRegistry gridRegistry,
        VisionRegistry visionRegistry,
        MemoryRegistry memoryRegistry,
        UnitRegistry unitRegistry,
        UnitViewRegistry unitViewRegistry,
        ChunkManager chunkManager,
        GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridRegistry = gridRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;

        fogOfWarVisualiser.Initialise(gridRegistry, visionRegistry, chunkManager);
        obstacleVisualiser.Initialise(gridRegistry, visionRegistry);
        floorVisualiser.Initialise(gridRegistry);
        rememberedObstacleVisualiser.Initialise(gridRegistry, memoryRegistry);
        unitVisualiser.Initialise(unitRegistry, unitViewRegistry, visionRegistry);
    }

    public void HandleChunkLoad()
    {
        RefreshFloor();
        RefreshVision(team);
        FocusCameraOnMap();
    }

    public void HandleChunkUnload()
    {
        RefreshFloor();
        RefreshVision(team);
    }

    public void HandlePlayerVisionUpdate()
    {
        RefreshVision(team);
    }

    public void RefreshVision(Team team)
    {
        RefreshFog(team);
        RefreshObstacles(team);
        RefreshRememberedObstacles(team);
        RefreshUnits(team);
    }

    public void RefreshFog(Team team)
    {
        fogOfWarVisualiser.Refresh(team);
    }

    public void RefreshObstacles(Team team)
    {
        obstacleVisualiser.Refresh(team);
    }

    public void RefreshFloor()
    {
        floorVisualiser.Refresh();
    }

    public void RefreshRememberedObstacles(Team team)
    {
        rememberedObstacleVisualiser.Refresh(team);
    }

    public void RefreshUnits(Team team)
    {
        unitVisualiser.Refresh(team);
    }

    private void FocusCameraOnMap()
    {
        if (gridRegistry == null || gridCoordinateSystem == null)
        {
            return;
        }

        Vector3 sum = Vector3.zero;
        int count = 0;

        foreach (Vector3Int pos in gridRegistry.GetAllTilePositions())
        {
            sum += gridCoordinateSystem.GridToWorld(pos);
            count++;
        }

        if (count == 0)
        {
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        Vector3 center = sum / count;
        Vector3 cameraPos = camera.transform.position;
        camera.transform.position = new Vector3(center.x, center.y, cameraPos.z);
    }
}
