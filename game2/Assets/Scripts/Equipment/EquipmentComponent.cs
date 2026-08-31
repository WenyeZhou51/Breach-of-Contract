using System.Collections.Generic;

public class EquipmentComponent
{
    private readonly List<Augmentation> augmentations = new List<Augmentation>();
    private readonly List<Equipment> equipments = new List<Equipment>();

    public Weapon Weapon { get; private set; }
    public IReadOnlyList<Augmentation> Augmentations => augmentations;
    public IReadOnlyList<Equipment> Equipments => equipments;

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

    public bool HasEquipment(EquipmentDefinition definition)
    {
        if (definition == null)
        {
            return false;
        }

        for (int i = 0; i < equipments.Count; i++)
        {
            if (equipments[i] != null && equipments[i].Definition == definition)
            {
                return true;
            }
        }

        return false;
    }

    public bool HasAugmentation(AugmentationDefinition definition)
    {
        if (definition == null)
        {
            return false;
        }

        for (int i = 0; i < augmentations.Count; i++)
        {
            if (augmentations[i] != null && augmentations[i].Definition == definition)
            {
                return true;
            }
        }

        return false;
    }

    public Equipment FindEquipmentGranting(AbilityDefinition abilityDefinition)
    {
        foreach (Equipment equipment in equipments)
        {
            if (equipment.Grants(abilityDefinition))
            {
                return equipment;
            }
        }

        return null;
    }
}
