using System.ComponentModel;
using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class VoiceModule
{
    private const string SayPath = "/usr/bin/say";

    internal static VoiceResolution Resolve(IProcessRunner runner, string voice, string targetLanguage)
    {
        var voices = ListVoices(runner);
        if (voice.Length > 0)
        {
            var named = voices.FirstOrDefault(v => string.Equals(v.Name, voice, StringComparison.OrdinalIgnoreCase));
            return named is null
                ? new VoiceResolution.Unavailable(voice)
                : new VoiceResolution.Available(named.Name);
        }

        var byLocale = voices.FirstOrDefault(v => string.Equals(v.Locale, targetLanguage, StringComparison.Ordinal));
        return byLocale is null
            ? new VoiceResolution.Unavailable(targetLanguage)
            : new VoiceResolution.Available(byLocale.Name);
    }

    internal static void Speak(IProcessRunner runner, string voice, string text)
    {
        var spoken = SpokenText(text);
        if (spoken.Length == 0)
        {
            return;
        }

        try
        {
            runner.Start(SayPath, ["-v", voice, spoken]);
        }
        catch (Win32Exception)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static string SpokenText(string text) =>
        Whitespace.Collapse(Parentheses().Replace(text, string.Empty));

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parentheses();

    private static List<ListedVoice> ListVoices(IProcessRunner runner)
    {
        if (!runner.TryRun(SayPath, ["-v", "?"], out var output))
        {
            return [];
        }

        return output.Split('\n').Select(ParseLine).OfType<ListedVoice>().ToList();
    }

    private static ListedVoice? ParseLine(string line)
    {
        var hash = line.IndexOf('#', StringComparison.Ordinal);
        var text = (hash < 0 ? line : line[..hash]).Trim();
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2)
        {
            return null;
        }

        var locale = words[^1];
        var name = text[..^locale.Length].TrimEnd();
        return new ListedVoice(name, locale);
    }

    private sealed record ListedVoice(string Name, string Locale);
}
