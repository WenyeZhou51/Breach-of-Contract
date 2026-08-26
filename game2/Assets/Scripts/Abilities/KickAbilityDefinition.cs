using UnityEngine;

[CreateAssetMenu(fileName = "KickAbilityDefinition", menuName = "Abilities/KickAbilityDefinition")]
public class KickAbilityDefinition : AbilityDefinition
{
    public int Range = 1;
    public int KnockbackDistance = 2;
}
