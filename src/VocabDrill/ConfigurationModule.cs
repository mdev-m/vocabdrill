using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class ConfigurationModule
{
    private const string ConfigFolderName = "configuration";
    private const string ConfigFileName = "config.json";
    private const string ThemesFolderName = "themes";
    private const string ThemeFileExtension = ".json";
    private const int MinimumCount = 1;
    private const int MaximumCount = 99;

    internal static Config? Load(string appFolder)
    {
        var configFolder = Path.Combine(appFolder, ConfigFolderName);
        if (!ContentFile.TryReadBytes(Path.Combine(configFolder, ConfigFileName), File.ReadAllBytes, out var bytes, out _))
        {
            return null;
        }

        var config = Parse(ContentFile.WithoutBom(bytes));
        return config is not null && IsKnownTheme(config.Theme, Path.Combine(configFolder, ThemesFolderName))
            ? config
            : null;
    }

    internal static Config Restore(string appFolder)
    {
        var configFolder = Path.Combine(appFolder, ConfigFolderName);
        try
        {
            Directory.CreateDirectory(configFolder);
            File.WriteAllText(Path.Combine(configFolder, ConfigFileName), Defaults.ConfigText);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        return Defaults.DefaultConfig;
    }

    private static Config? Parse(ReadOnlyMemory<byte> bytes)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !JsonFields.TryGetInt32InRange(root, "WordRepetitionsAmount", MinimumCount, MaximumCount, out var wordRepetitionsAmount)
                || !JsonFields.TryGetInt32InRange(root, "FileCompletionsForSuccess", MinimumCount, MaximumCount, out var fileCompletionsForSuccess)
                || !JsonFields.TryGetString(root, "Theme", out var theme)
                || !JsonFields.TryGetString(root, "TargetLanguage", out var targetLanguage)
                || !JsonFields.TryGetString(root, "Voice", out var voice)
                || !TargetLanguagePattern().IsMatch(targetLanguage))
            {
                return null;
            }

            return new Config(wordRepetitionsAmount, fileCompletionsForSuccess, theme, targetLanguage, voice);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsKnownTheme(string theme, string themesFolder)
    {
        if (theme.Length == 0)
        {
            return false;
        }

        return Defaults.BuiltInThemes.Any(builtIn => builtIn.Key == theme) || ThemeFileExists(theme, themesFolder);
    }

    private static bool ThemeFileExists(string theme, string themesFolder)
    {
        var fileName = theme + ThemeFileExtension;
        try
        {
            return Directory.EnumerateFiles(themesFolder)
                .Any(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.Ordinal));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"^[a-z]{2}_[A-Z]{2}\z")]
    private static partial Regex TargetLanguagePattern();
}
