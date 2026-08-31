using System.Collections.Generic;
using UnityEngine;

public class TileEffectRegistry
{
    private readonly Dictionary<Vector3Int, List<TileEffectData>> effects =
        new Dictionary<Vector3Int, List<TileEffectData>>();

    public void Add(Vector3Int tile, TileEffectData effect)
    {
        if (effect == null)
        {
            return;
        }

        if (!effects.TryGetValue(tile, out List<TileEffectData> list))
        {
            list = new List<TileEffectData>();
            effects[tile] = list;
        }

        list.Add(effect);
    }

    public bool Remove(Vector3Int tile, TileEffectData effect)
    {
        if (!effects.TryGetValue(tile, out List<TileEffectData> list))
        {
            return false;
        }

        bool removed = list.Remove(effect);
        if (list.Count == 0)
        {
            effects.Remove(tile);
        }

        return removed;
    }

    public IReadOnlyList<TileEffectData> GetEffects(Vector3Int tile)
    {
        return effects.TryGetValue(tile, out List<TileEffectData> list)
            ? list
            : System.Array.Empty<TileEffectData>();
    }

    public IEnumerable<KeyValuePair<Vector3Int, List<TileEffectData>>> GetAll()
    {
        return effects;
    }

    public IReadOnlyCollection<Vector3Int> GetAffectedTiles()
    {
        return effects.Keys;
    }

    public bool HasAny(Vector3Int tile)
    {
        return effects.TryGetValue(tile, out List<TileEffectData> list) && list.Count > 0;
    }

    public void Clear()
    {
        effects.Clear();
    }
}
