using System.Globalization;

namespace VocabDrill.Tests.Support;

internal sealed class MenuRandom : Random
{
    private const int HexDigitCount = 16;

    private readonly Queue<int> _idDigits = new();
    private readonly Queue<int> _picks = new();

    public MenuRandom WithId(string id)
    {
        foreach (var digit in id)
        {
            _idDigits.Enqueue(int.Parse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        return this;
    }

    public MenuRandom WithPicks(params int[] picks)
    {
        foreach (var pick in picks)
        {
            _picks.Enqueue(pick);
        }

        return this;
    }

    public override int Next(int maxValue)
    {
        if (maxValue == HexDigitCount && _idDigits.Count > 0)
        {
            return _idDigits.Dequeue();
        }

        if (_picks.Count == 0)
        {
            throw new InvalidOperationException($"No scripted File ID digits or practice picks are left for Next({maxValue}).");
        }

        var pick = _picks.Dequeue();
        if (pick >= maxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(maxValue), maxValue, $"The scripted pick {pick} is out of range.");
        }

        return pick;
    }
}
