namespace VocabDrill;

internal sealed class Exercise(string original, string translation)
{
    public string Original { get; } = original;

    public string Translation { get; } = translation;

    public int SuccessAmount { get; set; }
}
