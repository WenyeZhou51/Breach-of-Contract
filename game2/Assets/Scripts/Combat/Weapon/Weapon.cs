using System.Collections.Generic;
using UnityEngine;

public class Weapon
{
    public WeaponDefinition Definition { get; } // might use factory later
    public IntRange BaseDamage => Definition.baseDamage;
    public int BaseAccuracy => Definition.baseAccuracy;

    public int MaxRange => Definition.maxRange;
    public bool IsMelee => Definition != null && Definition.isMelee;
    public bool EndsTurn => Definition == null || !Definition.doesNotEndTurn;
    public int ActionPointCost => Definition != null ? Mathf.Max(1, Definition.actionPointCost) : 1;
    public int KnockbackDistance => Definition != null ? Mathf.Max(0, Definition.knockbackDistance) : 0;
    public bool IsCharge => Definition != null && Definition.isCharge;

    public Weapon(WeaponDefinition definition)
    {
        this.Definition = definition;
    }

    public IEnumerable<AbilityDefinition> GetAbilities()
    {
        if (Definition.weaponAbilities == null)
        {
            yield break;
        }

        foreach (AbilityDefinition ability in Definition.weaponAbilities)
        {
            yield return ability;
        }
    }

    public int GetRangeMod(float distance)
    {
        if (Definition.rangeBands == null)
        {
            return 0;
        }

        foreach (var band in Definition.rangeBands)
        {
            if (distance >= band.minDistance &&
                distance < band.maxDistance)
            {
                return band.accuracyMod;
            }
        }

        return 0;
    }

    public float GetDamageMulti(float distance)
    {
        if (Definition.rangeBands == null)
        {
            return 1f;
        }

        foreach (var band in Definition.rangeBands)
        {
            if (distance >= band.minDistance &&
                distance < band.maxDistance)
            {
                return band.damageMulti;
            }
        }

        return 1f;
    }
}
