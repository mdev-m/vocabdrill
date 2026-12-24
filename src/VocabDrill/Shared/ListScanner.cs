namespace VocabDrill;

internal static class ListScanner
{
    internal static void SkipSpaces(string input, ref int position)
    {
        while (position < input.Length && input[position] == ' ')
        {
            position++;
        }
    }

    internal static ReadOnlySpan<char> ReadDigits(string input, ref int position)
    {
        SkipSpaces(input, ref position);
        var start = position;
        while (position < input.Length && char.IsAsciiDigit(input[position]))
        {
            position++;
        }

        return input.AsSpan(start, position - start);
    }

    internal static ListStep NextItem(string input, ref int position, string separators)
    {
        SkipSpaces(input, ref position);
        if (position == input.Length)
        {
            return ListStep.End;
        }

        if (!separators.Contains(input[position], StringComparison.Ordinal))
        {
            return ListStep.Invalid;
        }

        position++;
        SkipSpaces(input, ref position);
        return position < input.Length ? ListStep.Next : ListStep.End;
    }
}
