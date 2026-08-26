using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UnitClassLibrary", menuName = "Libraries/UnitClassLibrary")]
public class UnitClassLibrary : ScriptableObject
{
    public List<UnitDefinition> UnitClasses;
}
