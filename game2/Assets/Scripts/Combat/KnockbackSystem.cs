using System;
using System.Collections.Generic;
using UnityEngine;

public class KnockbackSystem
{
    private readonly GridRegistry gridRegistry;
    private readonly MovementSystem movementSystem;
    private readonly DamageSystem damageSystem;
    private readonly AugmentationSystem augmentationSystem;

    public event Action<Unit, Vector3Int, Vector3Int> OnUnitDisplaced;
    public event Action<Unit, Vector3Int> OnUnitFellIntoVoid;
    public event Action<Unit, Unit, KnockbackResult> KnockbackExecuted;
    public event Action<Unit, Unit, PullResult> PullExecuted;
    public event Action<Unit, Vector3Int, IReadOnlyList<Vector3Int>> ShockwaveResolved;

    public KnockbackSystem(
        GridRegistry gridRegistry,
        MovementSystem movementSystem,
        DamageSystem damageSystem,
        AugmentationSystem augmentationSystem)
    {
        this.gridRegistry = gridRegistry;
        this.movementSystem = movementSystem;
        this.damageSystem = damageSystem;
        this.augmentationSystem = augmentationSystem;
    }

    public void NotifyShockwave(Unit source, Vector3Int origin, IReadOnlyList<Vector3Int> tiles)
    {
        ShockwaveResolved?.Invoke(source, origin, tiles);
    }

    public static Vector3Int DirectionBetween(Vector3Int from, Vector3Int to)
    {
        int dx = to.x - from.x;
        int dy = to.y - from.y;
        return new Vector3Int(Sign(dx), Sign(dy), 0);
    }

    public KnockbackResult Resolve(Unit source, Unit target, Vector3Int direction, int distance)
    {
        int extra = source != null && augmentationSystem != null
            ? augmentationSystem.GetExtraKnockback(source)
            : 0;
        return ResolveInternal(source, target, direction, distance + extra, false);
    }

    public void Execute(Unit source, KnockbackResult result)
    {
        Execute(source, result, true);
    }

    public void Execute(Unit source, KnockbackResult result, bool announce)
    {
        if (result.Cascades != null)
        {
            for (int i = 0; i < result.Cascades.Count; i++)
            {
                Execute(source, result.Cascades[i], announce);
            }
        }

        if (result.Target == null)
        {
            return;
        }

        if (announce)
        {
            KnockbackExecuted?.Invoke(source, result.Target, result);
        }

        Vector3Int origin = result.Origin;

        if (result.Path != null)
        {
            for (int i = 1; i < result.Path.Count; i++)
            {
                movementSystem.CommitStep(result.Target, result.Path[i]);
            }
        }

        if (result.Destination != origin)
        {
            OnUnitDisplaced?.Invoke(result.Target, origin, result.Destination);
        }

        if (result.FellIntoVoid)
        {
            OnUnitFellIntoVoid?.Invoke(result.Target, result.VoidPosition);
            return;
        }

        if (result.LeftoverDistance > 0 && result.Target.healthComponent.CurrentHealth > 0)
        {
            damageSystem.ApplyDamage(new AttackResult
            {
                Source = source,
                Target = result.Target,
                Hit = true,
                FinalDamage = result.LeftoverDistance
            });
        }
    }

    public bool IsPullTileReachable(Unit puller, Vector3Int tile, int range)
    {
        return TryGetPullLanding(puller, tile, range, out _);
    }

    public bool TryResolvePull(Unit puller, Unit target, int range, out PullResult result)
    {
        result = default;
        if (puller == null || target == null)
        {
            return false;
        }

        if (!TryGetPullLanding(puller, target.GridPos, range, out Vector3Int landing))
        {
            return false;
        }

        GameEntity landingOccupant = gridRegistry.GetOccupant(landing);
        if (landingOccupant != null && landingOccupant != target)
        {
            return false;
        }

        bool intoVoid = !gridRegistry.IsValidTile(landing);
        result = new PullResult
        {
            Success = true,
            Target = target,
            Origin = target.GridPos,
            Destination = intoVoid ? target.GridPos : landing,
            FellIntoVoid = intoVoid,
            VoidPosition = intoVoid ? landing : Vector3Int.zero
        };
        return true;
    }

