using System.Text;

namespace VocabDrill.Tests.Support;

internal sealed class ScriptedTerminal(params ConsoleKeyInfo[] keys) : ITerminal
{
    private readonly Queue<ConsoleKeyInfo> _keys = new(keys);
    private readonly StringBuilder _output = new();

    public string Output => _output.ToString();

    public int RemainingKeys => _keys.Count;

    public ConsoleKeyInfo ReadKey()
    {
        if (_keys.Count == 0)
        {
            throw new InvalidOperationException($"The key script ran out after output \"{Output}\".");
        }

        return _keys.Dequeue();
    }

    public void Write(string text)
    {
        _output.Append(text);
    }
}
