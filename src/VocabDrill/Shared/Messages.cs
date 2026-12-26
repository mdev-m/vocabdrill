using System.Globalization;

namespace VocabDrill;

internal static class Messages
{
    internal const string Welcome = "WELCOME TO VOCABDRILL!";
    internal const string NoFiles = "No files found. Add .txt files to the content folder.";
    internal const string NoVocabularies = "No vocabularies found. Add .txt files to the content folder.";
    internal const string VocabularyNotFound = "Vocabulary not found.";
    internal const string CategoryNotFound = "Category not found.";
    internal const string ArchiveOnlyCombined =
        "Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.";
    internal const string MenuPrompt = "Enter a file name or number:";
    internal const string FileNotFound = "File not found.";
    internal const string ShufflePrompt = "Shuffle the words? (Y/n)";
    internal const string InvalidRepetitions = "Invalid input. Enter a number from 1 to 99.";
    internal const string Vocabulary = "VOCABULARY";
    internal const string TranslationPrompt = "Enter the translation:";
    internal const string PronunciationPrompt = "Sounds good. Press Enter or Space for next word.";
    internal const string Correct = "Great!";
    internal const string WrongStatus = "Wrong.";
    internal const string ExitSession = "End this session? (y/n)";
    internal const string Congratulations = "CONGRATULATIONS!!!";
    internal const string ReturnToMenu = "Press any key to return to the menu.";
    internal const string ConfigInvalid = "The config file is invalid. Would you like to restore the default? (y/n)";
    internal const string ConfigExit =
        "Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.";
    internal const string NarrowWindow = "Please widen the window to at least 80 columns.";

    internal const string QuitApp = "Quit vocabdrill? (y/n)";

    internal const string ModePrompt = "Enter a mode number:";
    internal const string ModeSimple = "1. Simple";
    internal const string ModeSmart = "2. Smart";
    internal const string InvalidMode = "Invalid input. Enter 1 or 2.";
    internal const string DatabaseNewer =
        "The database was created by a newer version of vocabdrill. Press Enter to exit.";
    internal const string SmartMenuPrompt = "Enter a vocabulary name or number, or command:";
    internal const string MenuCommands = "Commands: -s statistics, -t toggle category, -c new practice";
    internal const string NoWords = "No words to practice.";
    internal const string TypePrompt = "Enter a practice type number:";
    internal const string Combined = "Combined";
    internal const string SharesPrompt = "Enter the share of each type:";
    internal const string InvalidShares = "Invalid input. Example: 1-30, 2-70.";
    internal const string CriterionPrompt = "Enter a criterion number (1):";
    internal const string VocabulariesPrompt = "Enter vocabulary numbers:";
    internal const string InvalidVocabularies = "Invalid input. Enter vocabulary numbers from the list, separated by commas.";
    internal const string CategoriesPrompt = "Enter category numbers (all):";
    internal const string InvalidCategories = "Invalid input. Enter category numbers from the list, separated by commas.";
    internal const string InvalidWords = "Invalid input. Enter a number from 1 to 999.";
    internal const string SaveCombined = "Save this vocabulary? (y/n)";

    internal const string FileEmpty = "The file is empty.";
    internal const string FileInvalidEncoding = "The file must be UTF-8 encoded.";
    internal const string FileAccessDenied = "Cannot read the file: permission denied.";
    internal const string FileReadFailed = "Could not read the file: general error.";

    internal static string FileInvalidStructure(int line) =>
        Format("Invalid file structure on line {0}. Each line must be: original<Tab>translation.", line);

    internal static string NotesNotClosed(int line) =>
        Format("Notes are not closed: \"----\" on line {0} has no closing \"----\".", line);

    internal static string PageFirst(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press → for the next page.", from, to, total);

    internal static string PageMiddle(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page, → for the next page.", from, to, total);

    internal static string PageLast(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page.", from, to, total);

    internal const string StatisticsTitle = "STATISTICS";

    internal const string NoPractice = "No practice yet.";

    internal const string Earlier = "Earlier";

    internal const string StatisticsReturn = "Press Esc or Enter to return to the menu.";

    internal static string TodayTime(string time) => $"Today practice time: {time}";

    internal static string WeekTime(string time) => $"Week practice time: {time}";

    internal static string TotalTime(string time) => $"Total practice time: {time}";

    internal static string DuplicateNames(string name, IReadOnlyList<int> numbers) =>
        Format(
            "Several files are named \"{0}\": {1}. Enter the file number.",
            name,
            NumberList(numbers));

    internal static string DuplicateVocabularies(string name, IReadOnlyList<int> numbers) =>
        Format(
            "Several vocabularies are named \"{0}\": {1}. Enter the vocabulary number.",
            name,
            NumberList(numbers));

    internal static string DuplicateCategories(string name, IReadOnlyList<int> numbers) =>
        Format(
            "Several categories are named \"{0}\": {1}. Enter the category number.",
            name,
            NumberList(numbers));

    internal static string RepetitionsPrompt(int defaultRepetitions) =>
        Format("Enter repetitions per word ({0}):", defaultRepetitions);

    internal static string WordsPrompt(int defaultWords) =>
        Format("Enter the number of words ({0}):", defaultWords);

    internal static string InvalidNumber(int maximum) =>
        Format("Invalid input. Enter a number from 1 to {0}.", maximum);

    internal static string Criterion(SelectionCriterion criterion) => criterion switch
    {
        SelectionCriterion.Recommended => "Recommended: a mix of weak, long unpracticed, new, and well-known words",
        SelectionCriterion.Weakest => "Weakest: words with the lowest success rate, new words excluded",
        SelectionCriterion.LeastPracticed => "Least practiced: words with the fewest answers, new words excluded",
        SelectionCriterion.NotPracticedForLong =>
            "Not practiced for long: words with the oldest last practice, new words excluded",
        SelectionCriterion.NewOnly => "New only: words you do not know yet",
        SelectionCriterion.ReviewKnown => "Review known: well-known words not practiced for the longest time",
        SelectionCriterion.ChosenVocabularies => "Chosen vocabularies: words taken evenly from the vocabularies you list",
        _ => throw new ArgumentOutOfRangeException(nameof(criterion), criterion, null),
    };

    internal static string NumberedItem(int number, string text) => Format("{0}. {1}", number, text);

    internal static string Wrong(string translation) => $"{WrongStatus} {Skipped(translation)}";

    internal static string Skipped(string translation) => Format("The correct answer is: {0}", translation);

    internal static string PracticeTime(string time) => Format("Practice time: {0}", time);

    internal static string ThemeInvalid(string name) => Format("Theme file {0}.json is invalid. Using Dark.", name);

    internal static string VoiceUnavailable(string voice) =>
        Format("Voice is unavailable: no voice found for {0}.", voice);

    internal static string SyncFileError(string path, string message) => Format("{0}: {1}", path, message);

    internal static string ReadFailure(ReadResult result) => result switch
    {
        ReadResult.Empty => FileEmpty,
        ReadResult.InvalidStructure invalid => FileInvalidStructure(invalid.Line),
        ReadResult.NotesNotClosed notClosed => NotesNotClosed(notClosed.Line),
        ReadResult.InvalidEncoding => FileInvalidEncoding,
        ReadResult.NotFound => FileNotFound,
        ReadResult.AccessDenied => FileAccessDenied,
        _ => FileReadFailed,
    };

    private static string NumberList(IReadOnlyList<int> numbers) =>
        string.Join(", ", numbers.Select(number => number.ToString(CultureInfo.InvariantCulture)));

    private static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
