using System;
using System.Collections.Generic;

/// <summary>
/// Combat-side augmentation rules. Shop and roster attach the assets;
/// systems query this for Flight, Crits, Armor, knockback, and on-kill heal.
/// </summary>
public class AugmentationSystem
{
    private readonly UnitRegistry unitRegistry;

    public event Action<Unit, int> AllyHealed;

    public AugmentationSystem(UnitRegistry unitRegistry)
    {
        this.unitRegistry = unitRegistry;
    }

    public bool HasFlight(Unit unit)
    {
        return HasFlag(unit, definition => definition.GrantsFlight);
    }

    public bool CritsAdjacentFromBack(Unit unit)
    {
        return HasFlag(unit, definition => definition.CritsAdjacentFromBack);
    }

    public int GetArmor(Unit unit)
    {
        return Sum(unit, definition => definition.Armor);
    }

    public int GetExtraKnockback(Unit unit)
    {
        return Sum(unit, definition => definition.ExtraKnockback);
    }

    public int GetRippleKnockback(Unit unit)
    {
        return Sum(unit, definition => definition.RippleKnockback);
    }

    public bool HasRippleKnockback(Unit unit)
    {
        return GetRippleKnockback(unit) > 0;
    }

    public int GetAllyHealOnKill(Unit unit)
    {
        return Sum(unit, definition => definition.AllyHealOnKill);
    }

    public void HandleKill(Unit source, Unit victim)
    {
        if (source == null || victim == null || victim.Team != Team.Enemy)
        {
            return;
        }

        int heal = GetAllyHealOnKill(source);
        if (heal <= 0 || unitRegistry == null)
        {
            return;
        }

        IReadOnlyList<Unit> allies = unitRegistry.GetUnitsInTeam(source.Team);
        for (int i = 0; i < allies.Count; i++)
        {
            Unit ally = allies[i];
            if (ally == null || ally.IsDecoy || ally.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            int gained = ally.Heal(heal);
            if (gained > 0)
            {
                AllyHealed?.Invoke(ally, gained);
            }
        }
    }

    private static bool HasFlag(Unit unit, Func<AugmentationDefinition, bool> match)
    {
        IReadOnlyList<Augmentation> augmentations = GetAugmentations(unit);
        if (augmentations == null)
        {
            return false;
        }

        for (int i = 0; i < augmentations.Count; i++)
        {
            AugmentationDefinition definition = augmentations[i] != null
                ? augmentations[i].Definition
                : null;
            if (definition != null && match(definition))
            {
                return true;
            }
        }

        return false;
    }

    private static int Sum(Unit unit, Func<AugmentationDefinition, int> value)
    {
        IReadOnlyList<Augmentation> augmentations = GetAugmentations(unit);
        if (augmentations == null)
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < augmentations.Count; i++)
        {
            AugmentationDefinition definition = augmentations[i] != null
                ? augmentations[i].Definition
                : null;
            if (definition != null)
            {
                total += value(definition);
            }
        }

        return total;
    }

    private static IReadOnlyList<Augmentation> GetAugmentations(Unit unit)
    {
        return unit != null && unit.Loadout != null
            ? unit.Loadout.Augmentations
            : null;
    }
}
