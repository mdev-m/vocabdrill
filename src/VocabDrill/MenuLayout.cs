using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class MenuLayout
{
    private const int Width = 80;
    private const int NumberWidth = 5;
    private const int NameWidth = 53;
    private const int WordsWidth = 5;
    private const int ColumnGap = 2;
    private const int SeparatorPadding = 6;
    private const char Underscore = '_';
    private const char SeparatorFill = '=';
    private const string Ellipsis = "…";

    internal static string HeaderLine() => Columns("No.", "File name", "Words", "Completions");

    internal static string Underline() => new(Underscore, Width);

    internal static string RowLine(MenuRow row) =>
        Columns(
            Number(row.Number),
            Cut(row.File.Name, NameWidth),
            Number(row.Words),
            Number(row.Completions));

    internal static string SeparatorLine(string category)
    {
        var title = $" {Cut(category.ToUpperInvariant(), Width - SeparatorPadding)} ";
        var fill = Width - Length(title);
        var left = fill / 2;
        return new string(SeparatorFill, left) + title + new string(SeparatorFill, fill - left);
    }

    private static string Columns(string number, string name, string words, string completions)
    {
        var line = new StringBuilder()
            .Append(Pad(number, NumberWidth + ColumnGap))
            .Append(Pad(name, NameWidth + ColumnGap))
            .Append(Pad(words, WordsWidth + ColumnGap))
            .Append(completions);
        return line.ToString().TrimEnd(' ');
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Pad(string text, int width) => text + new string(' ', Math.Max(0, width - Length(text)));

    private static string Cut(string text, int width)
    {
        var info = new StringInfo(text);
        return info.LengthInTextElements <= width
            ? text
            : info.SubstringByTextElements(0, width - 1) + Ellipsis;
    }

    private static int Length(string text) => new StringInfo(text).LengthInTextElements;
}
