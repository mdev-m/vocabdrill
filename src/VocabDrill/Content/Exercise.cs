namespace VocabDrill;

internal sealed class Exercise(string original, string translation, string tip = "")
{
    public string Original { get; } = original;

    public string Translation { get; } = translation;

    public string Tip { get; } = tip;

    public int SuccessAmount { get; set; }
}
