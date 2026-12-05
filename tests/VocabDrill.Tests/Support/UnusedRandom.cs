namespace VocabDrill.Tests.Support;

internal sealed class UnusedRandom : Random
{
    public override int Next() => throw Used();

    public override int Next(int maxValue) => throw Used();

    public override int Next(int minValue, int maxValue) => throw Used();

    public override double NextDouble() => throw Used();

    private static InvalidOperationException Used() => new("The random must not be used.");
}
