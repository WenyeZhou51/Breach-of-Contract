using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitManager
{
    private readonly UnitFactory unitFactory;
    private readonly UnitViewFactory unitViewFactory;
    private readonly PlayerRoster playerRoster;
    private readonly UnitRegistry unitRegistry;
    private readonly UnitViewRegistry unitViewRegistry;
    private readonly MovementSystem movementSystem;
    private readonly TurnSystem turnSystem;
    private readonly DecoySystem decoySystem;

    public event Action<List<Unit>> OnStartingRosterSpawned;
    public event Action<Unit> OnUnitSpawned;
    public event Action<Unit> OnUnitDied;

    public UnitManager(
        UnitFactory unitFactory,
        UnitViewFactory unitViewFactory,
        PlayerRoster playerRoster,
        UnitRegistry unitRegistry,
        UnitViewRegistry unitViewRegistry,
        MovementSystem movementSystem,
        TurnSystem turnSystem,
        DecoySystem decoySystem)
    {
        this.unitFactory = unitFactory;
        this.unitViewFactory = unitViewFactory;
        this.playerRoster = playerRoster;
        this.unitRegistry = unitRegistry;
        this.unitViewRegistry = unitViewRegistry;
        this.movementSystem = movementSystem;
        this.turnSystem = turnSystem;
        this.decoySystem = decoySystem;
    }

    public void HandleDecoyRequested(Unit source, Vector3Int tile)
    {
        if (source == null)
        {
            return;
        }

        UnitSpawnData spawnData = new UnitSpawnData
        {
            Definition = source.Definition,
            Name = source.Name + " Beacon",
            MaxHealth = 1,
            CurrentHealth = 1,
            Vision = source.Vision,
            Initiative = source.Initiative,
            MovementRange = source.MovementRange,
            Weapon = source.EquippedWeapon != null ? source.EquippedWeapon.Definition : null,
            Capacity = 0,
            IsDecoy = true
        };

        Unit decoy = SpawnUnit(spawnData, tile);
        decoy.StartTurn();
        turnSystem.AddUnit(decoy);
        decoySystem.Register(decoy);
    }
    
    public void SpawnStartingRoster(IReadOnlyList<UnitSpawnData> roster, IReadOnlyList<Vector3Int> spawnPositions)
    {
        List<Unit> startingRoster = new List<Unit>();

        for (int i = 0; i < roster.Count; i++)
        {
            Vector3Int pos = i < spawnPositions.Count ? spawnPositions[i] : new Vector3Int(i, 0, 0);
            Unit unit = SpawnUnit(roster[i], pos);
            playerRoster.AddUnit(unit);
            startingRoster.Add(unit);
        }

        OnStartingRosterSpawned?.Invoke(startingRoster);
    }

    public void RelocateRoster(IReadOnlyList<Unit> roster, IReadOnlyList<Vector3Int> spawnPositions)
    {
        for (int i = 0; i < roster.Count; i++)
        {
            Vector3Int pos = i < spawnPositions.Count ? spawnPositions[i] : new Vector3Int(i, 0, 0);
            RelocateUnit(roster[i], pos);
        }
    }

    public void DetachFromGrid(Unit unit)
    {
        movementSystem.RemoveUnit(unit);
    }

    public void RelocateUnit(Unit unit, Vector3Int gridPos)
    {
        movementSystem.RemoveUnit(unit);
        movementSystem.PlaceUnit(gridPos, unit);

        UnitView view = unitViewRegistry.GetUnitView(unit);
        if (view != null)
        {
            view.SetPosition(gridPos);
            view.ApplySimFacing();
        }
    }

    public Unit SpawnUnit( // temp return unit for manual controller setting
        UnitSpawnData spawnData, 
        Vector3Int gridPos)
    {
        Unit unit = unitFactory.CreateUnit(spawnData);
        UnitView view = unitViewFactory.CreateUnitView(spawnData.Definition);
        view.SetPosition(gridPos);
        view.Bind(unit);

        movementSystem.PlaceUnit(gridPos, unit);
        view.ApplySimFacing();
        unitRegistry.AddUnit(unit.Team, unit);
        unitViewRegistry.AddUnitView(unit, view);

        unit.healthComponent.Died += () => KillUnit(unit);

        OnUnitSpawned?.Invoke(unit);

        Debug.Log($"Spawned unit {unit.Name} at {gridPos}");

        return unit;
    }

    public void KillUnit(Unit unit)
    {
        Debug.Log($"Killed unit {unit.Name} at {unit.GridPos}");

        turnSystem.RemoveUnit(unit);
        UnitView view = unitViewRegistry.Unregister(unit);
        movementSystem.RemoveUnit(unit);
        unitRegistry.RemoveUnit(unit.Team, unit);

        OnUnitDied?.Invoke(unit);

        if (view != null)
        {
            view.PlayDeathAndDestroy();
        }
    }

    public void HandleDisplacement(Unit unit, Vector3Int from, Vector3Int to)
    {
        UnitView view = unitViewRegistry.GetUnitView(unit);
        if (view != null)
        {
            view.SlideTo(to);
        }
    }

    public void HandleUnitsSwapped(Unit a, Vector3Int fromA, Unit b, Vector3Int fromB)
    {
        HandleDisplacement(a, fromA, a != null ? a.GridPos : fromB);
        HandleDisplacement(b, fromB, b != null ? b.GridPos : fromA);
    }

    public void HandleFallDeath(Unit unit, Vector3Int voidPos)
    {
        if (unit == null)
        {
            return;
        }

        turnSystem.RemoveUnit(unit);
        UnitView view = unitViewRegistry.Unregister(unit);
        movementSystem.RemoveUnit(unit);
        unitRegistry.RemoveUnit(unit.Team, unit);
        OnUnitDied?.Invoke(unit);

        if (view != null)
        {
            view.PlayFallAndDestroy(voidPos);
        }
    }
}
