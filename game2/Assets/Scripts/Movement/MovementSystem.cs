using System;
using System.Collections.Generic;
using UnityEngine;

public class MovementSystem
{
    private readonly AstarPathFinder astarPathFinder;
    private readonly GridRegistry gridRegistry;
    private readonly PathCostCalculator movementCostCalculator;

    public event Action<Vector3Int, Vector3Int, Unit> OnUnitEnteredTile;

    public MovementSystem(AstarPathFinder astarPathFinder, GridRegistry gridRegistry)
    {
        this.astarPathFinder = astarPathFinder;
        this.gridRegistry = gridRegistry;

        movementCostCalculator = new PathCostCalculator(gridRegistry);
    }

    public void PlaceUnit(Vector3Int pos, Unit unit)
    {
        gridRegistry.SetOccupant(pos, unit);
        unit.SetGridPos(pos);
    }

    public void RemoveUnit(Unit unit)
    {
        gridRegistry.SetOccupant(unit.GridPos, null);
    }

    public MoveResult EvaluateMove(Unit mover, Vector3Int target)
    {
        List<Vector3Int> path = astarPathFinder.FindPath(mover.GridPos, target);

        if (path == null || path.Count == 0)
        {
            Debug.Log("No path found");
            return MoveResult.Fail();
        }

        float cost = movementCostCalculator.GetPathCost(path);

        return new MoveResult
        {
            Success = true,
            Path = path,
            Cost = cost,
            Mover = mover,
            Target = target
        };
    }

    public IReadOnlyList<Vector3Int> GetReachableTiles(Unit mover, float maxCost)
    {
        List<Vector3Int> reachable = new List<Vector3Int>();

        if (mover == null || maxCost <= 0f)
        {
            return reachable;
        }

        Dictionary<Vector3Int, float> bestCost = new Dictionary<Vector3Int, float>();
        Queue<Vector3Int> open = new Queue<Vector3Int>();

        bestCost[mover.GridPos] = 0f;
        open.Enqueue(mover.GridPos);

        while (open.Count > 0)
        {
            Vector3Int current = open.Dequeue();
            float currentCost = bestCost[current];

            foreach (Vector3Int neighbour in gridRegistry.GetNeighbours(current))
            {
                if (!gridRegistry.IsWalkable(neighbour))
                {
                    continue;
                }

                if (IsDiagonal(current, neighbour) && IsCornerBlocked(current, neighbour))
                {
                    continue;
                }

                float enterCost = gridRegistry.GetEnterCost(neighbour);
                float stepCost = (IsDiagonal(current, neighbour) ? 1.4f : 1f) * enterCost;
                float nextCost = currentCost + stepCost;

                if (nextCost > maxCost + 0.001f)
                {
                    continue;
                }

                if (bestCost.TryGetValue(neighbour, out float existing) && nextCost >= existing - 0.001f)
                {
                    continue;
                }

                bestCost[neighbour] = nextCost;
                open.Enqueue(neighbour);
            }
        }

        foreach (KeyValuePair<Vector3Int, float> entry in bestCost)
        {
            if (entry.Key != mover.GridPos)
            {
                reachable.Add(entry.Key);
            }
        }

        return reachable;
    }

    private static bool IsDiagonal(Vector3Int a, Vector3Int b)
    {
        return Mathf.Abs(a.x - b.x) == 1 && Mathf.Abs(a.y - b.y) == 1;
    }

    private bool IsCornerBlocked(Vector3Int current, Vector3Int neighbour)
    {
        Vector3Int direction = neighbour - current;
        Vector3Int side1 = new Vector3Int(current.x + direction.x, current.y, 0);
        Vector3Int side2 = new Vector3Int(current.x, current.y + direction.y, 0);

        return !gridRegistry.IsWalkable(side1) || !gridRegistry.IsWalkable(side2);
    }

    public void CommitStep(Unit mover, Vector3Int target)
    {
        // WORLD STATE UPDATE

        Vector3Int oldPos = mover.GridPos;

        gridRegistry.MoveOccupant(oldPos, target, mover);

        mover.SetGridPos(target); // update mover data

        OnUnitEnteredTile?.Invoke(oldPos, target, mover);
    }
}
