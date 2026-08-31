using System;
using System.Collections.Generic;

public class EquipmentSystem
{
    public event Action<Unit> LoadoutChanged;

    public void ApplySpawnLoadout(Unit unit, UnitSpawnData spawnData)
    {
        if (unit == null || spawnData == null)
        {
            return;
        }

        if (spawnData.Weapon != null)
        {
            EquipWeapon(unit, spawnData.Weapon);
        }

        ApplyList(spawnData.Augmentations, def => AttachAugmentation(unit, def));
        ApplyList(spawnData.Equipments, def => Equip(unit, def));

        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
    }

    public void EquipWeapon(Unit unit, WeaponDefinition weaponDefinition)
    {
        if (unit == null || weaponDefinition == null)
        {
            return;
        }

        unit.Loadout.SetWeapon(new Weapon(weaponDefinition));
        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
    }

    public void AttachAugmentation(Unit unit, AugmentationDefinition definition, bool ignoreCapacity = false)
    {
        if (unit == null ||
            definition == null ||
            unit.Loadout == null ||
            unit.Loadout.HasAugmentation(definition) ||
            (!ignoreCapacity && !HasCapacity(unit)))
        {
            return;
        }

        unit.Loadout.AddAugmentation(new Augmentation(definition));
        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
    }

    public Equipment Equip(Unit unit, EquipmentDefinition definition, bool ignoreCapacity = false)
    {
        if (unit == null ||
            definition == null ||
            unit.Loadout == null ||
            unit.Loadout.HasEquipment(definition) ||
            (!ignoreCapacity && !HasCapacity(unit)))
        {
            return null;
        }

        Equipment equipment = new Equipment(definition);
        unit.Loadout.AddEquipment(equipment);
        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
        return equipment;
    }

    public bool Unequip(Unit unit, Equipment equipment)
    {
        if (unit == null || equipment == null || !unit.Loadout.RemoveEquipment(equipment))
        {
            return false;
        }

        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
        return true;
    }

    public bool Transfer(Unit from, Unit to, Equipment equipment)
    {
        if (from == null || to == null || equipment == null || from == to)
        {
            return false;
        }

        if (!HasCapacity(to))
        {
            return false;
        }

        if (!Unequip(from, equipment))
        {
            return false;
        }

        to.Loadout.AddEquipment(equipment);
        to.RebuildAbilities();
        LoadoutChanged?.Invoke(to);
        return true;
    }

    public bool HasRemainingUse(Unit unit, AbilityDefinition abilityDefinition)
    {
        Equipment equipment = FindGranting(unit, abilityDefinition);
        return equipment != null && equipment.HasRemainingUse;
    }

    public bool SpendUseGranting(Unit unit, AbilityDefinition abilityDefinition)
    {
        Equipment equipment = FindGranting(unit, abilityDefinition);
        if (equipment == null || !equipment.SpendUse())
        {
            return false;
        }

        LoadoutChanged?.Invoke(unit);
        return true;
    }

    public bool HasCapacity(Unit unit)
    {
        return unit != null && unit.UsedCapacity < unit.Capacity;
    }

    private static Equipment FindGranting(Unit unit, AbilityDefinition abilityDefinition)
    {
        if (unit == null || unit.Loadout == null || abilityDefinition == null)
        {
            return null;
        }

        return unit.Loadout.FindEquipmentGranting(abilityDefinition);
    }

    private static void ApplyList<T>(IReadOnlyList<T> items, Action<T> apply)
    {
        if (items == null)
        {
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            apply(items[i]);
        }
    }
}
