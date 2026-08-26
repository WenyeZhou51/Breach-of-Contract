using System.Collections.Generic;
using UnityEngine;

public class MapGenerator
{
    private readonly ChunkLibrary chunkLibrary;

    public MapGenerator(ChunkLibrary chunkLibrary)
    {
        this.chunkLibrary = chunkLibrary;
    }

    public ChunkNode GenerateFightMap()
    {
        ChunkDefinition definition = PickCombatChunk();

        return new ChunkNode
        {
            GridPosition = Vector2Int.zero,
            Instance = new ChunkInstance
            {
                Definition = definition,
                Origin = Vector3Int.zero
            }
        };
    }

    public List<Vector3Int> FindPlayerSpawnPositions(
        GridRegistry gridRegistry,
        ChunkNode chunk,
        int count)
    {
        HashSet<Vector3Int> reserved = new HashSet<Vector3Int>();

        if (chunk.Instance.EnemySpawns != null)
        {
            foreach (EnemySpawnData spawn in chunk.Instance.EnemySpawns)
            {
                reserved.Add(chunk.Instance.Origin + spawn.LocalPosition);
            }
        }

        List<Vector3Int> candidates = new List<Vector3Int>();

        foreach (Vector3Int pos in gridRegistry.GetAllTilePositions())
        {
            if (!gridRegistry.IsWalkable(pos) || reserved.Contains(pos))
            {
                continue;
            }

            candidates.Add(pos);
        }

        candidates.Sort((a, b) =>
        {
            int sumA = a.x + a.y;
            int sumB = b.x + b.y;
            if (sumA != sumB)
            {
                return sumA.CompareTo(sumB);
            }

            return a.x.CompareTo(b.x);
        });

        if (candidates.Count < count)
        {
            Debug.LogWarning($"Only found {candidates.Count} player spawn tiles for {count} units.");
        }

        int take = Mathf.Min(count, candidates.Count);
        return candidates.GetRange(0, take);
    }

    private ChunkDefinition PickCombatChunk()
    {
        if (chunkLibrary == null || chunkLibrary.Chunks == null || chunkLibrary.Chunks.Count == 0)
        {
            Debug.LogError("ChunkLibrary has no chunks.");
            return null;
        }

        List<ChunkDefinition> combatChunks = new List<ChunkDefinition>();

        foreach (ChunkDefinition chunk in chunkLibrary.Chunks)
        {
            if (chunk != null && chunk.Type == ChunkType.Combat)
            {
                combatChunks.Add(chunk);
            }
        }

        if (combatChunks.Count == 0)
        {
            return chunkLibrary.Chunks[0];
        }

        int index = Random.Range(0, combatChunks.Count);
        return combatChunks[index];
    }
}
