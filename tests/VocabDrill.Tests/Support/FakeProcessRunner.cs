namespace VocabDrill.Tests.Support;

internal sealed record ProcessCall(string FileName, IReadOnlyList<string> Arguments);

internal sealed class FakeProcessRunner : IProcessRunner
{
    private readonly bool _runSucceeds;
    private readonly string _output;
    private readonly Exception? _startException;
    private readonly string? _failingArgument;

    private FakeProcessRunner(bool runSucceeds, string output, Exception? startException, string? failingArgument = null)
    {
        _runSucceeds = runSucceeds;
        _output = output;
        _startException = startException;
        _failingArgument = failingArgument;
    }

    public List<ProcessCall> RunCalls { get; } = [];

    public List<ProcessCall> StartCalls { get; } = [];

    public List<string> SoundEvents { get; } = [];

    public static FakeProcessRunner Succeeding(string output) => new(true, output, null);

    public static FakeProcessRunner Failing(string output) => new(false, output, null);

    public static FakeProcessRunner StartThrowing(Exception exception) => new(true, string.Empty, exception);

    public static FakeProcessRunner StartThrowingFor(string lastArgument, Exception exception) =>
        new(true, string.Empty, exception, lastArgument);

    public bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output)
    {
        RunCalls.Add(new ProcessCall(fileName, [.. arguments]));
        output = _output;
        return _runSucceeds;
    }

    public Action Start(string fileName, IReadOnlyList<string> arguments)
    {
        StartCalls.Add(new ProcessCall(fileName, [.. arguments]));
        var sound = arguments[^1];
        SoundEvents.Add($"start {sound}");
        if (_startException is not null && (_failingArgument is null || _failingArgument == sound))
        {
            throw _startException;
        }

        return () => SoundEvents.Add($"stop {sound}");
    }
}
