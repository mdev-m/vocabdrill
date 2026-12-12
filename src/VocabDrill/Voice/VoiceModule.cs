using System.Text.RegularExpressions;

namespace VocabDrill;

internal static partial class VoiceModule
{
    internal static VoiceResolution Resolve(ISpeechEngine speech, string voice, string targetLanguage)
    {
        var voices = speech.ListVoices();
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

    internal static void Speak(ISpeechEngine speech, string voice, string text)
    {
        var spoken = SpokenText(text);
        if (spoken.Length == 0)
        {
            return;
        }

        speech.Speak(voice, spoken);
    }

    private static string SpokenText(string text) =>
        Whitespace.Collapse(Parentheses().Replace(text, string.Empty));

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parentheses();
}
