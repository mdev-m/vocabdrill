namespace VocabDrill;

internal sealed record PracticeLauncher(int DefaultRepetitions, Action<PracticeRequest> Run);
