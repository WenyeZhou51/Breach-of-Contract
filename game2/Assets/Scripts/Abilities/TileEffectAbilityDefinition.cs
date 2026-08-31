using UnityEngine;

[CreateAssetMenu(fileName = "TileEffectAbilityDefinition", menuName = "Abilities/TileEffectAbilityDefinition")]
public class TileEffectAbilityDefinition : AbilityDefinition
{
    public int ThrowRange = 5;
    public int Radius;
    public bool RequiresLineOfSight = true;
    public TileEffectDefinition Effect;
}
