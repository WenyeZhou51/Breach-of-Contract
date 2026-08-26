using System.Collections.Generic;
using UnityEngine;

public class StartingRosterGenerator
{
    private readonly UnitClassLibrary unitClassLibrary;
    private readonly UnitDataGenerator unitDataGenerator;
    private readonly EquipmentDefinition startingBootEquipment;
    private readonly ConsumableDefinition startingGrenadeConsumable;

    public StartingRosterGenerator(
        UnitClassLibrary unitClassLibrary,
        UnitDataGenerator unitDataGenerator,
        EquipmentDefinition startingBootEquipment,
        ConsumableDefinition startingGrenadeConsumable)
    {
        this.unitClassLibrary = unitClassLibrary;
        this.unitDataGenerator = unitDataGenerator;
        this.startingBootEquipment = startingBootEquipment;
        this.startingGrenadeConsumable = startingGrenadeConsumable;
    }

    public IReadOnlyList<UnitSpawnData> GenerateStartingRoster(int count, int classMax)
    {
        int classCount = unitClassLibrary.UnitClasses.Count;

        if (count < 4)
        {
            Debug.LogWarning("Starting roster count is less than 4.");
        }

        if (count > classCount * classMax)
        {
            Debug.LogWarning("Requested roster exceeds the maximum allowed per class.");
        }

        Dictionary<UnitDefinition, int> numGeneratedClasses = new Dictionary<UnitDefinition, int>();
        List<UnitSpawnData> roster = new List<UnitSpawnData>();

        foreach (UnitDefinition unitClass in unitClassLibrary.UnitClasses)
        {
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(unitClass);
            roster.Add(spawnData);
            numGeneratedClasses[unitClass] = 1;
        }

        while (roster.Count < count)
        {
            UnitDefinition unitClass = GetRandomEligibleClass(numGeneratedClasses, classMax);
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(unitClass);
            roster.Add(spawnData);
            numGeneratedClasses[unitClass]++;
        }

        Shuffle(roster);
        return roster;
    }

    public IReadOnlyList<UnitSpawnData> GenerateUniformRoster(UnitDefinition definition, int count)
    {
        List<UnitSpawnData> roster = new List<UnitSpawnData>();
        if (definition == null || count <= 0)
        {
            return roster;
        }

        for (int i = 0; i < count; i++)
        {
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(definition);
            GrantStartingItems(spawnData, i);
            roster.Add(spawnData);
        }

        return roster;
    }

    private void GrantStartingItems(UnitSpawnData spawnData, int rosterIndex)
    {
        if (rosterIndex == 0 && startingBootEquipment != null)
        {
            spawnData.Equipments.Add(startingBootEquipment);
        }

        if (rosterIndex == 1 && startingGrenadeConsumable != null)
        {
            spawnData.Consumables.Add(startingGrenadeConsumable);
        }
    }

    private UnitDefinition GetRandomEligibleClass(Dictionary<UnitDefinition, int> numGeneratedClasses, int classMax)
    {
        List<UnitDefinition> eligibleClasses = new List<UnitDefinition>();

        foreach (UnitDefinition unitClass in unitClassLibrary.UnitClasses)
        {
            if (numGeneratedClasses[unitClass] < classMax)
            {
                eligibleClasses.Add(unitClass);
            }
        }

        if (eligibleClasses.Count == 0)
        {
            Debug.LogWarning("No more eligible classes.");
        }

        int index = UnityEngine.Random.Range(0, eligibleClasses.Count);
        return eligibleClasses[index];
    }

    private void Shuffle(List<UnitSpawnData> roster) // extract to new script
    {
        for (int i = roster.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (roster[i], roster[j]) = (roster[j], roster[i]);
        }
    }
}
