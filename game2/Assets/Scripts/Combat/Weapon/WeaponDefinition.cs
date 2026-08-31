using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponDefinition", menuName = "Weapons/WeaponDefinition")]
public class WeaponDefinition : ItemDefinition
{
    public IntRange baseDamage;
    public int baseAccuracy;
    public int maxRange;
    [Tooltip("Close-combat weapon. Plays the melee clip and skips rifle tracers.")]
    public bool isMelee;

    [Tooltip("Light Pistol. A weapon attack normally ends the turn.")]
    public bool doesNotEndTurn;

    [Tooltip("Action points spent to fire. Charged Rail is 2.")]
    public int actionPointCost = 1;

    [Tooltip("Tiles the defender is pushed after a hit. 0 = no knockback.")]
    public int knockbackDistance;

    [Tooltip("Attacker charges in a straight line to the tile in front of the target, then hits.")]
    public bool isCharge;

    public List<AbilityDefinition> weaponAbilities;
    public List<RangeBand> rangeBands;
}
