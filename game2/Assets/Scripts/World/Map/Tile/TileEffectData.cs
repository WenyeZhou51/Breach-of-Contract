public class TileEffectData
{
    public TileEffectDefinition Definition { get; }
    public int RemainingTurns { get; private set; }

    public TileEffectData(TileEffectDefinition definition, int remainingTurns)
    {
        Definition = definition;
        RemainingTurns = remainingTurns;
    }

    public void Refresh(int remainingTurns)
    {
        RemainingTurns = remainingTurns;
    }

    public bool Tick()
    {
        RemainingTurns--;
        return RemainingTurns <= 0;
    }
}
