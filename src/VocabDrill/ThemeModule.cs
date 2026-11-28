using System.Globalization;

namespace VocabDrill;

internal static class ThemeModule
{
    internal const string Reset = "\u001b[0m";

    private const int ForegroundCode = 38;
    private const int BackgroundCode = 48;

    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];

    internal static ThemeLoad Load(string appFolder, string name) => throw new NotImplementedException();

    internal static bool IsTrueColor(string? colorTerm) => colorTerm is "truecolor" or "24bit";

    internal static int Nearest256(string color)
    {
        var (r, g, b) = Parse(color);
        var best = 16;
        var bestDistance = int.MaxValue;
        for (var index = 16; index <= 255; index++)
        {
            var (pr, pg, pb) = PaletteColor(index);
            var distance = Square(r - pr) + Square(g - pg) + Square(b - pb);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }

        return best;
    }

    internal static string Foreground(string color, bool trueColor) => Sequence(ForegroundCode, color, trueColor);

    internal static string Background(string color, bool trueColor) => Sequence(BackgroundCode, color, trueColor);

    private static string Sequence(int code, string color, bool trueColor)
    {
        if (!trueColor)
        {
            return string.Create(CultureInfo.InvariantCulture, $"\u001b[{code};5;{Nearest256(color)}m");
        }

        var (r, g, b) = Parse(color);
        return string.Create(CultureInfo.InvariantCulture, $"\u001b[{code};2;{r};{g};{b}m");
    }

    private static (int R, int G, int B) Parse(string color) =>
        (Channel(color, 1), Channel(color, 3), Channel(color, 5));

    private static int Channel(string color, int start) =>
        int.Parse(color.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

    private static (int R, int G, int B) PaletteColor(int index)
    {
        if (index >= 232)
        {
            var gray = 8 + (10 * (index - 232));
            return (gray, gray, gray);
        }

        var cube = index - 16;
        return (CubeLevels[cube / 36], CubeLevels[cube / 6 % 6], CubeLevels[cube % 6]);
    }

    private static int Square(int value) => value * value;
}
