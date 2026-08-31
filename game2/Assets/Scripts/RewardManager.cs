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
    }

    public void CompleteReward()
    {
        OnRewardComplete?.Invoke();
    } 

    public void HandleLevelUp(Unit unit, int level)
    {
        
    }
}
