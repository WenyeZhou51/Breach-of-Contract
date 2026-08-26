using System.Collections.Generic;

public class AbilityValidator
{
    public AbilityRules Rules { get; private set; }

    private readonly AbilityRules combatRules = new AbilityRules
    {
        IgnoreActionEconomy = false,
        IgnoreMovementRange = false,
        AllowedAbilities = new List<AbilityCategory>
        {
            AbilityCategory.Movement,
            AbilityCategory.Attack,
            AbilityCategory.Free
        }
    };

    private readonly AbilityRules stagingRules = new AbilityRules
    {
        IgnoreActionEconomy = true,
        IgnoreMovementRange = true,
        AllowedAbilities = new List<AbilityCategory>
        {
            AbilityCategory.Movement
        }
    };

    public bool CanUseAction(Unit user, AbilityCategory category)
    {
        if (user == null || Rules == null || !IsAbilityAllowed(category))
        {
            return false;
        }

        if (Rules.IgnoreActionEconomy || category == AbilityCategory.Free)
        {
            return true;
        }

        if (category == AbilityCategory.Movement)
        {
            return !user.HasMoved;
        }

        if (category == AbilityCategory.Attack)
        {
            return !user.HasAttacked;
        }

        return false;
    }

    public bool IsMovementAllowed(Unit user, float cost)
    {
        if (Rules == null)
        {
            return false;
        }

        if (Rules.IgnoreMovementRange)
        {
            return true;
        }

        return cost <= user.MovementRange;
    }

    public bool IsAbilityAllowed(AbilityCategory ability)
    {
        return Rules != null && Rules.AllowedAbilities.Contains(ability);
    }

    public void SetCombatRules()
    {
        Rules = combatRules;
    }

    public void SetStagingRules()
    {
        Rules = stagingRules;
    }
}
