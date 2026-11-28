using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class ThemeModule
{
    internal const string Reset = "\u001b[0m";

    private const int ForegroundCode = 38;
    private const int BackgroundCode = 48;

    private const string ThemesFolderName = "configuration/themes";
    private const string ThemeFileExtension = ".json";
    private const string FallbackThemeName = "Dark";

    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];

    internal static ThemeLoad Load(string appFolder, string name)
    {
        var themesFolder = Path.Combine(appFolder, ThemesFolderName);
        var path = Path.Combine(themesFolder, name + ThemeFileExtension);
        var fileTheme = ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out _)
            ? Parse(ContentFile.WithoutBom(bytes))
            : null;
        if (fileTheme is not null)
        {
            return new ThemeLoad(fileTheme, false);
        }

        var builtIn = FindBuiltIn(name);
        if (builtIn is null)
        {
            return new ThemeLoad(FindBuiltIn(FallbackThemeName)!, true);
        }

        Recreate(themesFolder, path, builtIn);
        return new ThemeLoad(builtIn, false);
    }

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

    private static Theme? FindBuiltIn(string name) =>
        Defaults.BuiltInThemes.FirstOrDefault(builtIn => builtIn.Key == name).Value;

    private static Theme? Parse(ReadOnlyMemory<byte> bytes)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !TryGetColor(root, nameof(Theme.Background), out var background)
                || !TryGetColor(root, nameof(Theme.Text), out var text)
                || !TryGetColor(root, nameof(Theme.Success), out var success)
                || !TryGetColor(root, nameof(Theme.Error), out var error))
            {
                return null;
            }

            return new Theme(background, text, success, error);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryGetColor(JsonElement element, string name, out string color)
    {
        color = "";
        if (!JsonFields.TryGetString(element, name, out var value) || !ColorPattern().IsMatch(value))
        {
            return false;
        }

        color = value;
        return true;
    }

    private static void Recreate(string themesFolder, string path, Theme theme)
    {
        try
        {
            Directory.CreateDirectory(themesFolder);
            File.WriteAllText(path, Layout(theme));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string Layout(Theme theme) =>
        "{\n" +
        $"  \"Background\": \"{theme.Background}\",\n" +
        $"  \"Text\": \"{theme.Text}\",\n" +
        $"  \"Success\": \"{theme.Success}\",\n" +
        $"  \"Error\": \"{theme.Error}\"\n" +
        "}\n";

    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}\z")]
    private static partial Regex ColorPattern();
}
