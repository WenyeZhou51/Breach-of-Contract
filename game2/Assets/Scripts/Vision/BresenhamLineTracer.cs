using System.Collections.Generic;
using UnityEngine;

public class BresenhamLineTracer
{
    public List<Vector3Int> GetLine(Vector3Int start, Vector3Int end)
    {
        List<Vector3Int> line = new List<Vector3Int>();

        int dx = Mathf.Abs(end.x - start.x);
        int dy = Mathf.Abs(end.y - start.y);

        int sx = (start.x < end.x) ? 1 : -1;
        int sy = (start.y < end.y) ? 1 : -1;

        int err = dx - dy;

        int x = start.x;
        int y = start.y;

        while (true)
        {
            line.Add(new Vector3Int(x, y, 0));

            if (x == end.x && y == end.y)
                break;

            int e2 = 2 * err;

            if (e2 > -dy)
            {
                err -= dy;
                x += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                y += sy;
            }
        }
        return line;
    }
}
