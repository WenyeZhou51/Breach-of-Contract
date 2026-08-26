using System;
using System.Collections.Generic;
using UnityEngine;

public class KnockbackSystem
{
    private readonly GridRegistry gridRegistry;
    private readonly MovementSystem movementSystem;
    private readonly DamageSystem damageSystem;

    public event Action<Unit, Vector3Int, Vector3Int> OnUnitDisplaced;
    public event Action<Unit, Vector3Int> OnUnitFellIntoVoid;
    public event Action<Unit, Unit, KnockbackResult> KnockbackExecuted;

    public KnockbackSystem(
        GridRegistry gridRegistry,
        MovementSystem movementSystem,
        DamageSystem damageSystem)
    {
        this.gridRegistry = gridRegistry;
        this.movementSystem = movementSystem;
        this.damageSystem = damageSystem;
    }

    public static Vector3Int DirectionBetween(Vector3Int from, Vector3Int to)
    {
        int dx = to.x - from.x;
        int dy = to.y - from.y;
        return new Vector3Int(Sign(dx), Sign(dy), 0);
    }

    public KnockbackResult Resolve(Unit target, Vector3Int direction, int distance)
    {
        KnockbackResult result = new KnockbackResult
        {
            Target = target,
            Origin = target != null ? target.GridPos : Vector3Int.zero,
            Destination = target != null ? target.GridPos : Vector3Int.zero,
            Direction = direction,
            Path = new List<Vector3Int>(),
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

            if (!CanEnter(next, target))
            {
                break;
            }

            current = next;
            result.Path.Add(current);
            result.Travelled++;
            result.LeftoverDistance--;
        }

        result.Destination = current;
        return result;
    }

    public void Execute(Unit source, KnockbackResult result)
    {
        if (result.Target == null)
        {
            return;
        }

        KnockbackExecuted?.Invoke(source, result.Target, result);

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
