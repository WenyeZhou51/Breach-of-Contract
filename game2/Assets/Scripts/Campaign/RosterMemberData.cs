using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A character as the campaign remembers them between contracts. Live combat
/// state lives on Unit; this is the record that survives scene loads.
/// </summary>
public class RosterMemberData
{
    public string Id;
    public UnitDefinition Definition;
    public string Name;

    public int BaseMaxHealth;
    public int CurrentHealth;
    public int Vision;
    public int Initiative;
    public int BaseMovementRange;
    public int Capacity;
    public int Experience;
    public int Level = 1;

    public WeaponDefinition Weapon;

    public readonly List<AugmentationDefinition> Augmentations = new List<AugmentationDefinition>();
    public readonly List<EquipmentDefinition> Equipment = new List<EquipmentDefinition>();
    public readonly List<QuirkDefinition> Quirks = new List<QuirkDefinition>();

    public UnitProgressionData Progression;

    public int LevelBonus => Mathf.Max(0, Level - 1);
    public int MaxHealth => Mathf.Max(1, BaseMaxHealth + LevelBonus + SumQuirkMaxHealth());
    public int MovementRange => Mathf.Max(1, BaseMovementRange + LevelBonus + SumQuirkMovement());

    public bool IsAlive => CurrentHealth > 0;
    public bool IsWounded => CurrentHealth < MaxHealth;

    public int UsedCapacity => (Weapon != null ? 1 : 0) + Augmentations.Count + Equipment.Count;
    public bool HasFreeCapacity => UsedCapacity < Capacity;

    public bool HasEquipment(EquipmentDefinition definition)
    {
        return definition != null && Equipment.Contains(definition);
    }

    public bool HasAugmentation(AugmentationDefinition definition)
    {
        return definition != null && Augmentations.Contains(definition);
    }

    public void ClampHealth()
    {
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0, MaxHealth);
    }

    private int SumQuirkMaxHealth()
    {
        int total = 0;
        for (int i = 0; i < Quirks.Count; i++)
        {
            if (Quirks[i] != null)
            {
                total += Quirks[i].MaxHealthModifier;
            }
        }

        return total;
    }

    private int SumQuirkMovement()
    {
        int total = 0;
        for (int i = 0; i < Quirks.Count; i++)
        {
            if (Quirks[i] != null)
            {
                total += Quirks[i].MovementModifier;
            }
        }

        return total;
    }
}
