namespace VocabDrill;

internal sealed record MenuLine(string Text, bool Success)
{
    internal static MenuLine Plain(string text) => new(text, false);
}
