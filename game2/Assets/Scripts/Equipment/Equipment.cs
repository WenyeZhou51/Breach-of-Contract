public class Equipment
{
    public EquipmentDefinition Definition { get; }
    public int RemainingUses { get; private set; }

    public bool HasUseLimit => Definition != null && Definition.UsesPerCombat > 0;

    public bool HasRemainingUse => !HasUseLimit || RemainingUses > 0;

    public Equipment(EquipmentDefinition definition)
    {
        Definition = definition;
        ResetUses();
    }

    public void ResetUses()
    {
        RemainingUses = HasUseLimit ? Definition.UsesPerCombat : 0;
    }

    public bool SpendUse()
    {
        if (!HasUseLimit)
        {
            return true;
        }

        if (RemainingUses <= 0)
        {
            return false;
        }

        RemainingUses--;
        return true;
    }

    public bool Grants(AbilityDefinition abilityDefinition)
    {
        if (Definition == null || abilityDefinition == null)
        {
            return false;
        }

        foreach (AbilityDefinition granted in Definition.GetGrantedAbilities())
        {
            if (granted == abilityDefinition)
            {
                return true;
            }
        }

        return false;
    }
}
