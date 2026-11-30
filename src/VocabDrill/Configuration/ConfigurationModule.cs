using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class ConfigurationModule
{
    private const int MinimumCount = 1;
    private const int MaximumCount = 99;

    private static readonly OptionalField AutoPlayField = new(nameof(Config.AutoPlay), Defaults.DefaultConfig.AutoPlay);

    private static readonly OptionalField DisplayVocabularyOnStartField =
        new(nameof(Config.DisplayVocabularyOnStart), Defaults.DefaultConfig.DisplayVocabularyOnStart);

    private static readonly OptionalField[] OptionalFields = [AutoPlayField, DisplayVocabularyOnStartField];

    private static readonly JsonWriterOptions CompletedFileFormat = new()
    {
        Indented = true,
        IndentSize = 2,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    internal static Config? Load(string appFolder) => TryReadValid(appFolder, out _, out var config) ? config : null;

    internal static void CompleteOptionalFields(string appFolder)
    {
        if (!TryReadValid(appFolder, out var json, out _))
        {
            return;
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var missing = OptionalFields.Where(field => !root.TryGetProperty(field.Name, out _)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var path = ConfigPath(appFolder);
        if (IsWriteProtected(path))
        {
            return;
        }

        AtomicFile.TryReplace(path, Completed(root, missing));
    }

    internal static Config Restore(string appFolder)
    {
        WriteIgnoringFailures(() =>
        {
            Directory.CreateDirectory(Path.Combine(appFolder, AppPaths.ConfigFolder));
            File.WriteAllText(ConfigPath(appFolder), Defaults.ConfigText);
        });

        return Defaults.DefaultConfig;
    }

    private static string ConfigPath(string appFolder) => Path.Combine(appFolder, AppPaths.ConfigFolder, AppPaths.ConfigFile);

    private static bool TryReadValid(string appFolder, out ReadOnlyMemory<byte> json, [NotNullWhen(true)] out Config? config)
    {
        json = default;
        config = null;
        if (!ContentFile.TryReadBytes(ConfigPath(appFolder), File.ReadAllBytes, out var bytes, out _))
        {
            return false;
        }

        json = ContentFile.WithoutBom(bytes);
        var parsed = Parse(json);
        if (parsed is null || !IsKnownTheme(parsed.Theme, Path.Combine(appFolder, AppPaths.ConfigFolder, AppPaths.ThemesFolder)))
        {
            return false;
        }

        config = parsed;
        return true;
    }

    private static byte[] Completed(JsonElement root, IEnumerable<OptionalField> missing)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, CompletedFileFormat))
        {
            writer.WriteStartObject();
            foreach (var property in root.EnumerateObject())
            {
                property.WriteTo(writer);
            }

            foreach (var field in missing)
            {
                writer.WriteBoolean(field.Name, field.Default);
            }

            writer.WriteEndObject();
        }

        buffer.Write("\n"u8);
        return buffer.WrittenSpan.ToArray();
    }

    private static void WriteIgnoringFailures(Action write)
    {
        try
        {
            write();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static bool IsWriteProtected(string path) =>
        !OperatingSystem.IsWindows() && !File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserWrite);

    private static Config? Parse(ReadOnlyMemory<byte> bytes) => JsonFields.ParseObject(bytes, ConfigFrom);

    private static Config? ConfigFrom(JsonElement root)
    {
        if (!JsonFields.TryGetInt32InRange(root, nameof(Config.WordRepetitionsAmount), MinimumCount, MaximumCount, out var wordRepetitionsAmount)
            || !JsonFields.TryGetInt32InRange(root, nameof(Config.FileCompletionsForSuccess), MinimumCount, MaximumCount, out var fileCompletionsForSuccess)
            || !JsonFields.TryGetString(root, nameof(Config.Theme), out var theme)
            || !JsonFields.TryGetString(root, nameof(Config.TargetLanguage), out var targetLanguage)
            || !JsonFields.TryGetString(root, nameof(Config.Voice), out var voice)
            || !TryGetOptional(root, AutoPlayField, out var autoPlay)
            || !TryGetOptional(root, DisplayVocabularyOnStartField, out var displayVocabularyOnStart)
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

    private static bool TryGetOptional(JsonElement root, OptionalField field, out bool value) =>
        JsonFields.TryGetOptionalBoolean(root, field.Name, field.Default, out value);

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

    private sealed record OptionalField(string Name, bool Default);
}
