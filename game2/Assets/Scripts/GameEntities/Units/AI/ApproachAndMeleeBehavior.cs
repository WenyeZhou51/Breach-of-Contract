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
            if (attack != null &&
                intention.AttackOrigin == actor.GridPos &&
                CanAttackFrom(actor, actor.GridPos, intention.AttackTarget, context))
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
                if (attack.CanExecute(actor, attackTarget) &&
                    CanAttackFrom(actor, actor.GridPos, intention.AttackTarget, context))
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

        IReadOnlyList<Vector3Int> reachable = context.MovementSystem.GetReachableTiles(actor, actor.MovementRange);
        Unit target = FindNearestHostile(actor, context, reachable);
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

        Vector3Int? destination = FindApproachTile(actor, target, context, reachable);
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
        if (distance > GetWeaponRangeAt(actor, from, context) ||
            !context.LosSystem.HasLineOfSight(from, target.GridPos))
        {
            return false;
        }

        return context.CombatResolver == null ||
               !context.CombatResolver.IsWeaponAttackWasted(from, target);
    }

    private static AbilityTarget MakeTarget(Unit target)
    {
        return new AbilityTarget
        {
            GridPos = target.GridPos,
            Occupant = target
        };
    }

    private static Unit FindNearestHostile(
        Unit actor,
        EnemyDecisionContext context,
        IReadOnlyList<Vector3Int> reachable)
    {
        Team hostileTeam = actor.Team == Team.Player ? Team.Enemy : Team.Player;
        IReadOnlyList<Unit> hostiles = context.UnitRegistry.GetUnitsInTeam(hostileTeam);

        Unit nearest = null;
        Unit nearestAttackable = null;
        Unit nearestDecoy = null;
        Unit nearestAttackableDecoy = null;
        float bestDistance = float.MaxValue;
        float bestAttackableDistance = float.MaxValue;
        float bestDecoyDistance = float.MaxValue;
        float bestAttackableDecoyDistance = float.MaxValue;

        for (int i = 0; i < hostiles.Count; i++)
        {
            Unit candidate = hostiles[i];
            if (candidate == null || candidate.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            float distance = context.GridGeometry.Octile(actor.GridPos, candidate.GridPos);
            bool attackable = CanThreaten(actor, candidate, context, reachable);
            if (candidate.IsDecoy)
            {
                if (distance < bestDecoyDistance)
                {
                    bestDecoyDistance = distance;
                    nearestDecoy = candidate;
                }

                if (attackable && distance < bestAttackableDecoyDistance)
                {
                    bestAttackableDecoyDistance = distance;
                    nearestAttackableDecoy = candidate;
                }

                continue;
            }

            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = candidate;
            }

            if (attackable && distance < bestAttackableDistance)
            {
                bestAttackableDistance = distance;
                nearestAttackable = candidate;
            }
        }

        if (nearestAttackableDecoy != null)
        {
            return nearestAttackableDecoy;
        }

        if (nearestDecoy != null)
        {
            return nearestDecoy;
        }

        return nearestAttackable != null ? nearestAttackable : nearest;
    }

    private static bool CanThreaten(
        Unit actor,
        Unit target,
        EnemyDecisionContext context,
        IReadOnlyList<Vector3Int> reachable)
    {
        if (CanAttackFrom(actor, actor.GridPos, target, context))
        {
            return true;
        }

        if (reachable == null)
        {
            return false;
        }

        for (int i = 0; i < reachable.Count; i++)
        {
            if (CanAttackFrom(actor, reachable[i], target, context))
            {
                return true;
            }
        }

        return false;
    }

    private static Vector3Int? FindApproachTile(
        Unit actor,
        Unit target,
        EnemyDecisionContext context,
        IReadOnlyList<Vector3Int> reachable)
    {
        if (reachable == null || reachable.Count == 0)
        {
            return null;
        }

        Vector3Int? safeAttack = FindBestTile(actor, target, context, reachable, true, true);
        if (safeAttack.HasValue)
        {
            return safeAttack;
        }

        Vector3Int? smokeAttack = FindBestTile(actor, target, context, reachable, false, true);
        if (smokeAttack.HasValue)
        {
            return smokeAttack;
        }

        Vector3Int? safeApproach = FindBestTile(actor, target, context, reachable, true, false);
        return safeApproach ?? FindBestTile(actor, target, context, reachable, false, false);
    }

    private static Vector3Int? FindBestTile(
        Unit actor,
        Unit target,
        EnemyDecisionContext context,
        IReadOnlyList<Vector3Int> reachable,
        bool avoidSmoke,
        bool requireAttack)
    {
        Vector3Int? best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < reachable.Count; i++)
        {
            Vector3Int tile = reachable[i];
            bool canAttack = CanAttackFrom(actor, tile, target, context);
            if (requireAttack && !canAttack)
            {
                continue;
            }

            if (avoidSmoke && PathUsesAvoidedTiles(actor, tile, context))
            {
                continue;
            }

            float distance = context.GridGeometry.Octile(tile, target.GridPos);
            float score = distance;
            if (canAttack)
            {
                score -= 1000f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = tile;
            }
        }

        return best;
    }

    private static bool PathUsesAvoidedTiles(Unit actor, Vector3Int destination, EnemyDecisionContext context)
    {
        TileEffectSystem effects = context.TileEffectSystem;
        if (effects == null)
        {
            return false;
        }

        if (effects.IsAvoidedByEnemies(destination))
        {
            return true;
        }

        MoveResult move = context.MovementSystem.EvaluateMove(actor, destination);
        return move.Success && effects.PathTouchesAvoided(move.Path, actor.GridPos);
    }

    private static int GetWeaponRangeAt(Unit actor, Vector3Int from, EnemyDecisionContext context)
    {
        if (actor.EquippedWeapon == null)
        {
            return 1;
        }

        int weapon = actor.EquippedWeapon.MaxRange;
        TileEffectSystem effects = context.TileEffectSystem;
        if (effects == null)
        {
            return weapon;
        }

        int cap = effects.GetWeaponRangeCap(from);
        return cap > 0 ? UnityEngine.Mathf.Min(weapon, cap) : weapon;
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
