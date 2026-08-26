using System.Collections.Generic;

public class RunGenerator
{
    private readonly MapGenerator mapGenerator;
    private readonly EncounterGenerator encounterGenerator;
    private readonly StartingRosterGenerator startingRosterGenerator;

    public RunGenerator(
        MapGenerator mapGenerator,
        EncounterGenerator encounterGenerator,
        StartingRosterGenerator startingRosterGenerator)
    {
        this.mapGenerator = mapGenerator;
        this.encounterGenerator = encounterGenerator;
        this.startingRosterGenerator = startingRosterGenerator;
    }

    public RunData GenerateRun()
    {
        return new RunData
        {
            StartingRoster = startingRosterGenerator.GenerateStartingRoster(7, 3)
        };
    }

    public ChunkNode GenerateFight()
    {
        ChunkNode chunk = mapGenerator.GenerateFightMap();

        if (chunk.Instance.Definition.Type == ChunkType.Combat)
        {
            chunk.Instance.EnemySpawns = encounterGenerator.GenerateEnemies(
                chunk.Instance.Definition.EncounterPool,
                chunk.Instance.Definition.SpawnableTiles);
        }

        return chunk;
    }
}
