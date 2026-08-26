using System;
using System.Collections.Generic;
using UnityEngine;

public class HunkerSystem
{
    private static readonly Vector3Int[] NeighborOffsets =
    {
        new Vector3Int(1, 0, 0),
        new Vector3Int(1, 1, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(-1, 1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(-1, -1, 0),
        new Vector3Int(0, -1, 0),
        new Vector3Int(1, -1, 0)
    };

    private readonly CoverSystem coverSystem;
    private readonly UnitRegistry unitRegistry;

    public event Action<Unit, bool> OnHunkerChanged;

    public HunkerSystem(CoverSystem coverSystem, UnitRegistry unitRegistry)
    {
        this.coverSystem = coverSystem;
        this.unitRegistry = unitRegistry;
    }

    public bool CanHunker(Unit unit)
    {
        if (unit == null)
        {
            return false;
        }

        Vector3Int pos = unit.GridPos;
        for (int i = 0; i < NeighborOffsets.Length; i++)
        {
            if (coverSystem.CalculateDefenseBonus(pos + NeighborOffsets[i], pos) > 0)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsAttackBlocked(Vector3Int attackerPos, Unit defender)
    {
        return defender != null &&
               defender.IsHunkered &&
               coverSystem.CalculateDefenseBonus(attackerPos, defender.GridPos) > 0;
    }

    public void Hunker(Unit unit)
    {
        if (unit == null || unit.IsHunkered)
        {
            return;
        }

        unit.MarkHunkered();
        OnHunkerChanged?.Invoke(unit, true);
    }

    public void Clear(Unit unit)
    {
        if (unit == null || !unit.IsHunkered)
        {
            return;
        }

        unit.ClearHunker();
        OnHunkerChanged?.Invoke(unit, false);
    }

    public void ClearAll()
    {
        IReadOnlyList<Unit> units = unitRegistry.GetAllUnits();
        for (int i = 0; i < units.Count; i++)
        {
            Clear(units[i]);
        }
    }
}
