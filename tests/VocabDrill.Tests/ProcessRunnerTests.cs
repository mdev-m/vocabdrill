using System.ComponentModel;
using System.Diagnostics;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ProcessRunnerTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    private readonly ProcessRunner _runner = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void TryRun_ProgramSucceeds_ReturnsTrue()
    {
        var result = _runner.TryRun("/bin/echo", ["summer", "été"], out _);

        Assert.True(result);
    }

    [Fact]
    public void TryRun_ProgramSucceeds_ReturnsStandardOutput()
    {
        _runner.TryRun("/bin/echo", ["summer", "été"], out var output);

        Assert.Equal("summer été\n", output);
    }

    [Fact]
    public void TryRun_ArgumentWithShellCharacters_PassesItLiterallyAsOneArgument()
    {
        _runner.TryRun("/bin/sh", ["-c", "printf '[%s]' \"$@\"", "sh", "l'été; $HOME", "summer"], out var output);

        Assert.Equal("[l'été; $HOME][summer]", output);
    }

    [Fact]
    public void TryRun_ArgumentWithInnerSpace_PassesItAsOneArgument()
    {
        _runner.TryRun("/bin/sh", ["-c", "printf '[%s]' \"$@\"", "sh", "summer été", "cat"], out var output);

        Assert.Equal("[summer été][cat]", output);
    }

    [Fact]
    public void TryRun_ProgramExitsWithNonZeroCode_ReturnsFalse()
    {
        var result = _runner.TryRun("/usr/bin/false", [], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryRun_ProgramDoesNotExist_ReturnsFalse()
    {
        var missing = Path.Combine(_folder.Path, "say");

        var result = _runner.TryRun(missing, ["-v", "?"], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryRun_EmptyFileName_ReturnsFalse()
    {
        var result = _runner.TryRun("", [], out _);

        Assert.False(result);
    }

    [Fact]
    public void TryRun_EmptyFileName_ReturnsEmptyOutput()
    {
        _runner.TryRun("", [], out var output);

        Assert.Equal(string.Empty, output);
    }

    [Fact]
    public void Start_ProgramDoesNotExist_ThrowsWin32Exception()
    {
        var missing = Path.Combine(_folder.Path, "say");

        Assert.Throws<Win32Exception>(() => _runner.Start(missing, ["-v", "Thomas", "chat"]));
    }

    [Fact]
    public void Start_LongRunningProgram_ReturnsWithoutWaiting()
    {
        var stopwatch = Stopwatch.StartNew();

        _runner.Start("/bin/sh", ["-c", "sleep 3"]);

        stopwatch.Stop();
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2), $"Start took {stopwatch.Elapsed}.");
    }
}
