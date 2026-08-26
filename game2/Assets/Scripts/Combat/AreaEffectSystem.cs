using System;
using System.Collections.Generic;
using UnityEngine;

public class AreaEffectSystem
{
    private readonly GridRegistry gridRegistry;
    private readonly GridGeometry gridGeometry;
    private readonly DamageSystem damageSystem;
    private readonly ObstacleSystem obstacleSystem;

    public event Action<Unit, Vector3Int, IReadOnlyList<Vector3Int>> BlastResolved;

    public AreaEffectSystem(
        GridRegistry gridRegistry,
        GridGeometry gridGeometry,
        DamageSystem damageSystem,
        ObstacleSystem obstacleSystem)
    {
        this.gridRegistry = gridRegistry;
        this.gridGeometry = gridGeometry;
        this.damageSystem = damageSystem;
        this.obstacleSystem = obstacleSystem;
    }

    public List<Vector3Int> GetAffectedTiles(Vector3Int origin, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        foreach (Vector3Int tile in gridGeometry.GetTilesInChebyshev(origin, radius))
        {
            if (gridRegistry.IsValidTile(tile))
            {
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    public void Execute(Unit source, Vector3Int origin, int radius, int damage, bool destroyCover, bool notifyPresentation = true)
    {
        List<Vector3Int> tiles = GetAffectedTiles(origin, radius);
        if (notifyPresentation)
        {
            BlastResolved?.Invoke(source, origin, tiles);
        }

        foreach (Vector3Int tile in tiles)
        {
            if (destroyCover)
            {
                obstacleSystem.DestroyCover(tile);
            }

            if (damage <= 0)
            {
                continue;
            }

            if (gridRegistry.GetOccupant(tile) is not Unit occupant || occupant.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            damageSystem.ApplyDamage(new AttackResult
            {
                Source = source,
                Target = occupant,
                Hit = true,
                FinalDamage = damage
            });
        }
    }
}
