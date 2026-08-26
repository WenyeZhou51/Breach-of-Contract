using System;
using UnityEngine;

public class CombatExecutor
{
    private readonly DamageSystem damageSystem;
    private readonly CombatResolver combatResolver;

    public event Action<Unit, AbilityTarget, AttackResult> AttackResolved;

    public CombatExecutor(DamageSystem damageSystem, CombatResolver combatResolver)
    {
        this.damageSystem = damageSystem;
        this.combatResolver = combatResolver;
    }

    public void ExecuteAttack(Unit user, AbilityTarget target)
    {
        AttackResult attackResult = combatResolver.ResolveAttack(user, target);
        AttackResolved?.Invoke(user, target, attackResult);
        damageSystem.ApplyDamage(attackResult);
    }
}
