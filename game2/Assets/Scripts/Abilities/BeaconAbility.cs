using UnityEngine;

public class BeaconAbility : Ability, ITileReachQuery
{
    private readonly BeaconAbilityDefinition beaconDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly EquipmentSystem equipmentSystem;
    private readonly DecoySystem decoySystem;
    private readonly GridGeometry gridGeometry;

    public BeaconAbility(
        BeaconAbilityDefinition definition,
        AbilityValidator abilityValidator,
        EquipmentSystem equipmentSystem,
        DecoySystem decoySystem,
        GridGeometry gridGeometry) : base(definition)
    {
        beaconDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.equipmentSystem = equipmentSystem;
        this.decoySystem = decoySystem;
        this.gridGeometry = gridGeometry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition) &&
            IsTileInReach(user, target.GridPos) &&
            decoySystem.CanPlace(target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        return gridGeometry.Chebyshev(user.GridPos, tile) <= Mathf.Max(1, beaconDefinition.Range);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (!decoySystem.TryRequest(user, target.GridPos))
        {
            return;
        }

        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }
}
