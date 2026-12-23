using System.Globalization;

namespace VocabDrill;

internal static class InvariantNumber
{
    internal static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
}
