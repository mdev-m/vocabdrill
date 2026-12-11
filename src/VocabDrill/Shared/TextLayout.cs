using System.Globalization;

namespace VocabDrill;

internal static class TextLayout
{
    internal const int Width = 80;
    private const int SeparatorPadding = 6;
    private const char SeparatorFill = '=';
    private const string Ellipsis = "…";
    private const char Underscore = '_';

    internal static string Underline() => new(Underscore, Width);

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
        var elements = TextElements(line);
        var start = 0;
        List<string> lines = [];
        while (elements.Count - start > width)
        {
            var space = LastSpace(elements, start, width);
            var take = space ?? width;
            lines.Add(string.Concat(elements.GetRange(start, take)));
            start += space is null ? take : take + 1;
        }

        lines.Add(string.Concat(elements.GetRange(start, elements.Count - start)));
        return lines;
    }

    private static List<string> TextElements(string text)
    {
        List<string> elements = [];
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            elements.Add(enumerator.GetTextElement());
        }

        return elements;
    }

    private static int? LastSpace(List<string> elements, int start, int width)
    {
        for (var offset = width; offset > 0; offset--)
        {
            if (elements[start + offset] == " ")
            {
                return offset;
            }
        }

        return null;
    }

    internal static int Length(string text) => new StringInfo(text).LengthInTextElements;
}
