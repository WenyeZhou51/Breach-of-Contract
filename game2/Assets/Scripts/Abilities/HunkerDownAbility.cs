public class HunkerDownAbility : Ability
{
    private readonly AbilityValidator abilityValidator;
    private readonly HunkerSystem hunkerSystem;

    public HunkerDownAbility(
        HunkerDownAbilityDefinition definition,
        AbilityValidator abilityValidator,
        HunkerSystem hunkerSystem) : base(definition)
    {
        this.abilityValidator = abilityValidator;
        this.hunkerSystem = hunkerSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            user != null &&
            user.Team == Team.Player &&
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            hunkerSystem.CanHunker(user);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        hunkerSystem.Hunker(user);
        user.MarkAttacked();
    }
}
