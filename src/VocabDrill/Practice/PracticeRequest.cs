namespace VocabDrill;

internal sealed record PracticeRequest(IReadOnlyList<Exercise> Exercises, string Notes, PracticeSetup Setup, Func<Exercise, SpokenSide> SpokenSide, PracticeCallbacks Callbacks);
