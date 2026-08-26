using System;
using System.Collections.Generic;
using UnityEngine;

public class VisionSystem
{
    private readonly GridRegistry gridRegistry;
    private readonly LOSSystem losSystem;
    private readonly GridGeometry gridGeometry;
    private readonly VisionRegistry visionRegistry;
    private readonly UnitRegistry unitRegistry;
    private readonly MemoryRegistry memoryRegistry;

    public event Action OnPlayerVisionUpdate;

    public bool FogOfWarEnabled { get; set; } = false;

    public VisionSystem(
        GridRegistry gridRegistry, 
        LOSSystem losSystem, 
        GridGeometry gridGeometry,
        VisionRegistry visionRegistry,
        UnitRegistry unitRegistry,
        MemoryRegistry memoryRegistry)
    {
        this.gridRegistry = gridRegistry;
        this.losSystem = losSystem;
        this.gridGeometry = gridGeometry;
        this.visionRegistry = visionRegistry;
        this.unitRegistry = unitRegistry;
        this.memoryRegistry = memoryRegistry;
    }

    private void ComputeTeamVision(Team team) // cache tiles to optimise
    {
        visionRegistry.ClearVisible(team);

        if (!FogOfWarEnabled)
        {
            RevealAllTiles(team);
            OnPlayerVisionUpdate?.Invoke();
            return;
        }

        foreach (Unit unit in unitRegistry.GetUnitsInTeam(team))
        {
            foreach (Vector3Int tile in gridGeometry.GetTilesInRange(unit.GridPos, unit.Vision))
            {
                if (!gridRegistry.IsValidTile(tile))
                {
                    continue;
                }

                if (!losSystem.HasLineOfSight(unit.GridPos, tile))
                {
                    continue;
                }

                bool hasData = gridRegistry.TryGetTile(tile, out TileData tileData);
                
                if(!hasData)
                {
                    Debug.LogWarning($"Tile data not found for tile {tile} when updating memory");
                    continue;
                }

                visionRegistry.AddVisibleTile(team, tile);
                memoryRegistry.UpdateMemory(team, tile, tileData);
            }
        }

        if (team == Team.Player) // temp
        {
            OnPlayerVisionUpdate?.Invoke();
        }
    }

    public void OnUnitMoved(Vector3Int oldPos, Vector3Int newPos, Unit unit)
    {
        ComputeTeamVision(unit.Team);
    }

    public void OnUnitSpawned(Unit unit)
    {
        ComputeTeamVision(unit.Team);
    }

    public void OnChunkLoaded()
    {
        ComputeTeamVision(Team.Player);
    }

    public void RefreshTeamVision(Team team)
    {
        ComputeTeamVision(team);
    }

    private void RevealAllTiles(Team team)
    {
        foreach (Vector3Int tile in gridRegistry.GetAllTilePositions())
        {
            if (!gridRegistry.TryGetTile(tile, out TileData tileData))
            {
                continue;
            }

            visionRegistry.AddVisibleTile(team, tile);
            memoryRegistry.UpdateMemory(team, tile, tileData);
        }
    }

    public void OnMapUnloaded()
    {
        foreach (Team team in System.Enum.GetValues(typeof(Team)))
        {
            visionRegistry.ClearAll(team);
            memoryRegistry.Clear(team);
        }
    }
}
