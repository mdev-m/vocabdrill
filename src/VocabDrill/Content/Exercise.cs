namespace VocabDrill;

internal sealed class Exercise(
    string original,
    string translation,
    string tip = "",
    string recording = "",
    ExerciseType type = ExerciseType.Translation)
{
    public string Original { get; } = original;

    public string Translation { get; } = translation;

    public string Tip { get; } = tip;

    public string Recording { get; } = recording;

    public ExerciseType Type => throw new NotImplementedException(type.ToString());

    public int SuccessAmount { get; set; }
}
