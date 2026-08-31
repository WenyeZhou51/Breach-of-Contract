using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "QuirkLibrary", menuName = "Libraries/QuirkLibrary")]
public class QuirkLibrary : ScriptableObject
{
    public List<QuirkDefinition> Quirks = new List<QuirkDefinition>();
}
