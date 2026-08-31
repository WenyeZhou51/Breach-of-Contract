using UnityEngine;

public class GrappleAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly GrappleAbilityDefinition grappleDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly KnockbackSystem knockbackSystem;
    private readonly EquipmentSystem equipmentSystem;

    public GrappleAbility(
        GrappleAbilityDefinition definition,
        AbilityValidator abilityValidator,
        KnockbackSystem knockbackSystem,
        EquipmentSystem equipmentSystem) : base(definition)
    {
        grappleDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.knockbackSystem = knockbackSystem;
        this.equipmentSystem = equipmentSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            HasGrapple(user) &&
            IsValidUnitTarget(user, target) &&
            knockbackSystem.TryResolvePull(user, target.Occupant as Unit, Range, out _);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        return knockbackSystem.IsPullTileReachable(user, tile, Range);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit enemy)
        {
            return;
        }

        if (!knockbackSystem.TryResolvePull(user, enemy, Range, out PullResult result))
        {
            return;
        }

        user.FaceToward(enemy.GridPos);
        knockbackSystem.ExecutePull(user, result);
        equipmentSystem.SpendUseGranting(user, definition);
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit enemy ||
            !knockbackSystem.TryResolvePull(user, enemy, Range, out PullResult result))
        {
            return new KnockbackPreviewData
            {
                TargetPos = target.GridPos,
                DestinationPos = target.GridPos,
                LeftoverDamage = 0
            };
        }

        return new KnockbackPreviewData
        {
            TargetPos = result.Origin,
            DestinationPos = result.FellIntoVoid ? result.VoidPosition : result.Destination,
            LeftoverDamage = 0
        };
    }

    private int Range => Mathf.Max(1, grappleDefinition.Range);

    private bool HasGrapple(Unit user)
    {
        return equipmentSystem.HasRemainingUse(user, definition);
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
