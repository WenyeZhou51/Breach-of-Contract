using System;

public class ChunkManager
{
    private ChunkNode currentChunk;

    public event Action<ChunkNode> OnChunkLoad;
    public event Action<ChunkNode> OnChunkUnload;
    public event Action OnChunkLoaded;
    public event Action OnChunkUnloaded;

    public ChunkNode GetCurrentChunk()
    {
        return currentChunk;
    }

    public void LoadIsolatedMap(ChunkNode chunk)
    {
        UnloadCurrent();

        currentChunk = chunk;
        OnChunkLoad?.Invoke(chunk);
        OnChunkLoaded?.Invoke();
    }

    public void UnloadCurrent()
    {
        if (currentChunk == null)
        {
            return;
        }

        ChunkNode unloading = currentChunk;
        currentChunk = null;

        OnChunkUnload?.Invoke(unloading);
        OnChunkUnloaded?.Invoke();
    }
}
