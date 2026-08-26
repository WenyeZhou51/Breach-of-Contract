using System.Collections.Generic;

public class EquipmentComponent
{
    private readonly List<Augmentation> augmentations = new List<Augmentation>();
    private readonly List<Equipment> equipments = new List<Equipment>();
    private readonly List<Consumable> consumables = new List<Consumable>();

    public Weapon Weapon { get; private set; }
    public IReadOnlyList<Augmentation> Augmentations => augmentations;
    public IReadOnlyList<Equipment> Equipments => equipments;
    public IReadOnlyList<Consumable> Consumables => consumables;

    public void SetWeapon(Weapon weapon)
    {
        Weapon = weapon;
    }

    public void AddAugmentation(Augmentation augmentation)
    {
        if (augmentation != null)
        {
            augmentations.Add(augmentation);
        }
    }

    public void AddEquipment(Equipment equipment)
    {
        if (equipment != null)
        {
            equipments.Add(equipment);
        }
    }

    public bool RemoveEquipment(Equipment equipment)
    {
        return equipment != null && equipments.Remove(equipment);
    }

    public void AddConsumable(Consumable consumable)
    {
        if (consumable != null)
        {
            consumables.Add(consumable);
        }
    }

    public bool RemoveConsumable(Consumable consumable)
    {
        return consumable != null && consumables.Remove(consumable);
    }

    public Consumable FindConsumableGranting(AbilityDefinition abilityDefinition)
    {
        foreach (Consumable consumable in consumables)
        {
            if (consumable.Grants(abilityDefinition))
            {
                return consumable;
            }
        }

        return null;
    }
}
