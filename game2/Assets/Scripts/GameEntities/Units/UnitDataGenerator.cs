using System.Collections.Generic;
using UnityEngine;

public class UnitDataGenerator
{
    private readonly LevelUpRewardGenerator levelUpRewardGenerator;
    private readonly UnitNameGenerator unitNameGenerator;

    public UnitDataGenerator(LevelUpRewardGenerator levelUpRewardGenerator, UnitNameGenerator unitNameGenerator)
    {
        this.levelUpRewardGenerator = levelUpRewardGenerator;
        this.unitNameGenerator = unitNameGenerator;
    }

    public UnitSpawnData GenerateUnitData(UnitDefinition unitClass)
    {
        UnitProgressionData progressionData = new UnitProgressionData();

        progressionData.PendingLevelUps.Add(levelUpRewardGenerator.GeneratePendingLevelUp(progressionData, 1));

        int maxHealth = unitClass.MaxHealth.Roll();

        return new UnitSpawnData
        {
            Definition = unitClass,
            Name = unitNameGenerator.GenerateName(),
            MaxHealth = maxHealth,
            CurrentHealth = maxHealth,
            Vision = unitClass.Vision.Roll(),
            Initiative = unitClass.Initiative.Roll(),
            MovementRange = unitClass.MovementRange.Roll(),
            Weapon = unitClass.StartingWeaponDef,
            Augmentations = CopyList(unitClass.StartingAugmentations),
            Equipments = CopyList(unitClass.StartingEquipment),
            Capacity = unitClass.Capacity > 0 ? unitClass.Capacity : 3,
            ProgressionData = progressionData
        };
    }

    private static List<T> CopyList<T>(List<T> source)
    {
        return source != null ? new List<T>(source) : new List<T>();
    }
}
