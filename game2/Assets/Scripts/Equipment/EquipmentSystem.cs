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
        ApplyList(spawnData.Consumables, def => AddConsumable(unit, def));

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

    public void AttachAugmentation(Unit unit, AugmentationDefinition definition)
    {
        if (unit == null || definition == null)
        {
            return;
        }

        unit.Loadout.AddAugmentation(new Augmentation(definition));
        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
    }

    public Equipment Equip(Unit unit, EquipmentDefinition definition)
    {
        if (unit == null || definition == null)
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

        if (!Unequip(from, equipment))
        {
            return false;
        }

        to.Loadout.AddEquipment(equipment);
        to.RebuildAbilities();
        LoadoutChanged?.Invoke(to);
        return true;
    }

    public Consumable AddConsumable(Unit unit, ConsumableDefinition definition)
    {
        if (unit == null || definition == null)
        {
            return null;
        }

        Consumable consumable = new Consumable(definition);
        unit.Loadout.AddConsumable(consumable);
        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
        return consumable;
    }

    public bool ConsumeGranting(Unit unit, AbilityDefinition abilityDefinition)
    {
        if (unit == null || abilityDefinition == null)
        {
            return false;
        }

        Consumable consumable = unit.Loadout.FindConsumableGranting(abilityDefinition);
        if (consumable == null || !consumable.ConsumeCharge())
        {
            return false;
        }

        if (consumable.Charges <= 0)
        {
            unit.Loadout.RemoveConsumable(consumable);
        }

        unit.RebuildAbilities();
        LoadoutChanged?.Invoke(unit);
        return true;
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
