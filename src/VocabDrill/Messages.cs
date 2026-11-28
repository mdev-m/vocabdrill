using System.Globalization;

namespace VocabDrill;

internal static class Messages
{
    internal const string Welcome = "WELCOME TO VOCABDRILL!";
    internal const string NoFiles = "No files found. Add .txt files to the content folder.";

    internal static string PageFirst(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press → for the next page.", from, to, total);

    internal static string PageMiddle(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page, → for the next page.", from, to, total);

    internal static string PageLast(int from, int to, int total) =>
        Format("{0}–{1} of {2}. Press ← for the previous page.", from, to, total);

    internal static string TotalTime(string time) => $"Total practice time: {time}";

    internal static string MenuPrompt => throw new NotImplementedException();

    internal static string FileNotFound => throw new NotImplementedException();

    internal static string InvalidRepetitions => throw new NotImplementedException();

    internal static string DuplicateNames(string name, IReadOnlyList<int> numbers) =>
        throw new NotImplementedException();

    internal static string RepetitionsPrompt(int defaultRepetitions) => throw new NotImplementedException();

    private static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
