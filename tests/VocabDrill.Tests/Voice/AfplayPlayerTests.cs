using System.ComponentModel;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AfplayPlayerTests
{
    [Theory]
    [InlineData("/Users/me/vocabdrill/content/French/cat/cat.wav")]
    [InlineData("/Users/me/vocabdrill/content/French/summer words/l'été.wav")]
    [InlineData("/Users/me/vocabdrill/content/French/ça coûte/5 $ ; c'est \"cher\".wav")]
    public void Play_Path_StartsAfplayWithPathAsOneArgument(string path)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new AfplayPlayer(runner).Play(path);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal("/usr/bin/afplay", call.FileName);
        Assert.Equal([path], call.Arguments);
    }

    [Fact]
    public void Play_Always_RunsNoWaitingProcess()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new AfplayPlayer(runner).Play("/Users/me/vocabdrill/content/French/cat/cat.wav");

        Assert.Empty(runner.RunCalls);
    }

    [Fact]
    public void Play_StartThrowsWin32Exception_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        var exception = Record.Exception(() => new AfplayPlayer(runner).Play("/Users/me/vocabdrill/content/French/cat/cat.wav"));

        Assert.Null(exception);
    }

    [Fact]
    public void Play_StartThrowsInvalidOperationException_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new InvalidOperationException("No file name was specified."));

        var exception = Record.Exception(() => new AfplayPlayer(runner).Play("/Users/me/vocabdrill/content/French/cat/cat.wav"));

        Assert.Null(exception);
    }

    [Fact]
    public void Play_StartThrows_StillAttemptedStartOnce()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        Record.Exception(() => new AfplayPlayer(runner).Play("/Users/me/vocabdrill/content/French/cat/cat.wav"));

        Assert.Single(runner.StartCalls);
    }
}
