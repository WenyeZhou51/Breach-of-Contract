public class EnemyDecisionContext
{
    public EnemyDecisionContext(
        UnitRegistry unitRegistry,
        MovementSystem movementSystem,
        AbilityValidator abilityValidator,
        GridGeometry gridGeometry,
        LOSSystem losSystem,
        HunkerSystem hunkerSystem)
    {
        UnitRegistry = unitRegistry;
        MovementSystem = movementSystem;
        AbilityValidator = abilityValidator;
        GridGeometry = gridGeometry;
        LosSystem = losSystem;
        HunkerSystem = hunkerSystem;
    }

    public UnitRegistry UnitRegistry { get; }
    public MovementSystem MovementSystem { get; }
    public AbilityValidator AbilityValidator { get; }
    public GridGeometry GridGeometry { get; }
    public LOSSystem LosSystem { get; }
    public HunkerSystem HunkerSystem { get; }
}
