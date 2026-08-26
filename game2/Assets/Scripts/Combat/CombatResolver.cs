using UnityEngine;

public class CombatResolver
{
    private readonly HunkerSystem hunkerSystem;
    private readonly GridGeometry gridGeometry;

    public CombatResolver(HunkerSystem hunkerSystem, GridGeometry gridGeometry)
    {
        this.hunkerSystem = hunkerSystem;
        this.gridGeometry = gridGeometry;
    }

    public AttackResult ResolveAttack(Unit attacker, AbilityTarget defender)
    {
        AttackTargetPreviewData attackData = PreviewAttack(attacker, defender);
        if (attackData.Immune)
        {
            return new AttackResult
            {
                Source = attackData.Source,
                Target = attackData.Target.Occupant,
                Hit = false,
                Immune = true,
                FinalDamage = 0
            };
        }

        int finalDamage = DamageRoll(attackData);

        return new AttackResult
        {
            Source = attackData.Source,
            Target = attackData.Target.Occupant,
            Hit = true,
            Immune = false,
            FinalDamage = finalDamage
        };
    }

    public AttackTargetPreviewData PreviewAttack(Unit attacker, AbilityTarget defender)
    {
        Unit defenderUnit = defender.Occupant as Unit;
        bool immune = hunkerSystem != null && hunkerSystem.IsAttackBlocked(attacker.GridPos, defenderUnit);

        float distance = gridGeometry.Octile(attacker.GridPos, defender.GridPos);
        float damageMultiplier = attacker.EquippedWeapon.GetDamageMulti(distance);
        int minDamage = immune ? 0 : Mathf.RoundToInt(attacker.EquippedWeapon.BaseDamage.Min * damageMultiplier);
        int maxDamage = immune ? 0 : Mathf.RoundToInt(attacker.EquippedWeapon.BaseDamage.Max * damageMultiplier);

        return new AttackTargetPreviewData
        {
            Source = attacker,
            Target = defender,
            MinDamage = minDamage,
            MaxDamage = maxDamage,
            Immune = immune
        };
    }

    private int DamageRoll(AttackTargetPreviewData attackData)
    {
        return Random.Range(attackData.MinDamage, attackData.MaxDamage + 1);
    }
}
