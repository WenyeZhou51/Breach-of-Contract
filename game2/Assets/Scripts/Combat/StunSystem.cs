using System;
using System.Collections.Generic;

/// <summary>
/// Owns stun state. A stunned unit loses its next turn: TurnSystem asks this
/// system right after it resets a unit's turn flags for the round.
/// </summary>
public class StunSystem
{
    private readonly UnitRegistry unitRegistry;

    public event Action<Unit, bool> OnStunChanged;
    public event Action<Unit, Unit> StunApplied;

    public StunSystem(UnitRegistry unitRegistry)
    {
        this.unitRegistry = unitRegistry;
    }

    public bool IsStunned(Unit unit)
    {
        return unit != null && unit.IsStunned;
    }

    public void Stun(Unit unit)
    {
        Stun(unit, null);
    }

    public void Stun(Unit unit, Unit source)
    {
        if (unit == null || unit.IsStunned || unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        unit.MarkStunned();
        StunApplied?.Invoke(source, unit);
        OnStunChanged?.Invoke(unit, true);
    }

    public void ApplyTurnStart(Unit unit)
    {
        if (unit == null || !unit.IsStunned)
        {
            return;
        }

        unit.MarkTurnEnded();
        unit.ClearStun();
        OnStunChanged?.Invoke(unit, false);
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
            Unit unit = units[i];
            if (unit == null || !unit.IsStunned)
            {
                continue;
            }

            unit.ClearStun();
            OnStunChanged?.Invoke(unit, false);
        }
    }
}
