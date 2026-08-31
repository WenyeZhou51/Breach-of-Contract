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
    private readonly StunSystem stunSystem;
    private readonly TurnSystem turnSystem;
    private readonly DecoySystem decoySystem;
    private readonly TileEffectSystem tileEffectSystem;
    private readonly ControlSystem controlSystem;
    private readonly DamageSystem damageSystem;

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
        HunkerSystem hunkerSystem,
        StunSystem stunSystem,
        TurnSystem turnSystem,
        DecoySystem decoySystem,
        TileEffectSystem tileEffectSystem,
        ControlSystem controlSystem,
        DamageSystem damageSystem)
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
        this.stunSystem = stunSystem;
        this.turnSystem = turnSystem;
        this.decoySystem = decoySystem;
        this.tileEffectSystem = tileEffectSystem;
        this.controlSystem = controlSystem;
        this.damageSystem = damageSystem;
    }

    public Ability CreateAbility(AbilityDefinition definition)
    {
        if (definition is MoveAbilityDefinition moveDef)
        {
            return new MoveAbility(moveDef, abilityValidator, movementSystem, movementManager);
        }

        if (definition is AttackAbilityDefinition attackDef)
        {
            return new AttackAbility(
                attackDef,
                abilityValidator,
                combatResolver,
                combatExecutor,
                lossystem,
                gridGeometry,
                explosiveSystem,
                tileEffectSystem,
                movementSystem,
                knockbackSystem);
        }

        if (definition is KickAbilityDefinition kickDef)
        {
            return new KickAbility(kickDef, abilityValidator, knockbackSystem, gridGeometry);
        }

        if (definition is GrappleAbilityDefinition grappleDef)
        {
            return new GrappleAbility(grappleDef, abilityValidator, knockbackSystem, equipmentSystem);
        }

        if (definition is TeleGunAbilityDefinition teleGunDef)
        {
            return new TeleGunAbility(teleGunDef, abilityValidator, lossystem, movementSystem, equipmentSystem);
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

        if (definition is FlashbangAbilityDefinition flashbangDef)
        {
            return new FlashbangAbility(
                flashbangDef,
                abilityValidator,
                stunSystem,
                equipmentSystem,
                lossystem,
                gridGeometry);
        }

        if (definition is HunkerDownAbilityDefinition hunkerDef)
        {
            return new HunkerDownAbility(hunkerDef, abilityValidator, hunkerSystem);
        }

        if (definition is BackMortarAbilityDefinition mortarDef)
        {
            return new BackMortarAbility(
                mortarDef,
                abilityValidator,
                areaEffectSystem,
                equipmentSystem,
                lossystem,
                gridGeometry,
                gridRegistry);
        }

        if (definition is ChronosphereAbilityDefinition chronoDef)
        {
            return new ChronosphereAbility(
                chronoDef,
                abilityValidator,
                equipmentSystem,
                turnSystem,
                gridGeometry);
        }

        if (definition is BeaconAbilityDefinition beaconDef)
        {
            return new BeaconAbility(
                beaconDef,
                abilityValidator,
                equipmentSystem,
                decoySystem,
                gridGeometry);
        }

        if (definition is TileEffectAbilityDefinition tileEffectDef)
        {
            return new TileEffectAbility(
                tileEffectDef,
                abilityValidator,
                tileEffectSystem,
                equipmentSystem,
                lossystem,
                gridGeometry,
                gridRegistry);
        }

        if (definition is ShockGrenadeAbilityDefinition shockDef)
        {
            return new ShockGrenadeAbility(
                shockDef,
                abilityValidator,
                knockbackSystem,
                equipmentSystem,
                lossystem,
                gridGeometry,
                gridRegistry);
        }

        if (definition is PanicPlatingAbilityDefinition platingDef)
        {
            return new PanicPlatingAbility(
                platingDef,
                abilityValidator,
                equipmentSystem,
                damageSystem);
        }

        if (definition is PsionicCoreAbilityDefinition psionicDef)
        {
            return new PsionicCoreAbility(
                psionicDef,
                abilityValidator,
                equipmentSystem,
                controlSystem,
                turnSystem,
                lossystem,
                gridGeometry);
        }

        Debug.LogError($"No ability factory for definition type {definition.GetType()}");
        return null;
    }
}
