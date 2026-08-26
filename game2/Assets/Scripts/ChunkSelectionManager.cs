using System;

public class ChunkSelectionManager
{
    public event Action OnChunkSelectionComplete;

    public void StartChunkSelection()
    {
    }

    public void CompleteChunkSelection(ChunkNode chunk)
    {
        OnChunkSelectionComplete?.Invoke();
    }
}
