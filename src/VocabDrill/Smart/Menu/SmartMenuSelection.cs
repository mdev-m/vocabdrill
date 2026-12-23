namespace VocabDrill;

internal abstract record SmartMenuSelection
{
    private SmartMenuSelection()
    {
    }

    internal sealed record Vocabulary(long Id) : SmartMenuSelection;

    internal sealed record Statistics : SmartMenuSelection;

    internal sealed record NewPractice : SmartMenuSelection;

    internal sealed record ToggleCategory(long CategoryId) : SmartMenuSelection;

    internal sealed record ArchiveCombined(long VocabularyId) : SmartMenuSelection;

    internal sealed record Message(string Text) : SmartMenuSelection;
}
