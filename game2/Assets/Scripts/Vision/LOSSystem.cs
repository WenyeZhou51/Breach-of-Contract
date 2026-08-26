using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class LOSSystem
{
    private GridRegistry gridData;
    private BresenhamLineTracer tracer;

    public LOSSystem(GridRegistry gridData, BresenhamLineTracer tracer)
    {
        this.gridData = gridData;
        this.tracer = tracer;
    }

    public bool HasLineOfSight(Vector3Int source, Vector3Int target)
    {
        List<Vector3Int> line = tracer.GetLine(source, target);

        for (int i = 1; i < line.Count - 1; i++)
        {
            Vector3Int current = line[i];
            Vector3Int previous = line[i - 1];

            if (IsBlocked(current))
            {
                return false;
            }

            bool isDiagonal = (current.x != previous.x) && (current.y != previous.y);

            if (isDiagonal)
            {
                int x1 = previous.x;
                int y1 = previous.y;

                int x2 = current.x;
                int y2 = current.y;

                bool side1Blocked = IsBlocked(new Vector3Int(x1, y2, 0));
                bool side2Blocked = IsBlocked(new Vector3Int(x2, y1, 0));

                if (side1Blocked && side2Blocked)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private bool IsBlocked(Vector3Int current)
    {
        return !gridData.IsTransparent(current);
    }
}
