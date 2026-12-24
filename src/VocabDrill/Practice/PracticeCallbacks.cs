namespace VocabDrill;

internal sealed record PracticeCallbacks(Action<long, bool> Saved, Action<Exercise, bool>? Answered = null, Func<Action?>? Ending = null);
