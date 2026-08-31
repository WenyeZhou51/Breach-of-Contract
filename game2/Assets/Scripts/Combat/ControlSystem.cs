using System;
using System.Collections.Generic;

/// <summary>
/// Temporary player control of an enemy. The unit stays Team.Enemy for
/// objectives; TurnSystem / selection treat IsControlled as a player unit
/// for one extra activation, then Release.
/// </summary>
public class ControlSystem
{
    private readonly UnitRegistry unitRegistry;

    public event Action<Unit, Unit> ControlApplied;
    public event Action<Unit, bool> OnControlChanged;

    public ControlSystem(UnitRegistry unitRegistry)
    {
        this.unitRegistry = unitRegistry;
    }

    public bool IsControlled(Unit unit)
    {
        return unit != null && unit.IsControlled;
    }

    public void TakeControl(Unit unit, Unit source)
    {
        if (unit == null ||
            unit.IsControlled ||
            unit.healthComponent.CurrentHealth <= 0 ||
            unit.Team != Team.Enemy)
        {
            return;
        }

        unit.MarkControlled();
        ControlApplied?.Invoke(source, unit);
        OnControlChanged?.Invoke(unit, true);
    }

    public void Release(Unit unit)
    {
        if (unit == null || !unit.IsControlled)
        {
            return;
        }

        unit.ClearControlled();
        OnControlChanged?.Invoke(unit, false);
    }

    public void HandleTurnEnded(Unit unit)
    {
        if (IsControlled(unit))
        {
            Release(unit);
        }
    }

    public void ClearAll()
    {
        if (unitRegistry == null)
        {
            return;
        }

        IReadOnlyList<Unit> units = unitRegistry.GetAllUnits();
        for (int i = 0; i < units.Count; i++)
        {
            Release(units[i]);
        }
    }
}
