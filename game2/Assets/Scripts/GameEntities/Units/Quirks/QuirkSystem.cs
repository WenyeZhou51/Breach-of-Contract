using System.Collections.Generic;

/// <summary>
/// Combat-side quirk rules. Stat quirks are baked into UnitSpawnData before the
/// unit exists; only quirks that depend on live combat state are resolved here.
/// </summary>
public class QuirkSystem
{
    private readonly TurnSystem turnSystem;

    public QuirkSystem(TurnSystem turnSystem)
    {
        this.turnSystem = turnSystem;
    }

    public bool BlocksAttack(Unit unit)
    {
        if (unit == null || turnSystem == null || turnSystem.Round > 1)
        {
            return false;
        }

        IReadOnlyList<QuirkDefinition> quirks = unit.Quirks;
        if (quirks == null)
        {
            return false;
        }

        for (int i = 0; i < quirks.Count; i++)
        {
            if (quirks[i] != null && quirks[i].BlocksAttackOnFirstRound)
            {
                return true;
            }
        }

        return false;
    }
}
