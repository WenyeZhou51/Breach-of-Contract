using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PerkLibrary", menuName = "Perks/PerkLibrary")]
public class PerkLibrary : ScriptableObject
{
    public List<PerkDefinition> perks;
}
