using UnityEngine;

public class BackMortarAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly BackMortarAbilityDefinition mortarDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly AreaEffectSystem areaEffectSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly GridRegistry gridRegistry;

    public BackMortarAbility(
        BackMortarAbilityDefinition definition,
        AbilityValidator abilityValidator,
        AreaEffectSystem areaEffectSystem,
        EquipmentSystem equipmentSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        GridRegistry gridRegistry) : base(definition)
    {
        mortarDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.areaEffectSystem = areaEffectSystem;
        this.equipmentSystem = equipmentSystem;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
        this.gridRegistry = gridRegistry;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || !gridRegistry.IsValidTile(tile))
        {
            return false;
        }

        if (gridGeometry.Chebyshev(user.GridPos, tile) > Mathf.Max(1, mortarDefinition.Range))
        {
            return false;
        }

        return !mortarDefinition.RequiresLineOfSight || losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        areaEffectSystem.Execute(
            user,
            target.GridPos,
            areaEffectSystem.GetCardinalCross(target.GridPos),
            mortarDefinition.Damage,
            false);
        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        return new AreaPreviewData
        {
            Origin = target.GridPos,
            Tiles = areaEffectSystem.GetCardinalCross(target.GridPos)
        };
    }
}
