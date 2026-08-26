using UnityEngine;

public class Visualiser : MonoBehaviour
{
    [SerializeField] private FogOfWarVisualiser fogOfWarVisualiser;
    [SerializeField] private ObstacleVisualiser obstacleVisualiser;
    [SerializeField] private FloorVisualiser floorVisualiser;
    [SerializeField] private RememberedObstacleVisualiser rememberedObstacleVisualiser;
    [SerializeField] private UnitVisualiser unitVisualiser;
    [SerializeField] private Team team;

    private GridRegistry gridRegistry;
    private GridCoordinateSystem gridCoordinateSystem;
    private CameraManager cameraManager;

    public ObstacleVisualiser ObstacleVisualiser => obstacleVisualiser;

    public void Initialise(
        GridRegistry gridRegistry,
        VisionRegistry visionRegistry,
        MemoryRegistry memoryRegistry,
        UnitRegistry unitRegistry,
        UnitViewRegistry unitViewRegistry,
        ChunkManager chunkManager,
        GridCoordinateSystem gridCoordinateSystem,
        CameraManager cameraManager)
    {
        this.gridRegistry = gridRegistry;
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.cameraManager = cameraManager;

        fogOfWarVisualiser.Initialise(gridRegistry, visionRegistry, chunkManager, gridCoordinateSystem);
        obstacleVisualiser.Initialise(gridRegistry, visionRegistry, gridCoordinateSystem);
        floorVisualiser.Initialise(gridRegistry, gridCoordinateSystem);
        rememberedObstacleVisualiser.Initialise(gridRegistry, memoryRegistry, visionRegistry, gridCoordinateSystem);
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

        Vector3 center = sum / count;
        if (cameraManager != null)
        {
            cameraManager.FocusOn(center);
            return;
        }

        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.transform.GetComponent<CameraManager>()?.FocusOn(center);
        }
    }
}
