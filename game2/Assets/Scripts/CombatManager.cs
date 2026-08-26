using NUnit.Framework;
using System;
using UnityEngine;
using System.Collections.Generic;

public class CombatManager
{
    private readonly TurnSystem turnSystem;
    private readonly EnemySpawner spawner;
    private readonly UnitRegistry unitRegistry;
    private readonly AbilityValidator abilityValidator;

    public event Action OnCombatCompleted;

    public CombatManager(TurnSystem turnSystem, EnemySpawner spawner, UnitRegistry unitRegistry, AbilityValidator abilityValidator)
    {
        this.turnSystem = turnSystem;
        this.spawner = spawner;
        this.unitRegistry = unitRegistry;
        this.abilityValidator = abilityValidator;
    }

    private void SpawnEnemies(ChunkNode chunk)
    {
        spawner.SpawnChunkEnemies(chunk);
    }

    public void StartCombat(ChunkNode chunk)
    {
        abilityValidator.SetCombatRules();

        turnSystem.ClearUnits();

        SpawnEnemies(chunk); // shift to chunkload

        foreach (Unit unit in unitRegistry.GetAllUnits())
        {
            turnSystem.AddUnit(unit);
        }

        turnSystem.StartRound();
    }

    public void CompleteCombat()
    {
        OnCombatCompleted?.Invoke();
    }

    public void OnObjectiveComplete()
    {
        CompleteCombat();
    }
}
