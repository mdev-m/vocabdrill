using System.Text;

namespace VocabDrill;

internal static class TextComparison
{
    internal static bool Matches(string expected, string actual) =>
        KeysMatch(ComparisonKey(expected), ComparisonKey(actual));

    internal static string ComparisonKey(string text) =>
        Whitespace.Collapse(text).Normalize(NormalizationForm.FormC);

    internal static bool KeysMatch(string expectedKey, string actualKey) =>
        string.Equals(expectedKey, actualKey, StringComparison.OrdinalIgnoreCase);
}
