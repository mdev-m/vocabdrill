using System.Globalization;

namespace VocabDrill;

internal static class Messages
{
    internal const string Welcome = "WELCOME TO VOCABDRILL!";
    internal const string NoFiles = "No files found. Add .txt files to the content folder.";
    internal const string MenuPrompt = "Enter a file name or number:";
    internal const string FileNotFound = "File not found.";
    internal const string InvalidRepetitions = "Invalid input. Enter a number from 1 to 99.";

    internal static string TranslationPrompt => throw new NotImplementedException();

    internal static string Correct => throw new NotImplementedException();

    internal static string ExitSession => throw new NotImplementedException();

    internal static string Congratulations => throw new NotImplementedException();

    internal static string ReturnToMenu => throw new NotImplementedException();

    internal static string PageFirst(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press → for the next page.", from, to, total);

    internal static string PageMiddle(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page, → for the next page.", from, to, total);

    internal static string PageLast(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page.", from, to, total);

    internal static string TotalTime(string time) => $"Total practice time: {time}";

    internal static string DuplicateNames(string name, IReadOnlyList<int> numbers) =>
        Format(
            "Several files are named \"{0}\": {1}. Enter the file number.",
            name,
            string.Join(", ", numbers.Select(number => number.ToString(CultureInfo.InvariantCulture))));

    internal static string RepetitionsPrompt(int defaultRepetitions) =>
        Format("Enter repetitions per word ({0}):", defaultRepetitions);

    internal static string Wrong(string translation) => throw new NotImplementedException();

    internal static string Skipped(string translation) => throw new NotImplementedException();

    internal static string PracticeTime(string time) => throw new NotImplementedException();

    internal static string VoiceUnavailable(string voice) =>
        Format("Voice is unavailable: no voice found for {0}.", voice);

    private static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
