namespace VocabDrill;

internal sealed record Config(int WordRepetitionsAmount, int FileCompletionsForSuccess, string Theme, string TargetLanguage, string Voice, bool AutoPlay, bool PlayAtStart, bool DisplayVocabularyOnStart, bool AutoTips)
{
    internal AppMode Mode { get; init; }

    internal int SessionWordsAmount { get; init; }

    internal int SuccessRateForSuccess { get; init; }
}
