using UnityEngine;

[CreateAssetMenu(fileName = "PerkDefinition", menuName = "Perks/PerkDefinition")]
public abstract class PerkDefinition : ScriptableObject
{
    public string Name;
    public string Description;
}
