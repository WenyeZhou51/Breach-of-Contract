using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the isolated fight map for a contract. Replaces the random chunk pick
/// in RunGenerator: the contract board already decided which map is played.
/// </summary>
public class ContractFightGenerator
{
    private readonly EncounterGenerator encounterGenerator;

    public ContractFightGenerator(EncounterGenerator encounterGenerator)
    {
        this.encounterGenerator = encounterGenerator;
    }

    public ChunkNode GenerateFight(ContractDefinition contract)
    {
        if (contract == null || contract.Map == null)
        {
            Debug.LogError("Contract has no map to generate a fight from.");
            return null;
        }

        ChunkNode node = new ChunkNode
        {
            GridPosition = Vector2Int.zero,
            Instance = new ChunkInstance
            {
                Definition = contract.Map,
                Origin = Vector3Int.zero
            }
        };

        if (contract.Encounter == null)
        {
            return node;
        }

        node.Instance.EnemySpawns = encounterGenerator.GenerateEnemies(
            new List<EncounterDefinition> { contract.Encounter },
            contract.Map.SpawnableTiles);

        return node;
    }
}
