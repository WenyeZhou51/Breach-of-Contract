using System;
using UnityEngine;

public class DamageSystem
{
    private readonly AugmentationSystem augmentationSystem;

    public event Action<AttackResult> DamageApplied;
    public event Action<Unit, Unit> UnitKilled;
    public event Action<Unit, int> TemporaryArmorApplied;

    public DamageSystem(AugmentationSystem augmentationSystem)
    {
        this.augmentationSystem = augmentationSystem;
    }

    public int GetArmor(Unit unit)
    {
        if (unit == null)
        {
            return 0;
        }

        int fromAugs = augmentationSystem != null ? augmentationSystem.GetArmor(unit) : 0;
        return fromAugs + unit.TemporaryArmor;
    }

    public void ApplyTemporaryArmor(Unit unit, int amount)
    {
        if (unit == null || amount <= 0)
        {
            return;
        }

        unit.AddTemporaryArmor(amount);
        TemporaryArmorApplied?.Invoke(unit, amount);
    }

    public void ApplyDamage(AttackResult result)
    {
        if (!result.Immune && !result.IgnoresArmor && result.Target is Unit armored)
        {
            result.FinalDamage = Mathf.Max(0, result.FinalDamage - GetArmor(armored));
        }

        DamageApplied?.Invoke(result);

        if (result.Immune || result.FinalDamage <= 0)
        {
            return;
        }

        if (result.Target is IDamageable damageable)
        {
            damageable.TakeDamage(result.FinalDamage);
        }

        if (result.Target is Unit victim &&
            victim.healthComponent.CurrentHealth <= 0 &&
            result.Source != null &&
            !result.Source.IsDecoy)
        {
            if (victim.Team == Team.Enemy && result.Source.Team == Team.Player)
            {
                result.Source.RecordKill();
            }

            UnitKilled?.Invoke(result.Source, victim);
        }
    }
}
