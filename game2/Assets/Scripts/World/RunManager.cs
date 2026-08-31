using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns one contract's fight inside the Run scene: load the contracted map,
/// place the squad, start combat, then hand the outcome to the campaign.
/// </summary>
public class RunManager
{
    private readonly GameStateManager gameStateManager;
    private readonly ContractFightGenerator contractFightGenerator;
    private readonly MapGenerator mapGenerator;
    private readonly GridRegistry gridRegistry;
    private readonly ChunkManager chunkManager;
    private readonly UnitManager unitManager;
    private readonly CombatManager combatManager;
    private readonly ContractResolutionManager contractResolutionManager;

    public event Action<ChunkNode> OnFightMapLoaded;

    public RunManager(
        GameStateManager gameStateManager,
        ContractFightGenerator contractFightGenerator,
        MapGenerator mapGenerator,
        GridRegistry gridRegistry,
        ChunkManager chunkManager,
        UnitManager unitManager,
        CombatManager combatManager,
        ContractResolutionManager contractResolutionManager)
    {
        this.gameStateManager = gameStateManager;
        this.contractFightGenerator = contractFightGenerator;
        this.mapGenerator = mapGenerator;
        this.gridRegistry = gridRegistry;
        this.chunkManager = chunkManager;
        this.unitManager = unitManager;
        this.combatManager = combatManager;
        this.contractResolutionManager = contractResolutionManager;
    }

    public void StartContract(ContractDefinition contract, IReadOnlyList<UnitSpawnData> roster)
    {
        ChunkNode fight = contractFightGenerator.GenerateFight(contract);
        if (fight == null)
        {
            return;
        }

        chunkManager.LoadIsolatedMap(fight);
        OnFightMapLoaded?.Invoke(fight);

        List<Vector3Int> spawns = mapGenerator.FindPlayerSpawnPositions(gridRegistry, fight, roster.Count);
        unitManager.SpawnStartingRoster(roster, spawns);

        combatManager.StartCombat(fight);
        gameStateManager.ChangeState(GameState.Combat);
    }

    public void OnCombatComplete(bool victory)
    {
        contractResolutionManager.Resolve(victory);
    }
}
