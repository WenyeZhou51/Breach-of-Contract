using UnityEngine;

[CreateAssetMenu(fileName = "QuirkDefinition", menuName = "Quirks/QuirkDefinition")]
public class QuirkDefinition : ScriptableObject
{
    public string QuirkName;
    [TextArea]
    public string Description;

    public int MovementModifier;
    public int MaxHealthModifier;
    public bool BlocksAttackOnFirstRound;
}
