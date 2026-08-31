using UnityEngine;

[CreateAssetMenu(fileName = "ShockGrenadeAbilityDefinition", menuName = "Abilities/ShockGrenadeAbilityDefinition")]
public class ShockGrenadeAbilityDefinition : AbilityDefinition
{
    public int ThrowRange = 5;
    public int KnockbackDistance = 1;
    public bool RequiresLineOfSight = true;
}
