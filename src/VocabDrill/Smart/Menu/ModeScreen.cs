namespace VocabDrill;

internal static class ModeScreen
{
    private const string SimpleNumber = "1";
    private const string SmartNumber = "2";

    internal static IReadOnlyList<string> Render(IReadOnlyList<string> messages) =>
        [.. messages, Messages.Welcome, string.Empty, Messages.ModeSimple, Messages.ModeSmart, string.Empty];

    internal static AppMode? Parse(string input) => input.Trim() switch
    {
        SimpleNumber => AppMode.Simple,
        SmartNumber => AppMode.Smart,
        _ => null,
    };
}
