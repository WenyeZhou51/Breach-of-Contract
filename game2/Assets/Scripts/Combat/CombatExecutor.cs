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

    public AttackResult ExecuteAttack(Unit user, AbilityTarget target)
    {
        if (user != null)
        {
            user.FaceToward(target.GridPos);
        }

        AttackResult attackResult = combatResolver.ResolveAttack(user, target);
        AttackResolved?.Invoke(user, target, attackResult);
        damageSystem.ApplyDamage(attackResult);
        return attackResult;
    }
}
