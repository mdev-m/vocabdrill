namespace VocabDrill.Tests.Support;

internal static class AppScreens
{
    internal const string Welcome = "WELCOME TO VOCABDRILL!";

    internal const string MenuClear = "\u001b[2J\u001b[3J\u001b[H";

    internal const string ExitSequence = "\u001b[0m\u001b[2J\u001b[H";

    internal const string QuitQuestion = "\nQuit vocabdrill? (y/n) ";

    internal const string QuitAnswered = QuitQuestion + "y\n";

    internal const string FilePrompt = "Enter a file name or number: ";

    internal const string SmartPrompt = "Enter a vocabulary name or number: ";

    internal const string SmartHeader = "No.    Vocabulary                                 Words  Success  Last practiced";

    internal const string FirstPageLine = "1–100 of 101. Press → for the next page.";

    internal const string LastPageLine = "101–101 of 101. Press ← for the previous page.";

    internal const string NoPracticeTimes =
        "Today practice time: 0 minutes\n"
        + "Week practice time: 0 minutes\n"
        + "Total practice time: 0 minutes\n";

    internal const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";

    internal static string SmartMenuOpening(params string[] lines) =>
        MenuClear + Welcome + "\n\n" + SmartHeader + "\n" + new string('_', 80) + "\n" + string.Concat(lines.Select(line => line + "\n"));

    internal static string Spaces(int count) => new(' ', count);

    internal static int Occurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;
}
