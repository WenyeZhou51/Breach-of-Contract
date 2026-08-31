using System.Collections.Generic;

public class UnitSpawnData
{
    public UnitDefinition Definition;

    public int MaxHealth;
    public int CurrentHealth;
    public int Vision;
    public int Initiative;
    public int MovementRange;

    public WeaponDefinition Weapon;
    public List<AugmentationDefinition> Augmentations = new List<AugmentationDefinition>();
    public List<EquipmentDefinition> Equipments = new List<EquipmentDefinition>();
    public List<QuirkDefinition> Quirks = new List<QuirkDefinition>();
    public int Capacity;
    public bool IsDecoy;

    public UnitProgressionData ProgressionData;

    public string Name;

    /// <summary>
    /// Links a spawned unit back to the campaign roster member it came from, so
    /// RosterSnapshotSystem can write combat results onto the right record.
    /// </summary>
    public string RosterId;
}
