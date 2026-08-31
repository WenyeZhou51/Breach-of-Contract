using UnityEngine;

public class KickAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly KickAbilityDefinition kickDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly KnockbackSystem knockbackSystem;
    private readonly GridGeometry gridGeometry;

    public KickAbility(
        KickAbilityDefinition definition,
        AbilityValidator abilityValidator,
        KnockbackSystem knockbackSystem,
        GridGeometry gridGeometry) : base(definition)
    {
        kickDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.knockbackSystem = knockbackSystem;
        this.gridGeometry = gridGeometry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            IsValidUnitTarget(user, target) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        return gridGeometry.Chebyshev(user.GridPos, tile) <= Mathf.Max(1, kickDefinition.Range);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit enemy)
        {
            return;
        }

        user.FaceToward(enemy.GridPos);
        Vector3Int direction = KnockbackSystem.DirectionBetween(user.GridPos, enemy.GridPos);
        KnockbackResult result = knockbackSystem.Resolve(user, enemy, direction, kickDefinition.KnockbackDistance);
        knockbackSystem.Execute(user, result);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit enemy)
        {
            return new KnockbackPreviewData
            {
                TargetPos = target.GridPos,
                DestinationPos = target.GridPos,
                LeftoverDamage = 0
            };
        }

        Vector3Int direction = KnockbackSystem.DirectionBetween(user.GridPos, enemy.GridPos);
        KnockbackResult result = knockbackSystem.Resolve(user, enemy, direction, kickDefinition.KnockbackDistance);
        return new KnockbackPreviewData
        {
            TargetPos = enemy.GridPos,
            DestinationPos = result.Destination,
            LeftoverDamage = result.LeftoverDistance
        };
    }

    private static bool IsValidUnitTarget(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit other || user == null)
        {
            return false;
        }

        return other != user && other.healthComponent.CurrentHealth > 0;
    }
}
