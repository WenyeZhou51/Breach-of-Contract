public class RunGenerator
{
    private readonly StartingRosterGenerator startingRosterGenerator;

    public RunGenerator(StartingRosterGenerator startingRosterGenerator)
    {
        this.startingRosterGenerator = startingRosterGenerator;
    }

    public RunData GenerateRun()
    {
        return new RunData
        {
            StartingRoster = startingRosterGenerator.GenerateStartingRoster(7, 3)
        };
    }
}
