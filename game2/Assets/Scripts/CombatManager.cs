using System;

public class CombatManager
{
    private readonly TurnSystem turnSystem;
    private readonly EnemySpawner spawner;
    private readonly UnitRegistry unitRegistry;
    private readonly AbilityValidator abilityValidator;
    private readonly ObjectiveSystem objectiveSystem;

    /// <summary>True when the contract was won, false when the squad was wiped.</summary>
    public event Action<bool> OnCombatCompleted;

    public CombatManager(
        TurnSystem turnSystem,
        EnemySpawner spawner,
        UnitRegistry unitRegistry,
        AbilityValidator abilityValidator,
        ObjectiveSystem objectiveSystem)
    {
        this.turnSystem = turnSystem;
        this.spawner = spawner;
        this.unitRegistry = unitRegistry;
        this.abilityValidator = abilityValidator;
        this.objectiveSystem = objectiveSystem;
    }

    public void StartCombat(ChunkNode chunk)
    {
        abilityValidator.SetCombatRules();
        objectiveSystem.Reset();

        turnSystem.ClearUnits();

        spawner.SpawnChunkEnemies(chunk);

        foreach (Unit unit in unitRegistry.GetAllUnits())
        {
            turnSystem.AddUnit(unit);
        }

        turnSystem.StartRound();
    }

    public void CompleteCombat(bool victory)
    {
        turnSystem.ClearUnits();
        OnCombatCompleted?.Invoke(victory);
    }

    public void OnObjectiveResolved(bool victory)
    {
        CompleteCombat(victory);
    }
}
