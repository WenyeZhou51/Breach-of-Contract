using System;

public class DamageSystem
{
    public event Action<AttackResult> DamageApplied;

    public void ApplyDamage(AttackResult result)
    {
        DamageApplied?.Invoke(result);

        if (result.Immune || result.FinalDamage <= 0)
        {
            return;
        }

        if (result.Target is IDamageable damageable)
        {
            damageable.TakeDamage(result.FinalDamage);
        }
    }
}
