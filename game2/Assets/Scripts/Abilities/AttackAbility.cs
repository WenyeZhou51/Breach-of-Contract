using UnityEngine;

public class AttackAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly AbilityValidator abilityValidator;
    private readonly CombatResolver combatResolver;
    private readonly CombatExecutor combatExecutor;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly ExplosiveSystem explosiveSystem;
    private readonly TileEffectSystem tileEffectSystem;
    private readonly MovementSystem movementSystem;
    private readonly KnockbackSystem knockbackSystem;

    public AttackAbility(
        AttackAbilityDefinition definition,
        AbilityValidator abilityValidator,
        CombatResolver combatResolver,
        CombatExecutor combatExecutor,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        ExplosiveSystem explosiveSystem,
        TileEffectSystem tileEffectSystem,
        MovementSystem movementSystem,
        KnockbackSystem knockbackSystem) : base(definition)
    {
        this.abilityValidator = abilityValidator;
        this.combatResolver = combatResolver;
        this.combatExecutor = combatExecutor;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
        this.explosiveSystem = explosiveSystem;
        this.tileEffectSystem = tileEffectSystem;
        this.movementSystem = movementSystem;
        this.knockbackSystem = knockbackSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            abilityValidator.CanAfford(user, this) &&
            HasWeapon(user) &&
            IsTargetable(target) &&
            IsValidTarget(user, target) &&
            CanReachTarget(user, target);
    }

    public bool HasWeapon(Unit user)
    {
        return user.EquippedWeapon != null;
    }

    public bool IsEnemy(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not IHasTeam team)
        {
            return false;
        }

        return user.Team != team.Team;
    }

    public bool IsValidTarget(Unit user, AbilityTarget target)
    {
        if (!IsCharge(user) && explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
        {
            return true;
        }

        if (target.Occupant is not Unit other)
        {
            return false;
        }

        return other != user && other.healthComponent.CurrentHealth > 0;
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (!HasWeapon(user) || tile == user.GridPos)
        {
            return false;
        }

        if (IsCharge(user))
        {
            return movementSystem.TryResolveCharge(user, tile, GetWeaponRange(user), out _);
        }

        return gridGeometry.Octile(user.GridPos, tile) <= GetWeaponRange(user) &&
               losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public bool IsTargetable(AbilityTarget target)
    {
        return target.Occupant != null ||
               (explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos));
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (IsCharge(user) &&
            movementSystem.TryResolveCharge(user, target.GridPos, GetWeaponRange(user), out ChargeResult charge) &&
            charge.Success)
        {
            movementSystem.CommitPath(user, charge.Path);
        }

        AttackResult attackResult;
        if (!IsCharge(user) && explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
        {
            explosiveSystem.Detonate(user, target.GridPos);
            attackResult = new AttackResult { Hit = true };
        }
        else
        {
            attackResult = combatExecutor.ExecuteAttack(user, target);
        }

        ApplyWeaponKnockback(user, target, attackResult);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        if (!IsCharge(user) && explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
        {
            return new AreaPreviewData
            {
                Origin = target.GridPos,
                Tiles = explosiveSystem.GetBlastTiles(target.GridPos)
            };
        }

        if (IsCharge(user) &&
            movementSystem.TryResolveCharge(user, target.GridPos, GetWeaponRange(user), out ChargeResult charge) &&
            charge.Success)
        {
            KnockbackResult knockback = PreviewKnockback(user, charge.Landing, target);
            return new ChargePreviewData
            {
                Path = charge.Path,
                TargetPos = target.GridPos,
                KnockbackDestination = knockback.Target != null ? knockback.Destination : target.GridPos
            };
        }

        if (GetKnockbackDistance(user) > 0)
        {
            KnockbackResult knockback = PreviewKnockback(user, user.GridPos, target);
            return new KnockbackPreviewData
            {
                TargetPos = target.GridPos,
                DestinationPos = knockback.Target != null ? knockback.Destination : target.GridPos,
                LeftoverDamage = knockback.LeftoverDistance
            };
        }

        return combatResolver.PreviewAttack(user, target);
    }

    private bool CanReachTarget(Unit user, AbilityTarget target)
    {
        if (IsCharge(user))
        {
            return movementSystem.TryResolveCharge(user, target.GridPos, GetWeaponRange(user), out _);
        }

        float distance = gridGeometry.Octile(user.GridPos, target.GridPos);
        return distance <= GetWeaponRange(user) && losSystem.HasLineOfSight(user.GridPos, target.GridPos);
    }

    private void ApplyWeaponKnockback(Unit user, AbilityTarget target, AttackResult attackResult)
    {
        int distance = GetKnockbackDistance(user);
        if (distance <= 0 || !attackResult.Hit || attackResult.Immune || target.Occupant is not Unit victim)
        {
            return;
        }

        if (victim.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        Vector3Int direction = KnockbackSystem.DirectionBetween(user.GridPos, victim.GridPos);
        KnockbackResult result = knockbackSystem.Resolve(user, victim, direction, distance);
        knockbackSystem.Execute(user, result);
    }

    private KnockbackResult PreviewKnockback(Unit user, Vector3Int from, AbilityTarget target)
    {
        if (target.Occupant is not Unit victim)
        {
            return default;
        }

        Vector3Int direction = KnockbackSystem.DirectionBetween(from, victim.GridPos);
        return knockbackSystem.Resolve(user, victim, direction, GetKnockbackDistance(user));
    }

    private static bool IsCharge(Unit user)
    {
        return user != null && user.EquippedWeapon != null && user.EquippedWeapon.IsCharge;
    }

    private static int GetKnockbackDistance(Unit user)
    {
        return user != null && user.EquippedWeapon != null
            ? user.EquippedWeapon.KnockbackDistance
            : 0;
    }

    private int GetWeaponRange(Unit user)
    {
        return tileEffectSystem != null
            ? tileEffectSystem.GetWeaponRange(user)
            : user.EquippedWeapon.MaxRange;
    }
}
