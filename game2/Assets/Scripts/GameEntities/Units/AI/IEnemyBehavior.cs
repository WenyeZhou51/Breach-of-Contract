public interface IEnemyBehavior
{
    EnemyAction Decide(Unit actor, EnemyDecisionContext context);
    EnemyIntention PreviewTurn(Unit actor, EnemyDecisionContext context);
}
