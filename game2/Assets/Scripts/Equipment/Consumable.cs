public class Consumable
{
    public ConsumableDefinition Definition { get; }
    public int Charges { get; private set; }

    public Consumable(ConsumableDefinition definition)
    {
        Definition = definition;
        Charges = definition != null ? System.Math.Max(1, definition.Charges) : 1;
    }

    public bool ConsumeCharge()
    {
        if (Charges <= 0)
        {
            return false;
        }

        Charges--;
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
