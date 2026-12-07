using System.Text;

namespace VocabDrill;

internal static class TextComparison
{
    internal static bool Matches(string expected, string actual) =>
        string.Equals(Normalize(expected), Normalize(actual), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string text) =>
        Whitespace.Collapse(text).Normalize(NormalizationForm.FormC);
}
