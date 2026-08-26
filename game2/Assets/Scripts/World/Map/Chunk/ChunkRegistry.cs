using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;

public class ChunkRegistry
{
    private Dictionary<Vector2Int, ChunkInstance> chunks;

    public ChunkRegistry()
    {
        chunks = new Dictionary<Vector2Int, ChunkInstance>();
    }

    public IEnumerable<Vector2Int> Keys => chunks.Keys;

    public bool TryGet(Vector2Int position, out ChunkInstance chunk)
    {
        return chunks.TryGetValue(position, out chunk);
    }

    public void AddChunk(Vector2Int position, ChunkInstance chunk)
    {
        chunks[position] = chunk;
    }   
}
