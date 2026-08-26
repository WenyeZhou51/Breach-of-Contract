using UnityEngine;

public class AttackAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly AbilityValidator abilityValidator;
    private readonly CombatResolver combatResolver;
    private readonly CombatExecutor combatExecutor;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly ExplosiveSystem explosiveSystem;

    public AttackAbility(
        AttackAbilityDefinition definition,
        AbilityValidator abilityValidator,
        CombatResolver combatResolver,
        CombatExecutor combatExecutor,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        ExplosiveSystem explosiveSystem) : base(definition)
    {
        this.abilityValidator = abilityValidator;
        this.combatResolver = combatResolver;
        this.combatExecutor = combatExecutor;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
        this.explosiveSystem = explosiveSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            HasWeapon(user) &&
            IsTargetable(target) &&
            IsValidTarget(user, target) &&
            InWeaponRange(user, target) &&
            losSystem.HasLineOfSight(user.GridPos, target.GridPos);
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
        if (explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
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

        return gridGeometry.Octile(user.GridPos, tile) <= user.EquippedWeapon.MaxRange &&
               losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public bool IsTargetable(AbilityTarget target)
    {
        return target.Occupant != null ||
               (explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos));
    }

    public bool InWeaponRange(Unit user, AbilityTarget target)
    {
        float distance = gridGeometry.Octile(user.GridPos, target.GridPos);
        return distance <= user.EquippedWeapon.MaxRange;
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
        {
            explosiveSystem.Detonate(user, target.GridPos);
        }
        else
        {
            combatExecutor.ExecuteAttack(user, target);
        }

        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        if (explosiveSystem != null && explosiveSystem.HasExplosive(target.GridPos))
        {
            return new AreaPreviewData
            {
                Origin = target.GridPos,
                Tiles = explosiveSystem.GetBlastTiles(target.GridPos)
            };
        }

        return combatResolver.PreviewAttack(user, target);
    }
}
