public class EnemyIntentionSystem
{
    private readonly EnemyBehaviorFactory behaviorFactory;
    private readonly EnemyDecisionContext context;

    public EnemyIntentionSystem(EnemyBehaviorFactory behaviorFactory, EnemyDecisionContext context)
    {
        this.behaviorFactory = behaviorFactory;
        this.context = context;
    }

    public EnemyIntention Preview(Unit enemy)
    {
        if (enemy == null || enemy.Team != Team.Enemy || enemy.healthComponent.CurrentHealth <= 0)
        {
            return EnemyIntention.None(enemy);
        }

        if (enemy.IsStunned || enemy.IsControlled)
        {
            return EnemyIntention.None(enemy);
        }

        IEnemyBehavior behavior = behaviorFactory.Create(enemy.BehaviorDefinition);
        return behavior.PreviewTurn(enemy, context);
    }
}
