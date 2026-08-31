using System;
using System.Collections.Generic;
using UnityEngine;

public class MovementSystem
{
    private readonly AstarPathFinder astarPathFinder;
    private readonly GridRegistry gridRegistry;
    private readonly PathCostCalculator movementCostCalculator;
    private readonly AugmentationSystem augmentationSystem;

    public event Action<Vector3Int, Vector3Int, Unit> OnUnitEnteredTile;
    public event Action<Unit, Vector3Int, Vector3Int> OnUnitDisplaced;
    public event Action<Unit, Vector3Int, Unit, Vector3Int> UnitsSwapped;

    public MovementSystem(
        AstarPathFinder astarPathFinder,
        GridRegistry gridRegistry,
        AugmentationSystem augmentationSystem)
    {
        this.astarPathFinder = astarPathFinder;
        this.gridRegistry = gridRegistry;
        this.augmentationSystem = augmentationSystem;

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
        bool flying = HasFlight(mover);
        List<Vector3Int> path = astarPathFinder.FindPath(
            mover.GridPos,
            target,
            mover,
            flying,
            FlyExpand(mover));

        if (path == null || path.Count == 0)
        {
            return MoveResult.Fail();
        }

        if (flying && !gridRegistry.CanLand(target, mover))
        {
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

        bool flying = HasFlight(mover);
        int flyExpand = FlyExpand(mover);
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
                if (flying)
                {
                    if (!gridRegistry.IsInExpandedBounds(neighbour, flyExpand))
                    {
                        continue;
                    }
                }
                else if (!gridRegistry.IsWalkable(neighbour))
                {
                    continue;
                }

                if (!flying && IsDiagonal(current, neighbour) && IsCornerBlocked(current, neighbour))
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
            if (entry.Key == mover.GridPos)
            {
                continue;
            }

            if (flying && !gridRegistry.CanLand(entry.Key, mover))
            {
                continue;
            }

            reachable.Add(entry.Key);
        }

        return reachable;
    }

    private bool HasFlight(Unit mover)
    {
        return mover != null && augmentationSystem != null && augmentationSystem.HasFlight(mover);
    }

    private static int FlyExpand(Unit mover)
    {
        return mover != null ? Mathf.Max(1, mover.MovementRange) : 1;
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

    public bool TryResolveCharge(Unit charger, Vector3Int targetTile, int maxRange, out ChargeResult result)
    {
        result = new ChargeResult
        {
            Success = false,
            Charger = charger,
            Origin = charger != null ? charger.GridPos : Vector3Int.zero,
            Landing = charger != null ? charger.GridPos : Vector3Int.zero,
            TargetPos = targetTile,
            Path = new List<Vector3Int>()
        };

        if (charger == null || targetTile == charger.GridPos || maxRange < 1)
        {
            return false;
        }

        if (!IsOctantAligned(charger.GridPos, targetTile))
        {
            return false;
        }

        int distance = Mathf.Max(
            Mathf.Abs(targetTile.x - charger.GridPos.x),
            Mathf.Abs(targetTile.y - charger.GridPos.y));
        if (distance < 1 || distance > maxRange)
        {
            return false;
        }

        Vector3Int direction = new Vector3Int(
            Sign(targetTile.x - charger.GridPos.x),
            Sign(targetTile.y - charger.GridPos.y),
            0);
        Vector3Int landing = distance == 1 ? charger.GridPos : targetTile - direction;

        Vector3Int current = charger.GridPos;
        for (int i = 1; i < distance; i++)
        {
            current += direction;
            if (!gridRegistry.IsWalkable(current))
            {
                return false;
            }

            GameEntity occupant = gridRegistry.GetOccupant(current);
            if (occupant != null && occupant != charger)
            {
                return false;
            }

            result.Path.Add(current);
        }

        result.Landing = landing;
        result.Success = true;
        return true;
    }

    public void CommitPath(Unit mover, IReadOnlyList<Vector3Int> path)
    {
        if (mover == null || path == null || path.Count == 0)
        {
            return;
        }

        Vector3Int origin = mover.GridPos;
        for (int i = 0; i < path.Count; i++)
        {
            if (path[i] == mover.GridPos)
            {
                continue;
            }

            CommitStep(mover, path[i]);
        }

        if (mover.GridPos != origin)
        {
            OnUnitDisplaced?.Invoke(mover, origin, mover.GridPos);
        }
    }

    public void CommitStep(Unit mover, Vector3Int target)
    {
        Vector3Int oldPos = mover.GridPos;
        bool leavingOwnTile = gridRegistry.GetOccupant(oldPos) == mover;
        bool landing = gridRegistry.CanLand(target, mover);

        if (leavingOwnTile)
        {
            gridRegistry.SetOccupant(oldPos, null);
        }

        if (landing)
        {
            gridRegistry.SetOccupant(target, mover);
        }

        mover.FaceDirection(target - oldPos);
        mover.SetGridPos(target);

        OnUnitEnteredTile?.Invoke(oldPos, target, mover);
    }

    public bool Swap(Unit a, Unit b)
    {
        if (a == null || b == null || a == b)
        {
            return false;
        }

        Vector3Int posA = a.GridPos;
        Vector3Int posB = b.GridPos;

        gridRegistry.SetOccupant(posA, null);
        gridRegistry.SetOccupant(posB, null);
        PlaceUnit(posB, a);
        PlaceUnit(posA, b);
        a.FaceToward(b.GridPos);
        b.FaceToward(a.GridPos);

        OnUnitEnteredTile?.Invoke(posA, posB, a);
        OnUnitEnteredTile?.Invoke(posB, posA, b);
        UnitsSwapped?.Invoke(a, posA, b, posB);
        return true;
    }

    private static bool IsOctantAligned(Vector3Int from, Vector3Int to)
    {
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        return (dx == 0 && dy > 0) || (dy == 0 && dx > 0) || (dx == dy && dx > 0);
    }

    private static int Sign(int value)
    {
        if (value > 0)
        {
            return 1;
        }

        return value < 0 ? -1 : 0;
    }
}
