using System.Collections.Generic;
using UnityEngine;

public class UnitDataGenerator
{
    private readonly LevelUpRewardGenerator levelUpRewardGenerator;

    public UnitDataGenerator(LevelUpRewardGenerator levelUpRewardGenerator)
    {
        this.levelUpRewardGenerator = levelUpRewardGenerator;
    }

    public UnitSpawnData GenerateUnitData(UnitDefinition unitClass)
    {
        UnitProgressionData progressionData = new UnitProgressionData();

        progressionData.PendingLevelUps.Add(levelUpRewardGenerator.GeneratePendingLevelUp(progressionData, 1));

        return new UnitSpawnData
        {
            Definition = unitClass,
            Name = GenerateRandomName(),
            MaxHealth = unitClass.MaxHealth.Roll(),
            Vision = unitClass.Vision.Roll(),
            Initiative = unitClass.Initiative.Roll(),
            MovementRange = unitClass.MovementRange.Roll(),
            Weapon = unitClass.StartingWeaponDef,
            Augmentations = CopyList(unitClass.StartingAugmentations),
            Equipments = CopyList(unitClass.StartingEquipment),
            Consumables = CopyList(unitClass.StartingConsumables),
            ProgressionData = progressionData
        };
    }

    private static List<T> CopyList<T>(List<T> source)
    {
        return source != null ? new List<T>(source) : new List<T>();
    }

    private string GenerateRandomName() // extract to new script
    {
        return "RandName"; // temp
    }
}
