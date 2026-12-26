namespace VocabDrill;

internal sealed record ExerciseValues(
    int Position,
    string Original,
    string Translation,
    string Tip,
    string Recording,
    SpokenSide SpokenSide,
    ExerciseType Type);
