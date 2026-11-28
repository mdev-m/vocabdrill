using System.Globalization;

namespace VocabDrill.Tests.Support;

internal sealed class MenuRandom : Random
{
    private const int HexDigitCount = 16;

    private readonly Queue<int> _idDigits = new();

    public MenuRandom WithId(string id)
    {
        foreach (var digit in id)
        {
            _idDigits.Enqueue(int.Parse(digit.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        return this;
    }

    public override int Next(int maxValue)
    {
        if (maxValue != HexDigitCount)
        {
            throw new ArgumentOutOfRangeException(nameof(maxValue), maxValue, "Only File ID digits are scripted.");
        }

        if (_idDigits.Count == 0)
        {
            throw new InvalidOperationException("No scripted File ID digits are left.");
        }

        return _idDigits.Dequeue();
    }
}
