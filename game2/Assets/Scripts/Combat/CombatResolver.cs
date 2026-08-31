using UnityEngine;

public class CombatResolver
{
    private readonly HunkerSystem hunkerSystem;
    private readonly GridGeometry gridGeometry;
    private readonly CoverSystem coverSystem;
    private readonly AugmentationSystem augmentationSystem;

    public CombatResolver(
        HunkerSystem hunkerSystem,
        GridGeometry gridGeometry,
        CoverSystem coverSystem,
        AugmentationSystem augmentationSystem)
    {
        this.hunkerSystem = hunkerSystem;
        this.gridGeometry = gridGeometry;
        this.coverSystem = coverSystem;
        this.augmentationSystem = augmentationSystem;
    }

    public AttackResult ResolveAttack(Unit attacker, AbilityTarget defender)
    {
        return ResolveAttackFrom(attacker, attacker != null ? attacker.GridPos : Vector3Int.zero, defender);
    }

    public AttackResult ResolveAttackFrom(Unit attacker, Vector3Int from, AbilityTarget defender)
    {
        ComputeWeaponDamage(attacker, from, defender, out int minDamage, out int maxDamage, out bool immune, out bool crit);
        if (immune)
        {
            return new AttackResult
            {
                Source = attacker,
                Target = defender.Occupant,
                Hit = false,
                Immune = true,
                IsCrit = false,
                FinalDamage = 0
            };
        }

        return new AttackResult
        {
            Source = attacker,
            Target = defender.Occupant,
            Hit = true,
            Immune = false,
            IsCrit = crit,
            FinalDamage = Random.Range(minDamage, maxDamage + 1)
        };
    }

    public AttackTargetPreviewData PreviewAttack(Unit attacker, AbilityTarget defender)
    {
        return PreviewAttackFrom(attacker, attacker != null ? attacker.GridPos : Vector3Int.zero, defender);
    }

    public AttackTargetPreviewData PreviewAttackFrom(Unit attacker, Vector3Int from, AbilityTarget defender)
    {
        ComputeWeaponDamage(attacker, from, defender, out int minDamage, out int maxDamage, out bool immune, out bool crit);
        Unit defenderUnit = defender.Occupant as Unit;
        int armor = !immune && defenderUnit != null && augmentationSystem != null
            ? augmentationSystem.GetArmor(defenderUnit)
            : 0;

        return new AttackTargetPreviewData
        {
            Source = attacker,
            Target = defender,
            MinDamage = immune ? 0 : Mathf.Max(0, minDamage - armor),
            MaxDamage = immune ? 0 : Mathf.Max(0, maxDamage - armor),
            Immune = immune,
            IsCrit = crit
        };
    }

    private void ComputeWeaponDamage(
        Unit attacker,
        Vector3Int from,
        AbilityTarget defender,
        out int minDamage,
        out int maxDamage,
        out bool immune,
        out bool crit)
    {
        Unit defenderUnit = defender.Occupant as Unit;
        immune = IsAttackImmuneFrom(from, defenderUnit);
        crit = !immune && IsBackstabCritFrom(attacker, from, defenderUnit);

        float distance = gridGeometry.Octile(from, defender.GridPos);
        float damageMultiplier = attacker.EquippedWeapon.GetDamageMulti(distance);
        minDamage = immune ? 0 : Mathf.RoundToInt(attacker.EquippedWeapon.BaseDamage.Min * damageMultiplier);
        maxDamage = immune ? 0 : Mathf.RoundToInt(attacker.EquippedWeapon.BaseDamage.Max * damageMultiplier);

        if (crit)
        {
            minDamage *= 2;
            maxDamage *= 2;
        }
    }

    private bool IsBackstabCritFrom(Unit attacker, Vector3Int from, Unit defender)
    {
        if (attacker == null ||
            defender == null ||
            augmentationSystem == null ||
            !augmentationSystem.CritsAdjacentFromBack(attacker) ||
            defender.Team == attacker.Team)
        {
            return false;
        }

        if (gridGeometry.Chebyshev(from, defender.GridPos) != 1)
        {
            return false;
        }

        return IsAttackFromBack(from, defender);
    }

    public bool IsAttackImmuneFrom(Vector3Int attackerPos, Unit defender)
    {
        if (defender == null)
        {
            return false;
        }

        if (hunkerSystem != null && hunkerSystem.IsAttackBlocked(attackerPos, defender))
        {
            return true;
        }

        return defender.BlocksAttacksFromFront && IsAttackFromFront(attackerPos, defender);
    }

    public bool HasCoverFrom(Vector3Int attackerPos, Unit defender)
    {
        return defender != null &&
               coverSystem != null &&
               coverSystem.CalculateDefenseBonus(attackerPos, defender.GridPos) > 0;
    }

    public bool IsWeaponAttackWasted(Vector3Int attackerPos, Unit defender)
    {
        return IsAttackImmuneFrom(attackerPos, defender) || HasCoverFrom(attackerPos, defender);
    }

    private bool IsAttackFromFront(Vector3Int attackerPos, Unit defender)
    {
        if (coverSystem == null || defender == null)
        {
            return false;
        }

        CoverSystem.OctDirection incoming = coverSystem.GetIncomingOctant(attackerPos, defender.GridPos);
        CoverSystem.OctDirection facing = CoverSystem.OctantFromFacing(defender.Facing);
        return CoverSystem.IsFrontOctant(incoming, facing);
    }

    private bool IsAttackFromBack(Vector3Int attackerPos, Unit defender)
    {
        if (coverSystem == null || defender == null)
        {
            return false;
        }

        CoverSystem.OctDirection incoming = coverSystem.GetIncomingOctant(attackerPos, defender.GridPos);
        CoverSystem.OctDirection facing = CoverSystem.OctantFromFacing(defender.Facing);
        return CoverSystem.IsBackOctant(incoming, facing);
    }
}
