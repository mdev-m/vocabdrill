namespace VocabDrill;

internal sealed record PracticeOptions(bool AutoPlay, bool PlayAtStart, bool DisplayVocabularyOnStart, bool AutoTips, bool Shuffle, SpokenSide SpokenSide = SpokenSide.Translation);
