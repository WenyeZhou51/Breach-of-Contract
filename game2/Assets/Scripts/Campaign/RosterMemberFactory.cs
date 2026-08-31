using System;
using System.Collections.Generic;

/// <summary>
/// Converts between the campaign's persistent roster records and the spawn data
/// the combat layer understands. Quirk stat modifiers are applied here, once.
/// </summary>
public class RosterMemberFactory
{
    private readonly UnitDataGenerator unitDataGenerator;

    public RosterMemberFactory(UnitDataGenerator unitDataGenerator)
    {
        this.unitDataGenerator = unitDataGenerator;
    }

    public RosterMemberData CreateMember(UnitDefinition definition)
    {
        UnitSpawnData rolled = unitDataGenerator.GenerateUnitData(definition);

        RosterMemberData member = new RosterMemberData
        {
            Id = Guid.NewGuid().ToString("N"),
            Definition = definition,
            Name = rolled.Name,
            BaseMaxHealth = rolled.MaxHealth,
            CurrentHealth = rolled.MaxHealth,
            Vision = rolled.Vision,
            Initiative = rolled.Initiative,
            BaseMovementRange = rolled.MovementRange,
            Capacity = rolled.Capacity,
            Experience = 0,
            Level = 1,
            Weapon = rolled.Weapon,
            Progression = rolled.ProgressionData
        };

        member.Augmentations.AddRange(rolled.Augmentations);
        member.Equipment.AddRange(rolled.Equipments);

        return member;
    }

    public UnitSpawnData CreateSpawnData(RosterMemberData member)
    {
        UnitSpawnData spawnData = new UnitSpawnData
        {
            Definition = member.Definition,
            Name = member.Name,
            RosterId = member.Id,
            MaxHealth = member.MaxHealth,
            CurrentHealth = member.CurrentHealth,
            Vision = member.Vision,
            Initiative = member.Initiative,
            MovementRange = member.MovementRange,
            Capacity = member.Capacity,
            Weapon = member.Weapon,
            ProgressionData = member.Progression,
            Augmentations = new List<AugmentationDefinition>(member.Augmentations),
            Equipments = new List<EquipmentDefinition>(member.Equipment),
            Quirks = new List<QuirkDefinition>(member.Quirks)
        };

        return spawnData;
    }
}
