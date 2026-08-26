using UnityEngine;

[CreateAssetMenu(fileName = "GrenadeAbilityDefinition", menuName = "Abilities/GrenadeAbilityDefinition")]
public class GrenadeAbilityDefinition : AbilityDefinition
{
    public int ThrowRange = 5;
    public int BlastRadius = 1;
    public int Damage = 2;
    public bool DestroyCover = true;
    public bool RequiresLineOfSight = true;
}
