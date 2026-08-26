using UnityEngine;

public class GrenadeAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly GrenadeAbilityDefinition grenadeDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly AreaEffectSystem areaEffectSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly GridRegistry gridRegistry;
    private readonly ExplosiveSystem explosiveSystem;

    public GrenadeAbility(
        GrenadeAbilityDefinition definition,
        AbilityValidator abilityValidator,
        AreaEffectSystem areaEffectSystem,
        EquipmentSystem equipmentSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        GridRegistry gridRegistry,
        ExplosiveSystem explosiveSystem) : base(definition)
    {
        grenadeDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.areaEffectSystem = areaEffectSystem;
        this.equipmentSystem = equipmentSystem;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
        this.gridRegistry = gridRegistry;
        this.explosiveSystem = explosiveSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            HasRemainingCharge(user) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || !gridRegistry.IsValidTile(tile))
        {
            return false;
        }

        if (gridGeometry.Octile(user.GridPos, tile) > grenadeDefinition.ThrowRange)
        {
            return false;
        }

        if (grenadeDefinition.RequiresLineOfSight && !losSystem.HasLineOfSight(user.GridPos, tile))
        {
            return false;
        }

        return true;
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        areaEffectSystem.Execute(
            user,
            target.GridPos,
            grenadeDefinition.BlastRadius,
            grenadeDefinition.Damage,
            grenadeDefinition.DestroyCover);

        if (explosiveSystem != null)
        {
            explosiveSystem.DetonateAllInArea(user, target.GridPos, grenadeDefinition.BlastRadius);
        }

        equipmentSystem.ConsumeGranting(user, definition);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        return new AreaPreviewData
        {
            Origin = target.GridPos,
            Tiles = areaEffectSystem.GetAffectedTiles(target.GridPos, grenadeDefinition.BlastRadius)
        };
    }

    private bool HasRemainingCharge(Unit user)
    {
        Consumable consumable = user != null && user.Loadout != null
            ? user.Loadout.FindConsumableGranting(definition)
            : null;
        return consumable != null && consumable.Charges > 0;
    }
}
