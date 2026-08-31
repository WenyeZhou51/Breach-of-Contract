using UnityEngine;

public class PanicPlatingAbility : Ability
{
    private readonly PanicPlatingAbilityDefinition platingDefinition;
    private readonly AbilityValidator abilityValidator;
    private readonly EquipmentSystem equipmentSystem;
    private readonly DamageSystem damageSystem;

    public PanicPlatingAbility(
        PanicPlatingAbilityDefinition definition,
        AbilityValidator abilityValidator,
        EquipmentSystem equipmentSystem,
        DamageSystem damageSystem) : base(definition)
    {
        platingDefinition = definition;
        this.abilityValidator = abilityValidator;
        this.equipmentSystem = equipmentSystem;
        this.damageSystem = damageSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            user != null &&
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        int bonus = Mathf.Max(1, platingDefinition.ArmorBonus);
        damageSystem.ApplyTemporaryArmor(user, bonus);
        equipmentSystem.SpendUseGranting(user, definition);
        user.MarkAttacked();
    }
}
