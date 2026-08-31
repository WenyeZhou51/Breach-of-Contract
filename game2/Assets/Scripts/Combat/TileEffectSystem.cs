using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Applies, ticks, and queries combat tile effects (smoke, burn, and any
/// future TileEffectDefinition). Does not own occupant status — burning
/// units go through BurnSystem.
/// </summary>
public class TileEffectSystem
{
    private readonly TileEffectRegistry registry;
    private readonly GridRegistry gridRegistry;
    private readonly GridGeometry gridGeometry;
    private readonly BurnSystem burnSystem;

    public event Action<Unit, Vector3Int, IReadOnlyList<Vector3Int>, TileEffectDefinition> EffectApplied;
    public event Action<Vector3Int, TileEffectDefinition> EffectRemoved;
    public event Action EffectsChanged;

    public TileEffectSystem(
        TileEffectRegistry registry,
        GridRegistry gridRegistry,
        GridGeometry gridGeometry,
        BurnSystem burnSystem)
    {
        this.registry = registry;
        this.gridRegistry = gridRegistry;
        this.gridGeometry = gridGeometry;
        this.burnSystem = burnSystem;
    }

    public List<Vector3Int> GetAffectedTiles(Vector3Int origin, int radius)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();
        foreach (Vector3Int tile in gridGeometry.GetTilesInChebyshev(origin, Mathf.Max(0, radius)))
        {
            if (gridRegistry.IsValidTile(tile))
            {
                tiles.Add(tile);
            }
        }

        return tiles;
    }

    public void Apply(Unit source, Vector3Int origin, int radius, TileEffectDefinition definition)
    {
        if (definition == null)
        {
            return;
        }

        Apply(source, origin, GetAffectedTiles(origin, radius), definition);
    }

    public void Apply(
        Unit source,
        Vector3Int origin,
        IReadOnlyList<Vector3Int> tiles,
        TileEffectDefinition definition)
    {
        if (definition == null || tiles == null)
        {
            return;
        }

        int duration = Mathf.Max(1, definition.DurationTurns);
        List<Vector3Int> applied = new List<Vector3Int>();

        for (int i = 0; i < tiles.Count; i++)
        {
            Vector3Int tile = tiles[i];
            if (!gridRegistry.IsValidTile(tile))
            {
                continue;
            }

            TileEffectData existing = Find(tile, definition);
            if (existing != null)
            {
                existing.Refresh(duration);
            }
            else
            {
                registry.Add(tile, new TileEffectData(definition, duration));
            }

            applied.Add(tile);
            if (definition.AppliesBurning)
            {
                IgniteOccupant(tile, source);
            }
        }

        if (applied.Count == 0)
        {
            return;
        }

        EffectApplied?.Invoke(source, origin, applied, definition);
        EffectsChanged?.Invoke();
    }

    public void TickRound()
    {
        List<(Vector3Int tile, TileEffectData effect)> expired = new List<(Vector3Int, TileEffectData)>();

        foreach (KeyValuePair<Vector3Int, List<TileEffectData>> entry in registry.GetAll())
        {
            for (int i = 0; i < entry.Value.Count; i++)
            {
                TileEffectData effect = entry.Value[i];
                if (effect.Tick())
                {
                    expired.Add((entry.Key, effect));
                }
            }
        }

        for (int i = 0; i < expired.Count; i++)
        {
            registry.Remove(expired[i].tile, expired[i].effect);
            EffectRemoved?.Invoke(expired[i].tile, expired[i].effect.Definition);
        }

        if (expired.Count > 0)
        {
            EffectsChanged?.Invoke();
        }
    }

    public void HandleUnitEntered(Vector3Int from, Vector3Int to, Unit mover)
    {
        if (mover == null)
        {
            return;
        }

        IReadOnlyList<TileEffectData> effects = registry.GetEffects(to);
        for (int i = 0; i < effects.Count; i++)
        {
            TileEffectDefinition definition = effects[i].Definition;
            if (definition != null && definition.AppliesBurning)
            {
                burnSystem.Ignite(mover);
            }
        }
    }

    public int GetWeaponRangeCap(Vector3Int tile)
    {
        int cap = 0;
        IReadOnlyList<TileEffectData> effects = registry.GetEffects(tile);
        for (int i = 0; i < effects.Count; i++)
        {
            TileEffectDefinition definition = effects[i].Definition;
            if (definition == null || definition.WeaponRangeCap <= 0)
            {
                continue;
            }

            cap = cap <= 0
                ? definition.WeaponRangeCap
                : Mathf.Min(cap, definition.WeaponRangeCap);
        }

        return cap;
    }

    public int GetWeaponRange(Unit unit)
    {
        if (unit == null || unit.EquippedWeapon == null)
        {
            return 1;
        }

        int weapon = unit.EquippedWeapon.MaxRange;
        int cap = GetWeaponRangeCap(unit.GridPos);
        return cap > 0 ? Mathf.Min(weapon, cap) : weapon;
    }

    public bool IsAvoidedByEnemies(Vector3Int tile)
    {
        IReadOnlyList<TileEffectData> effects = registry.GetEffects(tile);
        for (int i = 0; i < effects.Count; i++)
        {
            TileEffectDefinition definition = effects[i].Definition;
            if (definition != null && definition.AvoidedByEnemies)
            {
                return true;
            }
        }

        return false;
    }

    public bool PathTouchesAvoided(IReadOnlyList<Vector3Int> path, Vector3Int start)
    {
        if (path == null)
        {
            return false;
        }

        for (int i = 0; i < path.Count; i++)
        {
            if (path[i] == start)
            {
                continue;
            }

            if (IsAvoidedByEnemies(path[i]))
            {
                return true;
            }
        }

        return false;
    }

    public Color GetOverlayColor(Vector3Int tile)
    {
        IReadOnlyList<TileEffectData> effects = registry.GetEffects(tile);
        if (effects.Count == 0)
        {
            return Color.clear;
        }

        Color mix = Color.clear;
        int count = 0;
        for (int i = 0; i < effects.Count; i++)
        {
            TileEffectDefinition definition = effects[i].Definition;
            if (definition == null)
            {
                continue;
            }

            mix += definition.OverlayColor;
            count++;
        }

        return count > 0 ? mix / count : Color.clear;
    }

    public IReadOnlyCollection<Vector3Int> GetActiveTiles()
    {
        return registry.GetAffectedTiles();
    }

    public IReadOnlyList<TileEffectData> GetEffects(Vector3Int tile)
    {
        return registry.GetEffects(tile);
    }

    public void Clear()
    {
        List<(Vector3Int tile, TileEffectDefinition definition)> snapshot =
            new List<(Vector3Int, TileEffectDefinition)>();

        foreach (KeyValuePair<Vector3Int, List<TileEffectData>> entry in registry.GetAll())
        {
            for (int i = 0; i < entry.Value.Count; i++)
            {
                snapshot.Add((entry.Key, entry.Value[i].Definition));
            }
        }

        registry.Clear();
        for (int i = 0; i < snapshot.Count; i++)
        {
            EffectRemoved?.Invoke(snapshot[i].tile, snapshot[i].definition);
        }

        if (snapshot.Count > 0)
        {
            EffectsChanged?.Invoke();
        }
    }

    private TileEffectData Find(Vector3Int tile, TileEffectDefinition definition)
    {
        IReadOnlyList<TileEffectData> effects = registry.GetEffects(tile);
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i].Definition == definition)
            {
                return effects[i];
            }
        }

        return null;
    }

    private void IgniteOccupant(Vector3Int tile, Unit source)
    {
        if (gridRegistry.GetOccupant(tile) is Unit occupant &&
            occupant.healthComponent.CurrentHealth > 0)
        {
            burnSystem.Ignite(occupant, source);
        }
    }
}
