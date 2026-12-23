namespace VocabDrill;

internal abstract record SmartMenuEntry
{
    private SmartMenuEntry()
    {
    }

    internal sealed record Category(int Number, long Id, string Name, bool IsCombined, bool IsCollapsed) : SmartMenuEntry;

    internal sealed record Vocabulary(int Number, long Id, string Name, bool IsCombined, VocabularySummary Summary) : SmartMenuEntry;
}
