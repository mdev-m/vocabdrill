using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class ThemeModule
{
    internal const string Reset = "\u001b[0m";
    internal const string ClearScreen = "\u001b[2J\u001b[H";
    internal const string ClearScreenAndScrollback = "\u001b[2J\u001b[3J\u001b[H";
    internal const string Italic = "\u001b[3m";
    internal const string ItalicOff = "\u001b[23m";
    internal const string ClearToEnd = "\u001b[J";
    internal const string ClearLine = "\r\u001b[2K";

    internal static string CursorUp(int rows) => string.Create(CultureInfo.InvariantCulture, $"\u001b[{rows}A");

    private const int ForegroundCode = 38;
    private const int BackgroundCode = 48;

    private const int FirstPaletteIndex = 16;
    private const int LastPaletteIndex = 255;
    private const int FirstGrayIndex = 232;
    private const int GrayStart = 8;
    private const int GrayStep = 10;
    private const int MutedTextPercent = 55;
    private const int MutedBackgroundPercent = 45;
    private const int Percent = 100;

    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];

    internal static ThemeLoad Load(string appFolder, string name)
    {
        var themesFolder = ThemesFolder(appFolder);
        var path = ThemePath(themesFolder, name);
        var builtIn = FindBuiltIn(name);
        var fileTheme = ReadTheme(path, builtIn);
        if (fileTheme is not null)
        {
            return new ThemeLoad(fileTheme, false);
        }

        if (builtIn is null)
        {
            return new ThemeLoad(Defaults.Dark, true);
        }

        Recreate(themesFolder, path, builtIn);
        return new ThemeLoad(builtIn, false);
    }

    internal static void RestoreBuiltIns(string appFolder)
    {
        var themesFolder = ThemesFolder(appFolder);
        foreach (var (name, builtIn) in Defaults.BuiltInThemes)
        {
            var path = ThemePath(themesFolder, name);
            if (ReadTheme(path, builtIn) is null)
            {
                Recreate(themesFolder, path, builtIn);
            }
        }
    }

    private static string ThemesFolder(string appFolder) =>
        Path.Combine(appFolder, AppPaths.ConfigFolder, AppPaths.ThemesFolder);

    private static string ThemePath(string themesFolder, string name) =>
        Path.Combine(themesFolder, name + AppPaths.JsonExtension);

    private static Theme? ReadTheme(string path, Theme? builtIn) =>
        ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out _)
            ? ParseTheme(ContentFile.WithoutBom(bytes), builtIn?.Notes)
            : null;

    internal static bool IsTrueColor(string? colorTerm, string? wtSession) =>
        colorTerm is "truecolor" or "24bit" || !string.IsNullOrEmpty(wtSession);

    internal static int Nearest256(string color)
    {
        var (r, g, b) = ParseRgb(color);
        var best = FirstPaletteIndex;
        var bestDistance = int.MaxValue;
        for (var index = FirstPaletteIndex; index <= LastPaletteIndex; index++)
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

    internal static string Muted(Theme theme)
    {
        var (tr, tg, tb) = ParseRgb(theme.Text);
        var (br, bg, bb) = ParseRgb(theme.Background);
        return string.Create(CultureInfo.InvariantCulture, $"#{Mix(tr, br):X2}{Mix(tg, bg):X2}{Mix(tb, bb):X2}");
    }

    private static int Mix(int text, int background) =>
        ((MutedTextPercent * text) + (MutedBackgroundPercent * background) + (Percent / 2)) / Percent;

    internal static string Foreground(string color, bool trueColor) => Sequence(ForegroundCode, color, trueColor);

    internal static string Background(string color, bool trueColor) => Sequence(BackgroundCode, color, trueColor);

    private static string Sequence(int code, string color, bool trueColor)
    {
        if (!trueColor)
        {
            return string.Create(CultureInfo.InvariantCulture, $"\u001b[{code};5;{Nearest256(color)}m");
        }

        var (r, g, b) = ParseRgb(color);
        return string.Create(CultureInfo.InvariantCulture, $"\u001b[{code};2;{r};{g};{b}m");
    }

    private static (int R, int G, int B) ParseRgb(string color) =>
        (Channel(color, 1), Channel(color, 3), Channel(color, 5));

    private static int Channel(string color, int start) =>
        int.Parse(color.AsSpan(start, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

    private static (int R, int G, int B) PaletteColor(int index)
    {
        if (index >= FirstGrayIndex)
        {
            var gray = GrayStart + (GrayStep * (index - FirstGrayIndex));
            return (gray, gray, gray);
        }

        var cube = index - FirstPaletteIndex;
        return (CubeLevels[cube / 36], CubeLevels[cube / 6 % 6], CubeLevels[cube % 6]);
    }

    private static int Square(int value) => value * value;

    private static Theme? FindBuiltIn(string name) =>
        Defaults.BuiltInThemes.FirstOrDefault(builtIn => builtIn.Key == name).Value;

    private static Theme? ParseTheme(ReadOnlyMemory<byte> bytes, string? builtInNotes) =>
        JsonFields.ParseObject(bytes, root => ThemeFrom(root, builtInNotes));

    private static Theme? ThemeFrom(JsonElement root, string? builtInNotes)
    {
        if (!TryGetColor(root, nameof(Theme.Background), out var background)
            || !TryGetColor(root, nameof(Theme.Text), out var text)
            || !TryGetColor(root, nameof(Theme.Success), out var success)
            || !TryGetColor(root, nameof(Theme.Error), out var error)
            || !TryGetOptionalColor(root, nameof(Theme.Notes), builtInNotes ?? text, out var notes))
        {
            return null;
        }

        return new Theme(background, text, success, error, notes);
    }

    private static bool TryGetOptionalColor(JsonElement element, string name, string fallback, [NotNullWhen(true)] out string? color)
    {
        if (!element.TryGetProperty(name, out _))
        {
            color = fallback;
            return true;
        }

        return TryGetColor(element, name, out color);
    }

    private static bool TryGetColor(JsonElement element, string name, [NotNullWhen(true)] out string? color) =>
        JsonFields.TryGetString(element, name, out color) && ColorPattern().IsMatch(color);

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
        $"  \"Error\": \"{theme.Error}\",\n" +
        $"  \"Notes\": \"{theme.Notes}\"\n" +
        "}\n";

    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}\z")]
    private static partial Regex ColorPattern();
}
