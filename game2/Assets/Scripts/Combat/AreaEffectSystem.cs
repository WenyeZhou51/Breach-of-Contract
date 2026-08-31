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

    public List<Vector3Int> GetCardinalCross(Vector3Int origin)
    {
        Vector3Int[] offsets =
        {
            Vector3Int.zero,
            new Vector3Int(1, 0, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(0, 1, 0),
            new Vector3Int(0, -1, 0)
        };

        List<Vector3Int> tiles = new List<Vector3Int>();
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector3Int tile = origin + offsets[i];
            if (gridRegistry.IsValidTile(tile))
            {
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    public void Execute(
        Unit source,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        int damage,
        bool destroyCover,
        bool notifyPresentation = true)
    {
        if (tiles == null)
        {
            return;
        }

        if (notifyPresentation)
        {
            BlastResolved?.Invoke(source, origin, tiles);
        }

        for (int i = 0; i < tiles.Count; i++)
        {
            Vector3Int tile = tiles[i];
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

    public void Execute(Unit source, Vector3Int origin, int radius, int damage, bool destroyCover, bool notifyPresentation = true)
    {
        Execute(source, origin, GetAffectedTiles(origin, radius), damage, destroyCover, notifyPresentation);
    }
}
