using UnityEngine;

public class ChronosphereAbility : Ability, ITileReachQuery
{
    private readonly ChronosphereAbilityDefinition chronoDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly EquipmentSystem equipmentSystem;
    private readonly TurnSystem turnSystem;
    private readonly GridGeometry gridGeometry;

    public ChronosphereAbility(
        ChronosphereAbilityDefinition definition,
        AbilityValidator abilityValidator,
        EquipmentSystem equipmentSystem,
        TurnSystem turnSystem,
        GridGeometry gridGeometry) : base(definition)
    {
        chronoDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.equipmentSystem = equipmentSystem;
        this.turnSystem = turnSystem;
        this.gridGeometry = gridGeometry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition) &&
            IsValidAlly(user, target) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        return gridGeometry.Chebyshev(user.GridPos, tile) <= Mathf.Max(1, chronoDefinition.Range);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit ally)
        {
            return;
        }

        equipmentSystem.SpendUseGranting(user, definition);
        turnSystem.QueueExtraTurn(ally);
        user.MarkAttacked();
    }

    private static bool IsValidAlly(Unit user, AbilityTarget target)
    {
        if (user == null || target.Occupant is not Unit other)
        {
            return false;
        }

        return other != user &&
               other.Team == user.Team &&
               other.healthComponent.CurrentHealth > 0;
    }
}
