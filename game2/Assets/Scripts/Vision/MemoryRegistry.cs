using System.Collections.Generic;
using UnityEngine;

public class MemoryRegistry
{
    private readonly Dictionary<Team, Dictionary<Vector3Int, TileMemory>> rememberedTiles = new Dictionary<Team, Dictionary<Vector3Int, TileMemory>>();

    public void UpdateMemory(Team team, Vector3Int tile, TileData tileData)
    {
        if (!rememberedTiles.TryGetValue(team, out Dictionary<Vector3Int, TileMemory> dict))
        {
            dict = new Dictionary<Vector3Int, TileMemory>();
            rememberedTiles[team] = dict;
        }

        rememberedTiles[team][tile] = new TileMemory
        {
            Obstacle = tileData.Obstacle
        };
    }

    public bool HasSeen(Team team, Vector3Int tile)
    {
        return rememberedTiles.ContainsKey(team) && rememberedTiles[team].ContainsKey(tile);
    }

    public void Clear(Team team)
    {
        if (rememberedTiles.TryGetValue(team, out Dictionary<Vector3Int, TileMemory> dict))
        {
            dict.Clear();
        }
    }
}