    public void ExecutePull(Unit source, PullResult result)
    {
        if (!result.Success || result.Target == null)
        {
            return;
        }

        PullExecuted?.Invoke(source, result.Target, result);

        if (result.FellIntoVoid)
        {
            OnUnitFellIntoVoid?.Invoke(result.Target, result.VoidPosition);
            return;
        }

        if (result.Destination != result.Origin)
        {
            movementSystem.CommitStep(result.Target, result.Destination);
            OnUnitDisplaced?.Invoke(result.Target, result.Origin, result.Destination);
        }
    }

    private KnockbackResult ResolveInternal(
        Unit source,
        Unit target,
        Vector3Int direction,
        int distance,
        bool isCascade)
    {
        KnockbackResult result = new KnockbackResult
        {
            Target = target,
            Origin = target != null ? target.GridPos : Vector3Int.zero,
            Destination = target != null ? target.GridPos : Vector3Int.zero,
            Direction = direction,
            Path = new List<Vector3Int>(),
            Cascades = new List<KnockbackResult>(),
            Travelled = 0,
            LeftoverDistance = Mathf.Max(0, distance),
            FellIntoVoid = false,
            VoidPosition = Vector3Int.zero
        };

        if (target == null || distance <= 0 || direction == Vector3Int.zero)
        {
            return result;
        }

        Vector3Int current = target.GridPos;
        result.Path.Add(current);

        int ripple = !isCascade && source != null && augmentationSystem != null
            ? augmentationSystem.GetRippleKnockback(source)
            : 0;

        for (int i = 0; i < distance; i++)
        {
            Vector3Int next = current + direction;
            if (!gridRegistry.IsValidTile(next))
            {
                result.FellIntoVoid = true;
                result.VoidPosition = next;
                result.LeftoverDistance = 0;
                break;
            }

            if (CanEnter(next, target))
            {
                current = next;
                result.Path.Add(current);
                result.Travelled++;
                result.LeftoverDistance--;
                continue;
            }

            if (ripple > 0 &&
                gridRegistry.GetOccupant(next) is Unit other &&
                other != target &&
                other.healthComponent.CurrentHealth > 0)
            {
                KnockbackResult cascade = ResolveInternal(source, other, direction, ripple, true);
                result.Cascades.Add(cascade);
                if (cascade.Travelled > 0 || cascade.FellIntoVoid)
                {
                    current = next;
                    result.Path.Add(current);
                    result.Travelled++;
                    result.LeftoverDistance--;
                    continue;
                }
            }

            break;
        }

        result.Destination = current;
        return result;
    }

    private bool TryGetPullLanding(Unit puller, Vector3Int tile, int range, out Vector3Int landing)
    {
        landing = Vector3Int.zero;
        if (puller == null || tile == puller.GridPos)
        {
            return false;
        }

        if (!IsOctantAligned(puller.GridPos, tile))
        {
            return false;
        }

        int distance = Mathf.Max(
            Mathf.Abs(tile.x - puller.GridPos.x),
            Mathf.Abs(tile.y - puller.GridPos.y));
        if (distance < 1 || distance > Mathf.Max(1, range))
        {
            return false;
        }

        Vector3Int direction = DirectionBetween(puller.GridPos, tile);
        landing = puller.GridPos + direction;

        if (HasBlockingObstacle(landing))
        {
            return false;
        }

        Vector3Int current = puller.GridPos;
        for (int i = 1; i < distance; i++)
        {
            current += direction;
            if (HasBlockingObstacle(current))
            {
                return false;
            }

            GameEntity occupant = gridRegistry.GetOccupant(current);
            if (occupant != null && occupant != puller)
            {
                return false;
            }
        }

        return !HasBlockingObstacle(tile);
    }

    private bool HasBlockingObstacle(Vector3Int pos)
    {
        if (!gridRegistry.TryGetTile(pos, out TileData tile) || tile.Obstacle == null)
        {
            return false;
        }

        return tile.Obstacle.definition != null && tile.Obstacle.definition.blocksMovement;
    }

    private static bool IsOctantAligned(Vector3Int from, Vector3Int to)
    {
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        return (dx == 0 && dy > 0) || (dy == 0 && dx > 0) || (dx == dy && dx > 0);
    }

    private bool CanEnter(Vector3Int pos, Unit mover)
    {
        if (!gridRegistry.IsWalkable(pos))
        {
            return false;
        }

        GameEntity occupant = gridRegistry.GetOccupant(pos);
        return occupant == null || occupant == mover;
    }

    private static int Sign(int value)
    {
        if (value > 0)
        {
            return 1;
        }

        if (value < 0)
        {
            return -1;
        }

        return 0;
    }
}
