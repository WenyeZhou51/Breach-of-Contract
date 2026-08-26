using System;
using System.Collections.Generic;
using UnityEngine;

public class RunManager
{
    private readonly GameStateManager gameStateManager;
    private readonly RunGenerator runGenerator;
    private readonly MapGenerator mapGenerator;
    private readonly GridRegistry gridRegistry;
    private readonly ChunkManager chunkManager;
    private readonly UnitManager unitManager;
    private readonly PlayerRoster playerRoster;
    private readonly CombatManager combatManager;
    private readonly RewardManager rewardManager;

    public event Action<ChunkNode> OnFightMapLoaded;

    public RunManager(
        GameStateManager gameStateManager,
        RunGenerator runGenerator,
        MapGenerator mapGenerator,
        GridRegistry gridRegistry,
        ChunkManager chunkManager,
        UnitManager unitManager,
        PlayerRoster playerRoster,
        CombatManager combatManager,
        RewardManager rewardManager)
    {
        this.gameStateManager = gameStateManager;
        this.runGenerator = runGenerator;
        this.mapGenerator = mapGenerator;
        this.gridRegistry = gridRegistry;
        this.chunkManager = chunkManager;
        this.unitManager = unitManager;
        this.playerRoster = playerRoster;
        this.combatManager = combatManager;
        this.rewardManager = rewardManager;
    }

    public void StartRun(IReadOnlyList<UnitSpawnData> roster)
    {
        ChunkNode fight = LoadNewFight();
        List<Vector3Int> spawns = mapGenerator.FindPlayerSpawnPositions(gridRegistry, fight, roster.Count);
        unitManager.SpawnStartingRoster(roster, spawns);

        combatManager.StartCombat(fight);
        gameStateManager.ChangeState(GameState.Combat);
    }

    public void OnCombatComplete()
    {
        gameStateManager.ChangeState(GameState.Reward);
        rewardManager.StartReward();
    }

    public void OnRewardComplete()
    {
        StartNextFight();
    }

    private void StartNextFight()
    {
        foreach (Unit unit in playerRoster.Roster)
        {
            unitManager.DetachFromGrid(unit);
        }

        ChunkNode fight = LoadNewFight();
        List<Vector3Int> spawns = mapGenerator.FindPlayerSpawnPositions(gridRegistry, fight, playerRoster.Roster.Count);
        unitManager.RelocateRoster(playerRoster.Roster, spawns);

        combatManager.StartCombat(fight);
        gameStateManager.ChangeState(GameState.Combat);
    }

    private ChunkNode LoadNewFight()
    {
        ChunkNode fight = runGenerator.GenerateFight();
        chunkManager.LoadIsolatedMap(fight);
        OnFightMapLoaded?.Invoke(fight);
        return fight;
    }
}
