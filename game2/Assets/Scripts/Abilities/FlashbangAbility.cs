using UnityEngine;

public class FlashbangAbility : Ability, ITileReachQuery
{
    private readonly FlashbangAbilityDefinition flashbangDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly StunSystem stunSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;

    public FlashbangAbility(
        FlashbangAbilityDefinition definition,
        AbilityValidator abilityValidator,
        StunSystem stunSystem,
        EquipmentSystem equipmentSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry) : base(definition)
    {
        flashbangDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.stunSystem = stunSystem;
        this.equipmentSystem = equipmentSystem;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            HasRemainingCharge(user) &&
            IsValidUnitTarget(user, target) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        if (gridGeometry.Chebyshev(user.GridPos, tile) > Mathf.Max(1, flashbangDefinition.ThrowRange))
        {
            return false;
        }

        if (flashbangDefinition.RequiresLineOfSight && !losSystem.HasLineOfSight(user.GridPos, tile))
        {
            return false;
        }

        return true;
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit victim)
        {
            return;
        }

        stunSystem.Stun(victim, user);
        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }

    private static bool IsValidUnitTarget(Unit user, AbilityTarget target)
    {
        if (user == null || target.Occupant is not Unit other)
        {
            return false;
        }

        return other != user && other.healthComponent.CurrentHealth > 0;
    }

    private bool HasRemainingCharge(Unit user)
    {
        return equipmentSystem.HasRemainingUse(user, definition);
    }
}
