namespace VocabDrill.Tests.Support;

internal sealed record ProcessCall(string FileName, IReadOnlyList<string> Arguments);

internal sealed class FakeProcessRunner : IProcessRunner
{
    private readonly bool _runSucceeds;
    private readonly string _output;
    private readonly Exception? _startException;

    private FakeProcessRunner(bool runSucceeds, string output, Exception? startException)
    {
        _runSucceeds = runSucceeds;
        _output = output;
        _startException = startException;
    }

    public List<ProcessCall> RunCalls { get; } = [];

    public List<ProcessCall> StartCalls { get; } = [];

    public static FakeProcessRunner Succeeding(string output) => new(true, output, null);

    public static FakeProcessRunner Failing(string output) => new(false, output, null);

    public static FakeProcessRunner StartThrowing(Exception exception) => new(true, string.Empty, exception);

    public bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output)
    {
        RunCalls.Add(new ProcessCall(fileName, [.. arguments]));
        output = _output;
        return _runSucceeds;
    }

    public void Start(string fileName, IReadOnlyList<string> arguments)
    {
        StartCalls.Add(new ProcessCall(fileName, [.. arguments]));
        if (_startException is not null)
        {
            throw _startException;
        }
    }
}
