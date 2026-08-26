using UnityEngine;

public class EnemySpawner
{
    private readonly UnitManager unitSpawner;
    private readonly UnitDataGenerator unitDataGenerator;

    public EnemySpawner(UnitManager unitSpawner, UnitDataGenerator unitDataGenerator)
    {
        this.unitSpawner = unitSpawner;
        this.unitDataGenerator = unitDataGenerator;
    }

    public void SpawnChunkEnemies(ChunkNode chunk)
    {
        foreach (EnemySpawnData spawn in chunk.Instance.EnemySpawns)
        {
            Vector3Int worldPos = chunk.Instance.Origin + spawn.LocalPosition;
            UnitSpawnData entry = unitDataGenerator.GenerateUnitData(spawn.UnitDef);

            unitSpawner.SpawnUnit(entry, worldPos);
        }
    }
}
