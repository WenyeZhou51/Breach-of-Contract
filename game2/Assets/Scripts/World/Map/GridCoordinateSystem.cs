using UnityEngine;

public class GridCoordinateSystem
{
    private readonly float cellSize;
    private readonly float surfaceHeight;

    public float CellSize => cellSize;
    public float SurfaceHeight => surfaceHeight;

    public GridCoordinateSystem(float cellSize, float unusedLegacyHeight, Vector3 tileCenterOffset)
    {
        this.cellSize = Mathf.Max(0.01f, cellSize);
        surfaceHeight = tileCenterOffset.y;
    }

    public Vector3 GridToWorld(Vector3Int gridPos)
    {
        return new Vector3(gridPos.x * cellSize, surfaceHeight, gridPos.y * cellSize);
    }

    public Vector3Int WorldToGrid(Vector3 worldPos)
    {
        float x = worldPos.x / cellSize;
        float y = worldPos.z / cellSize;
        return new Vector3Int(Mathf.RoundToInt(x), Mathf.RoundToInt(y), 0);
    }

    public bool TryScreenToWorld(Camera camera, Vector3 screenPosition, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        if (camera == null)
        {
            return false;
        }

        Ray ray = camera.ScreenPointToRay(screenPosition);
        Plane ground = new Plane(Vector3.up, new Vector3(0f, surfaceHeight, 0f));
        if (!ground.Raycast(ray, out float enter))
        {
            return false;
        }

        worldPos = ray.GetPoint(enter);
        return true;
    }
}
