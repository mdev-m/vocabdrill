namespace VocabDrill;

internal abstract record CategoryChoice
{
    private CategoryChoice()
    {
    }

    internal sealed record All : CategoryChoice;

    internal sealed record Chosen(IReadOnlyList<long> CategoryIds) : CategoryChoice;
}
