namespace VocabDrill;

internal sealed record Config(int WordRepetitionsAmount, int FileCompletionsForSuccess, string Theme, string TargetLanguage, string Voice, bool AutoPlay, bool PlayAtStart, bool DisplayVocabularyOnStart, bool AutoTips);
