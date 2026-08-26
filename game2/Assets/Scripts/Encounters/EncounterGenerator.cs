using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class EncounterGenerator
{
    public List<EnemySpawnData> GenerateEnemies(List<EncounterDefinition> encounterPool, List<Vector3Int> spawnPoints)
    {
        List<EnemySpawnData> spawnData = new List<EnemySpawnData>();

        List<UnitDefinition> encounter = GetEncounter(encounterPool);

        List<Vector3Int> availablePositions = new List<Vector3Int>(spawnPoints);

        foreach (UnitDefinition unitDef in encounter)
        {
            if (availablePositions.Count == 0)
            {
                Debug.LogWarning("Encounter has more units than SpawnableTiles. Extra enemies were not placed.");
                break;
            }

            Vector3Int position = GetPosition(availablePositions);
            availablePositions.Remove(position);

            spawnData.Add(new EnemySpawnData
            {
                UnitDef = unitDef,
                LocalPosition = position
            });
        }

        return spawnData;
    }

    private List<UnitDefinition> GetEncounter(List<EncounterDefinition> encounterPool)
    {
        return encounterPool[0].composition; // algorithm in future
    }

    private Vector3Int GetPosition(List<Vector3Int> availablePositions)
    {
        int randIndex = Random.Range(0, availablePositions.Count);
        return availablePositions[randIndex];
    }
}
