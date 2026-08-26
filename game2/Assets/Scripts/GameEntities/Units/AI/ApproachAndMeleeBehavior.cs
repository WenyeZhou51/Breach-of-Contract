using System.Collections.Generic;
using UnityEngine;

public class ApproachAndMeleeBehavior : IEnemyBehavior
{
    public EnemyAction Decide(Unit actor, EnemyDecisionContext context)
    {
        EnemyIntention intention = PreviewTurn(actor, context);
        if (intention.HasAttack && !actor.HasMoved)
        {
            AttackAbility attack = FindAbility<AttackAbility>(actor);
            if (attack != null && intention.AttackOrigin == actor.GridPos)
            {
                return EnemyAction.Attack(attack, MakeTarget(intention.AttackTarget));
            }
        }

        if (intention.HasAttack && actor.HasMoved)
        {
            AttackAbility attack = FindAbility<AttackAbility>(actor);
            if (attack != null)
            {
                AbilityTarget attackTarget = MakeTarget(intention.AttackTarget);
                if (attack.CanExecute(actor, attackTarget))
                {
                    return EnemyAction.Attack(attack, attackTarget);
                }
            }
        }

        if (!actor.HasMoved && intention.HasMove)
        {
            MoveAbility move = FindAbility<MoveAbility>(actor);
            Vector3Int destination = intention.MovePath[intention.MovePath.Count - 1];
            AbilityTarget moveTarget = new AbilityTarget
            {
                GridPos = destination
            };

            if (move != null && move.CanExecute(actor, moveTarget))
            {
                return EnemyAction.Move(move, moveTarget);
            }
        }

        return EnemyAction.EndTurn();
    }

    public EnemyIntention PreviewTurn(Unit actor, EnemyDecisionContext context)
    {
        if (actor == null || context == null)
        {
            return EnemyIntention.None(actor);
        }

        Unit target = FindNearestHostile(actor, context);
        if (target == null)
        {
            return EnemyIntention.None(actor);
        }

        if (CanAttackFrom(actor, actor.GridPos, target, context))
        {
            return new EnemyIntention
            {
                Actor = actor,
                AttackTarget = target,
                AttackOrigin = actor.GridPos
            };
        }

        Vector3Int? destination = FindApproachTile(actor, target, context);
        if (!destination.HasValue)
        {
            return EnemyIntention.None(actor);
        }

        MoveResult move = context.MovementSystem.EvaluateMove(actor, destination.Value);
        IReadOnlyList<Vector3Int> path = move.Success ? move.Path : new[] { actor.GridPos, destination.Value };

        EnemyIntention intention = new EnemyIntention
        {
            Actor = actor,
            MovePath = path,
            AttackOrigin = destination.Value
        };

        if (CanAttackFrom(actor, destination.Value, target, context))
        {
            intention.AttackTarget = target;
        }

        return intention;
    }

    private static bool CanAttackFrom(
        Unit actor,
        Vector3Int from,
        Unit target,
        EnemyDecisionContext context)
    {
        if (target == null || actor.EquippedWeapon == null || context.LosSystem == null)
        {
            return false;
        }

        float distance = context.GridGeometry.Octile(from, target.GridPos);
        if (distance > actor.EquippedWeapon.MaxRange ||
            !context.LosSystem.HasLineOfSight(from, target.GridPos))
        {
            return false;
        }

        return context.HunkerSystem == null || !context.HunkerSystem.IsAttackBlocked(from, target);
    }

    private static AbilityTarget MakeTarget(Unit target)
    {
        return new AbilityTarget
        {
            GridPos = target.GridPos,
            Occupant = target
        };
    }

    private static Unit FindNearestHostile(Unit actor, EnemyDecisionContext context)
    {
        Team hostileTeam = actor.Team == Team.Player ? Team.Enemy : Team.Player;
        IReadOnlyList<Unit> hostiles = context.UnitRegistry.GetUnitsInTeam(hostileTeam);

        Unit nearest = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hostiles.Count; i++)
        {
            Unit candidate = hostiles[i];
            if (candidate == null || candidate.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            float distance = context.GridGeometry.Octile(actor.GridPos, candidate.GridPos);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private static Vector3Int? FindApproachTile(Unit actor, Unit target, EnemyDecisionContext context)
    {
        IReadOnlyList<Vector3Int> reachable = context.MovementSystem.GetReachableTiles(actor, actor.MovementRange);
        if (reachable.Count == 0)
        {
            return null;
        }

        float attackRange = actor.EquippedWeapon != null ? actor.EquippedWeapon.MaxRange : 1.4f;
        Vector3Int best = reachable[0];
        float bestScore = float.MaxValue;

        for (int i = 0; i < reachable.Count; i++)
        {
            Vector3Int tile = reachable[i];
            float distance = context.GridGeometry.Octile(tile, target.GridPos);
            float score = distance;
            if (distance <= attackRange)
            {
                bool blocked = context.HunkerSystem != null && context.HunkerSystem.IsAttackBlocked(tile, target);
                score -= blocked ? 400f : 1000f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = tile;
            }
        }

        return best;
    }

    private static T FindAbility<T>(Unit actor) where T : Ability
    {
        IReadOnlyList<Ability> abilities = actor.Abilities;
        for (int i = 0; i < abilities.Count; i++)
        {
            if (abilities[i] is T typed)
            {
                return typed;
            }
        }

        return null;
    }
}
