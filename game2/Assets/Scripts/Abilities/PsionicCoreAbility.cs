using UnityEngine;

public class PsionicCoreAbility : Ability, ITileReachQuery
{
    private readonly PsionicCoreAbilityDefinition coreDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly EquipmentSystem equipmentSystem;
    private readonly ControlSystem controlSystem;
    private readonly TurnSystem turnSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;

    public PsionicCoreAbility(
        PsionicCoreAbilityDefinition definition,
        AbilityValidator abilityValidator,
        EquipmentSystem equipmentSystem,
        ControlSystem controlSystem,
        TurnSystem turnSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry) : base(definition)
    {
        coreDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.equipmentSystem = equipmentSystem;
        this.controlSystem = controlSystem;
        this.turnSystem = turnSystem;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition) &&
            IsValidEnemy(user, target) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        if (gridGeometry.Chebyshev(user.GridPos, tile) > Mathf.Max(1, coreDefinition.Range))
        {
            return false;
        }

        return !coreDefinition.RequiresLineOfSight || losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit victim)
        {
            return;
        }

        controlSystem.TakeControl(victim, user);
        equipmentSystem.SpendUseGranting(user, definition);
        turnSystem.QueueExtraTurn(victim);
        user.MarkAttacked();
    }

    private static bool IsValidEnemy(Unit user, AbilityTarget target)
    {
        if (user == null || target.Occupant is not Unit other)
        {
            return false;
        }

        return other != user &&
               other.Team == Team.Enemy &&
               !other.IsControlled &&
               other.healthComponent.CurrentHealth > 0;
    }
}
