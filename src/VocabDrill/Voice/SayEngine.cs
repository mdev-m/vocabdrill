using System.ComponentModel;

namespace VocabDrill;

internal sealed class SayEngine(IProcessRunner runner) : ISpeechEngine
{
    private const string SayPath = "/usr/bin/say";

    private readonly IProcessRunner _runner = runner;

    public IReadOnlyList<SystemVoice> ListVoices()
    {
        if (!_runner.TryRun(SayPath, ["-v", "?"], out var output))
        {
            return [];
        }

        return output.Split('\n').Select(ParseLine).OfType<SystemVoice>().ToList();
    }

    public void Speak(string voice, string text)
    {
        try
        {
            _runner.Start(SayPath, ["-v", voice, text]);
        }
        catch (Win32Exception)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static SystemVoice? ParseLine(string line)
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
        return new SystemVoice(name, locale);
    }
}
