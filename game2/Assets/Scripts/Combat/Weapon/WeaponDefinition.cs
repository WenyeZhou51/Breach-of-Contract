using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponDefinition", menuName = "Weapons/WeaponDefinition")]
public class WeaponDefinition : ScriptableObject
{
    public IntRange baseDamage;
    public int baseAccuracy;
    public int maxRange;
    public List<AbilityDefinition> weaponAbilities;
    public List<RangeBand> rangeBands;
}
