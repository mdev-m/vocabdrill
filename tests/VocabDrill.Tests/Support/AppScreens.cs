namespace VocabDrill.Tests.Support;

internal static class AppScreens
{
    internal const string Welcome = "WELCOME TO VOCABDRILL!";

    internal const string MenuClear = "\u001b[2J\u001b[3J\u001b[H";

    internal const string ClearScreen = "\u001b[2J\u001b[H";

    internal const string ExitSequence = "\u001b[0m" + ClearScreen;

    internal const string Underline = "________________________________________________________________________________";

    internal const string StatisticsSeparator = "================================== STATISTICS ==================================";

    internal const string StatisticsHeader = "Date        Day        Practice time";

    internal const string StatisticsReturn = "Press Esc or Enter to return to the menu.\n";

    internal const string QuitQuestion = "\nQuit vocabdrill? (y/n) ";

    internal const string QuitAnswered = QuitQuestion + "y\n";

    internal const string FilePrompt = "Enter a file name or number: ";

    internal const string SmartPrompt = "Enter a vocabulary name or number, or command: ";

    internal const string SmartHeader = "No.    Vocabulary                                 Words  Success  Last practiced";

    internal const string SmartCommands = "\nCommands: -s statistics, -t toggle category, -c new practice\n";

    internal const string FirstPageLine = "1–100 of 101. Press → for the next page.";

    internal const string LastPageLine = "101–101 of 101. Press ← for the previous page.";

    internal const string TextColor = "\u001b[38;2;255;255;255m";

    internal const string SuccessColor = "\u001b[38;2;78;201;78m";

    internal const string ErrorColor = "\u001b[38;2;241;76;76m";

    internal const string NotesColor = "\u001b[38;2;255;215;0m";

    internal const string MutedColor = "\u001b[38;2;154;154;154m";

    internal const string LightTextColor = "\u001b[38;2;30;30;30m";

    internal const string LightSuccessColor = "\u001b[38;2;16;124;16m";

    internal const string LightMutedColor = "\u001b[38;2;131;131;131m";

    internal const string TranslationPrompt = MutedColor + "Enter the translation:" + TextColor + " ";

    internal const string RepetitionsPrompt = "Enter repetitions per word (5): ";

    internal const string ShufflePrompt = "Shuffle the words? (Y/n) ";

    internal const string ShuffleKept = ShufflePrompt + "\n";

    internal const string ReturnToMenu = "Press any key to return to the menu.\n";

    internal const string NoPracticeTimes =
        "Today practice time: 0 minutes\n"
        + "Week practice time: 0 minutes\n"
        + "Total practice time: 0 minutes\n";

    internal const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";

    internal static string SmartMenuOpening(params string[] lines) =>
        MenuClear + Welcome + "\n\n" + SmartHeader + "\n" + Underline + "\n" + string.Concat(lines.Select(line => line + "\n"));

    internal static string Spaces(int count) => new(' ', count);

    internal static string CategorySeparator(int number, string name) => Separator($"{number}. {name}");

    internal static string Separator(string title)
    {
        var padding = 80 - title.Length - 2;
        return new string('=', padding / 2) + " " + title + " " + new string('=', padding - (padding / 2));
    }

    internal static int Occurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;
}
