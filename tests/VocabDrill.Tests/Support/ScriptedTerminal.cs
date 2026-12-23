using System.Text;

namespace VocabDrill.Tests.Support;

internal sealed class ScriptedTerminal : ITerminal
{
    private readonly Queue<Step> _steps = new();
    private readonly StringBuilder _output = new();
    private readonly List<(string Text, Action Action)> _writeHooks = [];

    public ScriptedTerminal(params ConsoleKeyInfo[] keys)
    {
        Press(keys);
    }

    public int Width { get; set; } = 80;

    public int Height { get; set; } = 24;

    public bool WritesFail { get; set; }

    public string Output => _output.ToString();

    public int RemainingKeys => _steps.Count(step => step.Action is null);

    public ScriptedTerminal Press(params ConsoleKeyInfo[] keys)
    {
        foreach (var key in keys)
        {
            _steps.Enqueue(new Step(key, null));
        }

        return this;
    }

    public ScriptedTerminal Type(string text) => Press(Keys.Text(text));

    public ScriptedTerminal QuitMenu() => Press(Keys.Escape, Keys.Char('y'));

    public ScriptedTerminal StartPractice(string file, string repetitions) =>
        Type(file).Press(Keys.Enter).Type(repetitions).Press(Keys.Enter).KeepShuffle();

    public ScriptedTerminal KeepShuffle() => Press(Keys.Enter);

    public ScriptedTerminal Answer(params string[] answers)
    {
        foreach (var answer in answers)
        {
            Type(answer).Press(Keys.Enter);
        }

        return this;
    }

    public ScriptedTerminal Do(Action action)
    {
        _steps.Enqueue(new Step(default, action));
        return this;
    }

    public ScriptedTerminal AfterWriting(string text, Action action)
    {
        _writeHooks.Add((text, action));
        return this;
    }

    public ConsoleKeyInfo ReadKey()
    {
        while (_steps.Count > 0)
        {
            var step = _steps.Dequeue();
            if (step.Action is null)
            {
                return step.Key;
            }

            step.Action();
        }

        throw new InvalidOperationException($"The key script ran out after output \"{Output}\".");
    }

    public void Write(string text)
    {
        if (WritesFail)
        {
            throw new IOException("The terminal is closed.");
        }

        _output.Append(text);
        var hooks = _writeHooks.Where(hook => text.Contains(hook.Text, StringComparison.Ordinal)).ToList();
        foreach (var hook in hooks)
        {
            _writeHooks.Remove(hook);
            hook.Action();
        }
    }

    private sealed record Step(ConsoleKeyInfo Key, Action? Action);
}
