using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class ConfigurationModule
{
    private const int MinimumCount = 1;
    private const int MaximumCount = 99;

    internal static Config? Load(string appFolder)
    {
        var configFolder = Path.Combine(appFolder, AppPaths.ConfigFolder);
        if (!ContentFile.TryReadBytes(Path.Combine(configFolder, AppPaths.ConfigFile), File.ReadAllBytes, out var bytes, out _))
        {
            return null;
        }

        var config = Parse(ContentFile.WithoutBom(bytes));
        return config is not null && IsKnownTheme(config.Theme, Path.Combine(configFolder, AppPaths.ThemesFolder))
            ? config
            : null;
    }

    internal static void CompleteOptionalFields(string appFolder) => throw new NotImplementedException();

    internal static Config Restore(string appFolder)
    {
        var configFolder = Path.Combine(appFolder, AppPaths.ConfigFolder);
        try
        {
            Directory.CreateDirectory(configFolder);
            File.WriteAllText(Path.Combine(configFolder, AppPaths.ConfigFile), Defaults.ConfigText);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        return Defaults.DefaultConfig;
    }

    private static Config? Parse(ReadOnlyMemory<byte> bytes) => JsonFields.ParseObject(bytes, ConfigFrom);

    private static Config? ConfigFrom(JsonElement root)
    {
        if (!JsonFields.TryGetInt32InRange(root, nameof(Config.WordRepetitionsAmount), MinimumCount, MaximumCount, out var wordRepetitionsAmount)
            || !JsonFields.TryGetInt32InRange(root, nameof(Config.FileCompletionsForSuccess), MinimumCount, MaximumCount, out var fileCompletionsForSuccess)
            || !JsonFields.TryGetString(root, nameof(Config.Theme), out var theme)
            || !JsonFields.TryGetString(root, nameof(Config.TargetLanguage), out var targetLanguage)
            || !JsonFields.TryGetString(root, nameof(Config.Voice), out var voice)
            || !JsonFields.TryGetOptionalBoolean(root, nameof(Config.AutoPlay), Defaults.DefaultConfig.AutoPlay, out var autoPlay)
            || !JsonFields.TryGetOptionalBoolean(root, nameof(Config.DisplayVocabularyOnStart), Defaults.DefaultConfig.DisplayVocabularyOnStart, out var displayVocabularyOnStart)
            || !TargetLanguagePattern().IsMatch(targetLanguage))
        {
            return null;
        }

        return new Config(
            wordRepetitionsAmount,
            fileCompletionsForSuccess,
            theme,
            targetLanguage,
            voice,
            AutoPlay: autoPlay,
            DisplayVocabularyOnStart: displayVocabularyOnStart);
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
        var fileName = theme + AppPaths.JsonExtension;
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
