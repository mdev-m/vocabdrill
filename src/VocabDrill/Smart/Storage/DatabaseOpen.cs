namespace VocabDrill;

internal abstract record DatabaseOpen
{
    private DatabaseOpen()
    {
    }

    internal sealed record Opened(SmartDatabase Database) : DatabaseOpen;

    internal sealed record NewerSchema : DatabaseOpen;
}
