using System.Collections.Generic;

public class AbilityValidator
{
    private readonly QuirkSystem quirkSystem;

    public AbilityRules Rules { get; private set; }

    public AbilityValidator(QuirkSystem quirkSystem)
    {
        this.quirkSystem = quirkSystem;
    }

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

        if (user.IsTurnComplete)
        {
            return false;
        }

        if (Rules.IgnoreActionEconomy || category == AbilityCategory.Free)
        {
            return true;
        }

        if (category == AbilityCategory.Movement)
        {
            return !user.HasMoved && user.RemainingActionPoints >= 1;
        }

        if (category == AbilityCategory.Attack)
        {
            return !user.HasAttacked &&
                user.RemainingActionPoints >= 1 &&
                !quirkSystem.BlocksAttack(user);
        }

        return false;
    }

    public bool CanAfford(Unit user, Ability ability)
    {
        return user != null && user.RemainingActionPoints >= GetActionPointCost(user, ability);
    }

    public bool CanAffordWeaponAttack(Unit user)
    {
        return user != null && user.RemainingActionPoints >= user.WeaponActionPointCost;
    }

    public static int GetActionPointCost(Unit user, Ability ability)
    {
        if (ability == null || ability.Category == AbilityCategory.Free)
        {
            return 0;
        }

        if (ability is AttackAbility)
        {
            return user != null ? user.WeaponActionPointCost : 1;
        }

        return 1;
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
