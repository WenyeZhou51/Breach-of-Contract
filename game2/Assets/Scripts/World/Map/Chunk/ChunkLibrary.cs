using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ChunkLibrary", menuName = "Libraries/ChunkLibrary")]
public class ChunkLibrary: ScriptableObject
{
    public List<ChunkDefinition> Chunks;
}
