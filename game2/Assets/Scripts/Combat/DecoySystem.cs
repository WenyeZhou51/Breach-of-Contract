using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks M-beacon clones. Spawn is requested here; UnitManager creates the
/// unit. Clones expire at the next round start.
/// </summary>
public class DecoySystem
{
    private readonly GridRegistry gridRegistry;
    private readonly List<Unit> decoys = new List<Unit>();

    public event Action<Unit, Vector3Int> DecoyRequested;
    public event Action<Unit> DecoyExpired;

    public DecoySystem(GridRegistry gridRegistry)
    {
        this.gridRegistry = gridRegistry;
    }

    public bool CanPlace(Vector3Int tile)
    {
        if (gridRegistry == null || !gridRegistry.IsValidTile(tile))
        {
            return false;
        }

        return gridRegistry.TryGetTile(tile, out TileData tileData) && !tileData.BlocksMovement;
    }

    public bool TryRequest(Unit source, Vector3Int tile)
    {
        if (source == null || !CanPlace(tile))
        {
            return false;
        }

        DecoyRequested?.Invoke(source, tile);
        return true;
    }

    public void Register(Unit decoy)
    {
        if (decoy != null && !decoys.Contains(decoy))
        {
            decoys.Add(decoy);
        }
    }

    public void ExpireAll()
    {
        if (decoys.Count == 0)
        {
            return;
        }

        List<Unit> dying = new List<Unit>(decoys);
        decoys.Clear();
        for (int i = 0; i < dying.Count; i++)
        {
            Unit decoy = dying[i];
            if (decoy != null && decoy.healthComponent.CurrentHealth > 0)
            {
                DecoyExpired?.Invoke(decoy);
            }
        }
    }
}
