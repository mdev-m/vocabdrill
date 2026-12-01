using System.Globalization;

namespace VocabDrill;

internal static class TextLayout
{
    internal const int Width = 80;
    private const int SeparatorPadding = 6;
    private const char SeparatorFill = '=';
    private const string Ellipsis = "…";

    internal static string SeparatorLine(string title)
    {
        var text = $" {Cut(title.ToUpperInvariant(), Width - SeparatorPadding)} ";
        var fill = Width - Length(text);
        var left = fill / 2;
        return new string(SeparatorFill, left) + text + new string(SeparatorFill, fill - left);
    }

    internal static string PadRight(string text, int width) => text + new string(' ', Math.Max(0, width - Length(text)));

    internal static string Cut(string text, int width)
    {
        var info = new StringInfo(text);
        return info.LengthInTextElements <= width
            ? text
            : info.SubstringByTextElements(0, width - 1) + Ellipsis;
    }

    internal static IReadOnlyList<string> Wrap(string line, int width)
    {
        var info = new StringInfo(line);
        var start = 0;
        var remaining = info.LengthInTextElements;
        List<string> lines = [];
        while (remaining > width)
        {
            var space = LastSpace(info, start, width);
            var take = space ?? width;
            lines.Add(info.SubstringByTextElements(start, take));
            var consumed = space is null ? take : take + 1;
            start += consumed;
            remaining -= consumed;
        }

        lines.Add(remaining == 0 ? string.Empty : info.SubstringByTextElements(start, remaining));
        return lines;
    }

    private static int? LastSpace(StringInfo info, int start, int width)
    {
        for (var offset = width; offset > 0; offset--)
        {
            if (info.SubstringByTextElements(start + offset, 1) == " ")
            {
                return offset;
            }
        }

        return null;
    }

    internal static int Length(string text) => new StringInfo(text).LengthInTextElements;
}
