using System;
using System.Collections.Generic;
using UnityEngine;

public class ExplosiveSystem
{
    private readonly GridGeometry gridGeometry;
    private readonly AreaEffectSystem areaEffectSystem;
    private readonly ObstacleSystem obstacleSystem;
    private readonly HashSet<Vector3Int> detonating = new HashSet<Vector3Int>();

    public event Action<Unit, Vector3Int, IReadOnlyList<Vector3Int>> BarrelDetonated;

    public ExplosiveSystem(
        GridGeometry gridGeometry,
        AreaEffectSystem areaEffectSystem,
        ObstacleSystem obstacleSystem)
    {
        this.gridGeometry = gridGeometry;
        this.areaEffectSystem = areaEffectSystem;
        this.obstacleSystem = obstacleSystem;
    }

    public List<Vector3Int> GetBlastTiles(Vector3Int pos)
    {
        if (!obstacleSystem.TryGetExplosive(pos, out ObstacleInstance barrel))
        {
            return new List<Vector3Int>();
        }

        return areaEffectSystem.GetAffectedTiles(pos, Mathf.Max(0, barrel.explosionRadius));
    }

    public bool HasExplosive(Vector3Int pos)
    {
        return obstacleSystem.IsExplosive(pos);
    }

    public void DetonateAllInArea(Unit source, Vector3Int origin, int radius)
    {
        List<Vector3Int> barrels = new List<Vector3Int>();
        foreach (Vector3Int tile in gridGeometry.GetTilesInChebyshev(origin, radius))
        {
            if (obstacleSystem.IsExplosive(tile))
            {
                barrels.Add(tile);
            }
        }

        foreach (Vector3Int tile in barrels)
        {
            Detonate(source, tile);
        }
    }

    public void Detonate(Unit source, Vector3Int pos)
    {
        if (!detonating.Add(pos) || !obstacleSystem.TryGetExplosive(pos, out ObstacleInstance barrel))
        {
            return;
        }

        int damage = Mathf.Max(0, barrel.explosionDamage);
        int radius = Mathf.Max(0, barrel.explosionRadius);
        List<Vector3Int> tiles = areaEffectSystem.GetAffectedTiles(pos, radius);

        obstacleSystem.DestroyObstacle(pos);
        BarrelDetonated?.Invoke(source, pos, tiles);

        if (damage > 0 || radius >= 0)
        {
            areaEffectSystem.Execute(source, pos, radius, damage, true, false);
        }

        detonating.Remove(pos);
        DetonateAllInArea(source, pos, radius);
    }
}
