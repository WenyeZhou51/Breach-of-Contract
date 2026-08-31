using System;

public class ObjectiveSystem
{
    private readonly UnitRegistry unitRegistry;

    private bool resolved;

    /// <summary>True when the contract was won, false when the squad was wiped.</summary>
    public event Action<bool> OnObjectiveResolved;

    public ObjectiveSystem(UnitRegistry unitRegistry)
    {
        this.unitRegistry = unitRegistry;
    }

    public void Reset()
    {
        resolved = false;
    }

    public void OnUnitDied(Unit unit)
    {
        if (resolved)
        {
            return;
        }

        if (AllEnemiesEliminated())
        {
            resolved = true;
            OnObjectiveResolved?.Invoke(true);
            return;
        }

        if (AllPlayersEliminated())
        {
            resolved = true;
            OnObjectiveResolved?.Invoke(false);
        }
    }

    public bool AllEnemiesEliminated()
    {
        return unitRegistry.GetUnitsInTeam(Team.Enemy).Count == 0;
    }

    public bool AllPlayersEliminated()
    {
        foreach (Unit unit in unitRegistry.GetUnitsInTeam(Team.Player))
        {
            if (unit != null && !unit.IsDecoy && unit.healthComponent.CurrentHealth > 0)
            {
                return false;
            }
        }

        return true;
    }
}
