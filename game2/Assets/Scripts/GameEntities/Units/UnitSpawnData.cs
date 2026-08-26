using System.Collections.Generic;

public class UnitSpawnData
{
    public UnitDefinition Definition;

    public int MaxHealth;
    public int Vision;
    public int Initiative;
    public int MovementRange;

    public WeaponDefinition Weapon;
    public List<AugmentationDefinition> Augmentations = new List<AugmentationDefinition>();
    public List<EquipmentDefinition> Equipments = new List<EquipmentDefinition>();
    public List<ConsumableDefinition> Consumables = new List<ConsumableDefinition>();

    public UnitProgressionData ProgressionData;

    public string Name;
}
