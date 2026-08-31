using System.Collections.Generic;
using UnityEngine;

public class ShockGrenadeAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly ShockGrenadeAbilityDefinition shockDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly KnockbackSystem knockbackSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly GridRegistry gridRegistry;

    public ShockGrenadeAbility(
        ShockGrenadeAbilityDefinition definition,
        AbilityValidator abilityValidator,
        KnockbackSystem knockbackSystem,
        EquipmentSystem equipmentSystem,
        LOSSystem losSystem,
        GridGeometry gridGeometry,
        GridRegistry gridRegistry) : base(definition)
    {
        shockDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.knockbackSystem = knockbackSystem;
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

        if (gridGeometry.Chebyshev(user.GridPos, tile) > Mathf.Max(1, shockDefinition.ThrowRange))
        {
            return false;
        }

        return !shockDefinition.RequiresLineOfSight || losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        Vector3Int origin = target.GridPos;
        List<Vector3Int> adjacent = GetAdjacentTiles(origin);
        List<KnockbackResult> results = new List<KnockbackResult>();

        for (int i = 0; i < adjacent.Count; i++)
        {
            if (gridRegistry.GetOccupant(adjacent[i]) is not Unit victim ||
                victim.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            Vector3Int direction = KnockbackSystem.DirectionBetween(origin, victim.GridPos);
            results.Add(knockbackSystem.Resolve(null, victim, direction, shockDefinition.KnockbackDistance));
        }

        knockbackSystem.NotifyShockwave(user, origin, adjacent);

        for (int i = 0; i < results.Count; i++)
        {
            knockbackSystem.Execute(user, results[i], false);
        }

        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        return new AreaPreviewData
        {
            Origin = target.GridPos,
            Tiles = GetAdjacentTiles(target.GridPos),
            Color = new Color(0.45f, 0.85f, 1f, 0.55f)
        };
    }

    private List<Vector3Int> GetAdjacentTiles(Vector3Int origin)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();
        List<Vector3Int> neighbours = gridRegistry.GetNeighbours(origin);
        for (int i = 0; i < neighbours.Count; i++)
        {
            if (gridRegistry.IsValidTile(neighbours[i]))
            {
                tiles.Add(neighbours[i]);
            }
        }

        return tiles;
    }
}
