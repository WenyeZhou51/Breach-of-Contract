using UnityEngine;

public class GridCoordinateSystem
{
    private readonly float tileWidth = 1f;
    private readonly float tileHeight = 0.5f;
    private readonly Vector3 tileCenterOffset = new Vector3(0, 0.5f, 0);

    public GridCoordinateSystem(float tileWidth, float tileHeight, Vector3 tileCenterOffset)
    {
        this.tileWidth = tileWidth;
        this.tileHeight = tileHeight;
        this.tileCenterOffset = tileCenterOffset;
    }

    public Vector3 GridToWorld(Vector3Int gridPos)
    {
        float worldX = (gridPos.x - gridPos.y) * tileWidth * 0.5f;

        float worldY = (gridPos.x + gridPos.y) * tileHeight * 0.5f;

        return new Vector3(worldX, worldY, 0f) + tileCenterOffset;
    }

    public Vector3Int WorldToGrid(Vector3 worldPos)
    {
        worldPos -= tileCenterOffset;

        float w = tileWidth / 2f;
        float h = tileHeight / 2f;

        float x = (worldPos.x / w + worldPos.y / h) / 2f;
        float y = (worldPos.y / h - worldPos.x / w) / 2f;

        return new Vector3Int(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
    }
}
