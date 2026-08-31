using UnityEngine;

[CreateAssetMenu(fileName = "BackMortarAbilityDefinition", menuName = "Abilities/BackMortarAbilityDefinition")]
public class BackMortarAbilityDefinition : AbilityDefinition
{
    public int Range = 6;
    public int Damage = 1;
    public bool RequiresLineOfSight = true;
}
