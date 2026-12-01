namespace VocabDrill;

internal sealed class Exercise(string original, string translation, string note = "")
{
    public string Original { get; } = original;

    public string Translation { get; } = translation;

    public string Note { get; } = note;

    public int SuccessAmount { get; set; }
}
