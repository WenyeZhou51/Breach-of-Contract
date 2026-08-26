using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Weapon
{
    public WeaponDefinition Definition { get; } // might use factory later
    public IntRange BaseDamage => Definition.baseDamage;
    public int BaseAccuracy => Definition.baseAccuracy;

    public int MaxRange => Definition.maxRange;

    public Weapon(WeaponDefinition definition)
    {
        this.Definition = definition;
    }

    public IEnumerable<AbilityDefinition> GetAbilities()
    {
        return Definition.weaponAbilities;
    }

    public int GetRangeMod(float distance)
    {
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
