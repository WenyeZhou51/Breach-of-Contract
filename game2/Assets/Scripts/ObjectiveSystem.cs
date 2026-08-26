using System;
using UnityEngine;

public class ObjectiveSystem
{
    private readonly UnitRegistry unitRegistry;

    public event Action OnObjectiveCompleted;

    public ObjectiveSystem(UnitRegistry unitRegistry)
    {
        this.unitRegistry = unitRegistry;
    }

    public void OnUnitDied(Unit unit)
    {
        if (AllEnemiesEliminated())
        {
            OnObjectiveCompleted?.Invoke();
        }
    }

    public bool AllEnemiesEliminated()
    {
        return unitRegistry.GetUnitsInTeam(Team.Enemy).Count == 0;
    }
}
