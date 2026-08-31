using System;
using System.Collections.Generic;

/// <summary>
/// Owns burning on units. Tiles that apply burning call Ignite;
/// damage ticks at the end of the victim's turn and ignores armor.
/// Extinguish is the only way to clear it.
/// </summary>
public class BurnSystem
{
    public const int TickDamage = 2;

    private readonly UnitRegistry unitRegistry;
    private readonly DamageSystem damageSystem;

    public event Action<Unit, bool> OnBurningChanged;
    public event Action<Unit, Unit> BurningApplied;

    public BurnSystem(UnitRegistry unitRegistry, DamageSystem damageSystem)
    {
        this.unitRegistry = unitRegistry;
        this.damageSystem = damageSystem;
    }

    public bool IsBurning(Unit unit)
    {
        return unit != null && unit.IsBurning;
    }

    public void Ignite(Unit unit)
    {
        Ignite(unit, null);
    }

    public void Ignite(Unit unit, Unit source)
    {
        if (unit == null || unit.IsBurning || unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        unit.MarkBurning();
        BurningApplied?.Invoke(source, unit);
        OnBurningChanged?.Invoke(unit, true);
    }

    public void Extinguish(Unit unit)
    {
        if (unit == null || !unit.IsBurning)
        {
            return;
        }

        unit.ClearBurning();
        OnBurningChanged?.Invoke(unit, false);
    }

    public void ApplyTurnEnd(Unit unit)
    {
        if (unit == null || !unit.IsBurning || unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        damageSystem.ApplyDamage(new AttackResult
        {
            Source = null,
            Target = unit,
            Hit = true,
            FinalDamage = TickDamage,
            IgnoresArmor = true
        });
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
            Extinguish(units[i]);
        }
    }
}
