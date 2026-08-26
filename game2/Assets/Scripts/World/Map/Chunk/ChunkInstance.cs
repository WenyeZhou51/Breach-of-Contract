using System.Collections.Generic;
using UnityEngine;

public class ChunkInstance
{
    public ChunkDefinition Definition;
    public Vector3Int Origin;

    public List<EnemySpawnData> EnemySpawns { get; set; } = new();
}
