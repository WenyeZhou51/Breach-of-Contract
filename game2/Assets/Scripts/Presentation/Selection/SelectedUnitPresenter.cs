using System.Collections.Generic;
using UnityEngine;

public class SelectedUnitPresenter
{
    private readonly SelectionVisualiser selectionVisualiser;
    private readonly MovementRangeVisualiser movementRangeVisualiser;
    private readonly AttackTargetVisualiser attackTargetVisualiser;
    private readonly MovementSystem movementSystem;
    private readonly AbilityValidator abilityValidator;
    private readonly TargetingSystem targetingSystem;
    private readonly GridRegistry gridRegistry;
    private readonly GridGeometry gridGeometry;

    public SelectedUnitPresenter(
        SelectionVisualiser selectionVisualiser,
        MovementRangeVisualiser movementRangeVisualiser,
        AttackTargetVisualiser attackTargetVisualiser,
        MovementSystem movementSystem,
        AbilityValidator abilityValidator,
        TargetingSystem targetingSystem,
        GridRegistry gridRegistry,
        GridGeometry gridGeometry)
    {
        this.selectionVisualiser = selectionVisualiser;
        this.movementRangeVisualiser = movementRangeVisualiser;
        this.attackTargetVisualiser = attackTargetVisualiser;
        this.movementSystem = movementSystem;
        this.abilityValidator = abilityValidator;
        this.targetingSystem = targetingSystem;
        this.gridRegistry = gridRegistry;
        this.gridGeometry = gridGeometry;
    }

    public void HandleActiveUnitChanged(Unit unit)
    {
        selectionVisualiser.ShowSelected(unit);
        RefreshRange(unit);
    }

    public void RefreshRange(Unit unit)
    {
        if (unit == null)
        {
            movementRangeVisualiser.Clear();
            attackTargetVisualiser.Clear();
            return;
        }

        if (targetingSystem.CurrentAbility is ITileReachQuery reachQuery)
        {
            movementRangeVisualiser.Clear();
            CollectReachTiles(unit, reachQuery, out List<Vector3Int> reachTiles, out List<Vector3Int> targetTiles);
            attackTargetVisualiser.Show(reachTiles, targetTiles);
            return;
        }

        attackTargetVisualiser.Clear();

        MoveAbility moveAbility = FindMoveAbility(unit);
        if (moveAbility == null ||
            !abilityValidator.IsAbilityAllowed(AbilityCategory.Movement) ||
            !abilityValidator.CanUseAction(unit, AbilityCategory.Movement))
        {
            movementRangeVisualiser.Clear();
            return;
        }

        float maxCost = abilityValidator.Rules != null && abilityValidator.Rules.IgnoreMovementRange
            ? float.MaxValue
            : unit.MovementRange;

        movementRangeVisualiser.Show(movementSystem.GetReachableTiles(unit, maxCost));
    }

    private void CollectReachTiles(
        Unit user,
        ITileReachQuery reachQuery,
        out List<Vector3Int> reachTiles,
        out List<Vector3Int> targetTiles)
    {
        reachTiles = new List<Vector3Int>();
        targetTiles = new List<Vector3Int>();

        foreach (Vector3Int tile in gridRegistry.GetAllTilePositions())
        {
            if (!reachQuery.IsTileInReach(user, tile))
            {
                continue;
            }

            reachTiles.Add(tile);

            if (gridRegistry.GetOccupant(tile) is Unit occupant &&
                occupant != user &&
                occupant.healthComponent.CurrentHealth > 0)
            {
                targetTiles.Add(tile);
                continue;
            }

            if (gridRegistry.TryGetTile(tile, out TileData tileData) &&
                tileData.Obstacle != null &&
                tileData.Obstacle.IsExplosive)
            {
                targetTiles.Add(tile);
            }
        }
    }

    private static MoveAbility FindMoveAbility(Unit unit)
    {
        foreach (Ability ability in unit.Abilities)
        {
            if (ability is MoveAbility moveAbility)
            {
                return moveAbility;
            }
        }

        return null;
    }
}
