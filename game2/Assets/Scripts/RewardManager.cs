using System;
using UnityEngine;

public class RewardManager
{
    private readonly UnitProgressionSystem unitProgressionSystem;
    private readonly PlayerRoster playerRoster;
    private readonly LevelUpRewardGenerator levelUpRewardGenerator;
    private readonly PerkSystem perkSystem;

    public RewardManager(
        UnitProgressionSystem unitProgressionSystem,
        PlayerRoster playerRoster, 
        LevelUpRewardGenerator levelUpRewardGenerator,
        PerkSystem perkSystem)
    {
        this.unitProgressionSystem = unitProgressionSystem;
        this.playerRoster = playerRoster;
        this.levelUpRewardGenerator = levelUpRewardGenerator;
        this.perkSystem = perkSystem;
    }

    public event Action OnRewardComplete;

    public void StartReward()
    {
        foreach (Unit unit in playerRoster.Roster)
        {
            // if unit is alive
            unitProgressionSystem.AwardEncounterPoints(unit);
        }

        unitProgressionSystem.AwardUnallocatedPoints();
    }

    public void CompleteReward()
    {
        OnRewardComplete?.Invoke();
    } 

    public void HandleLevelUp(Unit unit, int level)
    {
        
    }
}
