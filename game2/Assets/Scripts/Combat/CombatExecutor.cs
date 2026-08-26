public class CombatExecutor
{
    private readonly DamageSystem damageSystem;
    private readonly CombatResolver combatResolver;

    public CombatExecutor(DamageSystem damageSystem, CombatResolver combatResolver)
    {
        this.damageSystem = damageSystem;
        this.combatResolver = combatResolver;
    }

    public void ExecuteAttack(Unit user, AbilityTarget target)
    {
        AttackResult attackResult = combatResolver.ResolveAttack(user, target);
        damageSystem.ApplyDamage(attackResult);
    }
}
