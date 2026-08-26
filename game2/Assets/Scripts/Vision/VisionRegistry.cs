using System;
using System.Collections.Generic;
using UnityEngine;

public class VisionRegistry
{
    private readonly Dictionary<Team, HashSet<Vector3Int>> visibleTilesSets = new Dictionary<Team, HashSet<Vector3Int>>();
    private readonly Dictionary<Team, HashSet<Vector3Int>> exploredTilesSets = new Dictionary<Team, HashSet<Vector3Int>>();

    private HashSet<Vector3Int> GetVisibleSet(Team team)
    {
        if (!visibleTilesSets.TryGetValue(team, out HashSet<Vector3Int> set))
        {
            set = new HashSet<Vector3Int>();
            visibleTilesSets[team] = set;
        }

        return set;
    }

    private HashSet<Vector3Int> GetExploredSet(Team team)
    {
        if (!exploredTilesSets.TryGetValue(team, out HashSet<Vector3Int> set))
        {
            set = new HashSet<Vector3Int>();
            exploredTilesSets[team] = set;
        }

        return set;
    }

    public void AddVisibleTile(Team team, Vector3Int tile)
    {
        GetVisibleSet(team).Add(tile);
        GetExploredSet(team).Add(tile);
    }

    public void ClearVisible(Team team)
    {
        GetVisibleSet(team).Clear();
    }

    public void ClearAll(Team team)
    {
        GetVisibleSet(team).Clear();
        GetExploredSet(team).Clear();
    }

    public bool IsVisible(Team team, Vector3Int tile)
    {
        return GetVisibleSet(team).Contains(tile);
    }

    public bool IsExplored(Team team, Vector3Int tile)
    {
        return GetExploredSet(team).Contains(tile);
    }

    public IReadOnlyCollection<Vector3Int> GetVisibleTiles(Team team)
    {
        return GetVisibleSet(team);
    }
}
