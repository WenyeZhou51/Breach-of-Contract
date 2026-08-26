using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public class UnitProgressionSystem
{
    private readonly ProgressionDefinition progressionDefinition;
    private readonly RunProgressionRegistry runProgressionRegistry;
    private readonly LevelUpRewardGenerator levelUpRewardGenerator;

    public event Action<Unit, int> OnUnitLevelUp;

    public UnitProgressionSystem(
        ProgressionDefinition progressionDefinition, 
        RunProgressionRegistry runProgressionData,
        LevelUpRewardGenerator levelUpRewardGenerator)
    {
        this.progressionDefinition = progressionDefinition;
        this.runProgressionRegistry = runProgressionData;
        this.levelUpRewardGenerator = levelUpRewardGenerator;
    }

    public int GetLevel(Unit unit)
    {
        int points = unit.ProgressionData.ProgressionPoints;
        int totalRequired = 0;

        for (int level = 0; level < progressionDefinition.pointsPerLevel.Length; level++)
        {
            totalRequired += progressionDefinition.pointsPerLevel[level];
            if (points < totalRequired)
            {
                return level;
            }
        }

        return progressionDefinition.pointsPerLevel.Length;
    }

    public int GetRequiredPoints(Unit unit)
    {
        int level = GetLevel(unit);
        
        return progressionDefinition.pointsPerLevel[level];
    }

    public int GetPointsTowardNextLevel(Unit unit)
    {
        int points = unit.ProgressionData.ProgressionPoints;

        for (int level = 0; level < progressionDefinition.pointsPerLevel.Length; level++)
        {
            if (points < progressionDefinition.pointsPerLevel[level])
            {
                return points;
            }
            points -= progressionDefinition.pointsPerLevel[level];
        }

        return 0;
    }

    public PendingLevelUp GetAvaliableLevelUp(Unit unit)
    {
        int curentLevel = GetLevel(unit);

        if (unit.ProgressionData.PendingLevelUps.Count > 0)
        {
            return unit.ProgressionData.PendingLevelUps[0];
        }
        return null;
    }

    public void AwardEncounterPoints(Unit unit/*, EncounterType type*/)
    {
        // used for normal vs elite
        AwardPoints(unit, progressionDefinition.pointsPerEncounter);
    }

    public bool TryAllocatePoint(Unit unit)
    {
        if (!runProgressionRegistry.TrySpendUnallocatedPoints(1)) // magic number
        {
            return false;
        }

        AwardPoints(unit, 1);
        return true;
    }

    public void AwardUnallocatedPoints()
    {
        runProgressionRegistry.AddUnallocatedPoints(progressionDefinition.unallocatedPointsPerEncounter);
    }

    public void AwardPoints(Unit unit, int amount)
    {
        int prevLevel = GetLevel(unit);
        
        unit.AddProgressionPoints(amount);

        int currentLevel = GetLevel(unit);

        if (currentLevel > prevLevel)
        {
            for (int level = prevLevel + 1; level <= currentLevel; level++)
            {
                PendingLevelUp pendingLevelUp = levelUpRewardGenerator.GeneratePendingLevelUp(unit.ProgressionData, level);
                unit.AddPendingLevelUp(pendingLevelUp);
                OnUnitLevelUp?.Invoke(unit, level);
            }
        }
    }

    public ProgressionDisplayData GetDisplayData(Unit unit)
    {
        return new ProgressionDisplayData
        {
            Level = GetLevel(unit),
            CurrentPoints = GetPointsTowardNextLevel(unit),
            PointsRequired = GetRequiredPoints(unit),
            UnallocatedPoints = GetUnallocatedPoints()
        };
    }

    public int GetUnallocatedPoints()
    {
        return runProgressionRegistry.UnallocatedPoints;
    }
}
