namespace VocabDrill.Tests.Support;

internal sealed class ScriptedRandom(int expectedMaxValue, params int[] values) : Random
{
    private readonly Queue<int> _values = new(values);

    public override int Next(int maxValue)
    {
        if (maxValue != expectedMaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(maxValue), maxValue, $"Expected Next({expectedMaxValue}).");
        }

        return _values.Dequeue();
    }
}
