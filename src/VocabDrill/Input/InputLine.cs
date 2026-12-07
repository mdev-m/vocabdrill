namespace VocabDrill;

internal abstract record InputLine
{
    private InputLine()
    {
    }

    internal sealed record Entered(string Text) : InputLine;

    internal sealed record Escaped : InputLine;

    internal sealed record PreviousPage : InputLine;

    internal sealed record NextPage : InputLine;

    internal sealed record Refresh : InputLine;
}
