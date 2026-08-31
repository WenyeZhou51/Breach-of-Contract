using UnityEngine;

public class TileEffectAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly TileEffectAbilityDefinition effectDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly TileEffectSystem tileEffectSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly GridRegistry gridRegistry;

    public TileEffectAbility(
        TileEffectAbilityDefinition definition,
        AbilityValidator abilityValidator,
        TileEffectSystem tileEffectSystem,
        EquipmentSystem equipmentSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        GridRegistry gridRegistry) : base(definition)
    {
        effectDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.tileEffectSystem = tileEffectSystem;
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
            effectDefinition.Effect != null &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || !gridRegistry.IsValidTile(tile))
        {
            return false;
        }

        if (gridGeometry.Chebyshev(user.GridPos, tile) > Mathf.Max(1, effectDefinition.ThrowRange))
        {
            return false;
        }

        return !effectDefinition.RequiresLineOfSight || losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        tileEffectSystem.Apply(
            user,
            target.GridPos,
            effectDefinition.Radius,
            effectDefinition.Effect);
        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        TileEffectDefinition effect = effectDefinition.Effect;
        return new AreaPreviewData
        {
            Origin = target.GridPos,
            Tiles = tileEffectSystem.GetAffectedTiles(target.GridPos, effectDefinition.Radius),
            Color = effect != null ? effect.OverlayColor : default
        };
    }
}
