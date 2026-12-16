namespace VocabDrill;

internal sealed class Exercise(string original, string translation, string tip = "", string recording = "")
{
    public string Original { get; } = original;

    public string Translation { get; } = translation;

    public string Tip { get; } = tip;

    public string Recording { get; } = recording;

    public int SuccessAmount { get; set; }
}
