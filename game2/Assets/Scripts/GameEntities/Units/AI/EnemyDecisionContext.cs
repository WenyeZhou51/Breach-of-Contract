public class EnemyDecisionContext
{
    public EnemyDecisionContext(
        UnitRegistry unitRegistry,
        MovementSystem movementSystem,
        AbilityValidator abilityValidator,
        GridGeometry gridGeometry,
        LOSSystem losSystem,
        HunkerSystem hunkerSystem,
        CombatResolver combatResolver,
        TileEffectSystem tileEffectSystem)
    {
        UnitRegistry = unitRegistry;
        MovementSystem = movementSystem;
        AbilityValidator = abilityValidator;
        GridGeometry = gridGeometry;
        LosSystem = losSystem;
        HunkerSystem = hunkerSystem;
        CombatResolver = combatResolver;
        TileEffectSystem = tileEffectSystem;
    }

    public UnitRegistry UnitRegistry { get; }
    public MovementSystem MovementSystem { get; }
    public AbilityValidator AbilityValidator { get; }
    public GridGeometry GridGeometry { get; }
    public LOSSystem LosSystem { get; }
    public HunkerSystem HunkerSystem { get; }
    public CombatResolver CombatResolver { get; }
    public TileEffectSystem TileEffectSystem { get; }
}
