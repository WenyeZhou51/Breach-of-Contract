using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class LevelUpRewardGenerator
{
    private readonly PerkSystem perkSystem;

    public LevelUpRewardGenerator(PerkSystem perkSystem)
    {
        this.perkSystem = perkSystem;
    }

    public PendingLevelUp GeneratePendingLevelUp(UnitProgressionData data, int level)
    {
        List<PerkDefinition> choices = perkSystem.GenerateChoices(data, level);

        return new PendingLevelUp(level, choices);
    }
}
