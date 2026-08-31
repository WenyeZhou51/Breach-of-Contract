public abstract class Ability
{
    protected AbilityDefinition definition;

    protected Ability(AbilityDefinition definition)
    {
        this.definition = definition;
    }

    public string Name => definition.AbilityName;
    public AbilityCategory Category => definition.Category;
    public AbilityDefinition Definition => definition;

    public abstract bool CanExecute(Unit user, AbilityTarget target);

    public abstract void Execute(Unit user, AbilityTarget target);
}
