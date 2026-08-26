using System.Collections.Generic;
using UnityEngine;

public class PathCostCalculator
{
    private readonly GridRegistry gridRegistry;

    public PathCostCalculator(GridRegistry gridRegistry)
    {
        this.gridRegistry = gridRegistry;
    }

    public float GetPathCost(List<Vector3Int> path)
    {
        float cost = 0f;

        for (int i = 1; i < path.Count; i++)
        {
            Vector3Int previous = path[i - 1];
            Vector3Int current = path[i];

            int dx = Mathf.Abs(current.x - previous.x);
            int dy = Mathf.Abs(current.y - previous.y);
            bool diagonal = dx == 1 && dy == 1;
            float enterCost = gridRegistry.GetEnterCost(current);

            cost += (diagonal ? 1.4f : 1f) * enterCost;
        }

        return cost;
    }
}
