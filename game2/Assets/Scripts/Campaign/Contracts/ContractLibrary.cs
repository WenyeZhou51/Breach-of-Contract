using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ContractLibrary", menuName = "Libraries/ContractLibrary")]
public class ContractLibrary : ScriptableObject
{
    public List<ContractDefinition> Contracts = new List<ContractDefinition>();
}
