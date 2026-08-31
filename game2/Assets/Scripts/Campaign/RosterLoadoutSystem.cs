using System;

/// <summary>
/// The only mutator for a roster member's gear while the squad is in town.
/// EquipmentSystem owns the same job for live units during combat.
/// </summary>
public class RosterLoadoutSystem
{
    private readonly CampaignRegistry campaignRegistry;

    public event Action LoadoutChanged;

    public RosterLoadoutSystem(CampaignRegistry campaignRegistry)
    {
        this.campaignRegistry = campaignRegistry;
    }

    public bool CanGiveWeapon(RosterMemberData member, WeaponDefinition definition)
    {
        return member != null &&
            definition != null &&
            member.IsAlive &&
            member.Weapon != definition &&
            (member.Weapon != null || member.HasFreeCapacity);
    }

    public bool GiveWeapon(RosterMemberData member, WeaponDefinition definition)
    {
        if (!CanGiveWeapon(member, definition))
        {
            return false;
        }

        member.Weapon = definition;
        Notify();
        return true;
    }

    public bool CanGiveEquipment(RosterMemberData member, EquipmentDefinition definition)
    {
        return member != null &&
            definition != null &&
            member.IsAlive &&
            !member.HasEquipment(definition) &&
            member.HasFreeCapacity;
    }

    public bool CanGiveAugmentation(RosterMemberData member, AugmentationDefinition definition)
    {
        return member != null &&
            definition != null &&
            member.IsAlive &&
            !member.HasAugmentation(definition) &&
            member.HasFreeCapacity;
    }

    public bool GiveAugmentation(RosterMemberData member, AugmentationDefinition definition)
    {
        if (!CanGiveAugmentation(member, definition))
        {
            return false;
        }

        member.Augmentations.Add(definition);
        Notify();
        return true;
    }

    public bool GiveEquipment(RosterMemberData member, EquipmentDefinition definition)
    {
        if (!CanGiveEquipment(member, definition))
        {
            return false;
        }

        member.Equipment.Add(definition);
        Notify();
        return true;
    }

    public bool TakeEquipment(RosterMemberData member, EquipmentDefinition definition)
    {
        if (member == null || definition == null || !member.Equipment.Remove(definition))
        {
            return false;
        }

        Notify();
        return true;
    }

    public bool CanTransfer(RosterMemberData from, RosterMemberData to, EquipmentDefinition definition)
    {
        return from != null &&
            to != null &&
            from != to &&
            from.HasEquipment(definition) &&
            CanGiveEquipment(to, definition);
    }

    public bool Transfer(RosterMemberData from, RosterMemberData to, EquipmentDefinition definition)
    {
        if (!CanTransfer(from, to, definition))
        {
            return false;
        }

        from.Equipment.Remove(definition);
        to.Equipment.Add(definition);
        Notify();
        return true;
    }

    private void Notify()
    {
        LoadoutChanged?.Invoke();
        campaignRegistry.NotifyRosterChanged();
    }
}
