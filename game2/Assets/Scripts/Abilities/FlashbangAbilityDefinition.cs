using UnityEngine;

[CreateAssetMenu(fileName = "FlashbangAbilityDefinition", menuName = "Abilities/FlashbangAbilityDefinition")]
public class FlashbangAbilityDefinition : AbilityDefinition
{
    public int ThrowRange = 2;
    public bool RequiresLineOfSight = true;
}
