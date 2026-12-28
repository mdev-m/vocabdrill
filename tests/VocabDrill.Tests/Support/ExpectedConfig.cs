namespace VocabDrill.Tests.Support;

internal static class ExpectedConfig
{
    public static Config Default { get; } = new(
        WordRepetitionsAmount: 5,
        FileCompletionsForSuccess: 3,
        Theme: "Dark",
        TargetLanguage: "en_US",
        Voice: "",
        AutoPlay: false,
        PlayAtStart: true,
        DisplayVocabularyOnStart: true,
        AutoTips: false,
        Mode: AppMode.Smart,
        SessionWordsAmount: 20,
        SuccessRateForSuccess: 80,
        RepetitionsForSuccess: 3);
}
