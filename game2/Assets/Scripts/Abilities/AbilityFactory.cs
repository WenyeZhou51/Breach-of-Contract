using UnityEngine;

public class AbilityFactory
{
    private readonly MovementSystem movementSystem;
    private readonly MovementManager movementManager;
    private readonly AbilityValidator abilityValidator;
    private readonly CombatResolver combatResolver;
    private readonly CombatExecutor combatExecutor;
    private readonly LOSSystem lossystem;
    private readonly GridGeometry gridGeometry;
    private readonly GridRegistry gridRegistry;
    private readonly KnockbackSystem knockbackSystem;
    private readonly AreaEffectSystem areaEffectSystem;
    private readonly EquipmentSystem equipmentSystem;
    private readonly ExplosiveSystem explosiveSystem;
    private readonly HunkerSystem hunkerSystem;

    public AbilityFactory(
        MovementSystem movementSystem,
        MovementManager movementManager,
        AbilityValidator abilityValidator,
        CombatResolver combatResolver,
        CombatExecutor combatExecutor,
        LOSSystem lossystem,
        GridGeometry gridGeometry,
        GridRegistry gridRegistry,
        KnockbackSystem knockbackSystem,
        AreaEffectSystem areaEffectSystem,
        EquipmentSystem equipmentSystem,
        ExplosiveSystem explosiveSystem,
        HunkerSystem hunkerSystem)
    {
        this.movementSystem = movementSystem;
        this.movementManager = movementManager;
        this.abilityValidator = abilityValidator;
        this.combatResolver = combatResolver;
        this.combatExecutor = combatExecutor;
        this.lossystem = lossystem;
        this.gridGeometry = gridGeometry;
        this.gridRegistry = gridRegistry;
        this.knockbackSystem = knockbackSystem;
        this.areaEffectSystem = areaEffectSystem;
        this.equipmentSystem = equipmentSystem;
        this.explosiveSystem = explosiveSystem;
        this.hunkerSystem = hunkerSystem;
    }

    public Ability CreateAbility(AbilityDefinition definition)
    {
        if (definition is MoveAbilityDefinition moveDef)
        {
            return new MoveAbility(moveDef, abilityValidator, movementSystem, movementManager);
        }

        if (definition is AttackAbilityDefinition attackDef)
        {
            return new AttackAbility(attackDef, abilityValidator, combatResolver, combatExecutor, lossystem, gridGeometry, explosiveSystem);
        }

        if (definition is KickAbilityDefinition kickDef)
        {
            return new KickAbility(kickDef, abilityValidator, knockbackSystem, gridGeometry);
        }

        if (definition is GrenadeAbilityDefinition grenadeDef)
        {
            return new GrenadeAbility(
                grenadeDef,
                abilityValidator,
                areaEffectSystem,
                equipmentSystem,
                lossystem,
                gridGeometry,
                gridRegistry,
                explosiveSystem);
        }

        if (definition is HunkerDownAbilityDefinition hunkerDef)
        {
            return new HunkerDownAbility(hunkerDef, abilityValidator, hunkerSystem);
        }

        Debug.LogError($"No ability factory for definition type {definition.GetType()}");
        return null;
    }
}
