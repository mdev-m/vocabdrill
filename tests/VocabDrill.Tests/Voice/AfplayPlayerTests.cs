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

        new AfplayPlayer(runner, new CurrentSound()).Play(path);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal("/usr/bin/afplay", call.FileName);
        Assert.Equal([path], call.Arguments);
    }

    [Fact]
    public void Play_Always_RunsNoWaitingProcess()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new AfplayPlayer(runner, new CurrentSound()).Play("/Users/me/vocabdrill/content/French/cat/cat.wav");

        Assert.Empty(runner.RunCalls);
    }

    [Fact]
    public void Play_StartThrowsWin32Exception_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        var exception = Record.Exception(() => new AfplayPlayer(runner, new CurrentSound()).Play("/Users/me/vocabdrill/content/French/cat/cat.wav"));

        Assert.Null(exception);
    }

    [Fact]
    public void Play_StartThrowsInvalidOperationException_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new InvalidOperationException("No file name was specified."));

        var exception = Record.Exception(() => new AfplayPlayer(runner, new CurrentSound()).Play("/Users/me/vocabdrill/content/French/cat/cat.wav"));

        Assert.Null(exception);
    }

    [Fact]
    public void Play_PreviousRecordingStarted_StopsItBeforeStarting()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);
        var player = new AfplayPlayer(runner, new CurrentSound());
        player.Play("/content/cat.wav");

        player.Play("/content/été.wav");

        Assert.Equal<string>(["start /content/cat.wav", "stop /content/cat.wav", "start /content/été.wav"], runner.SoundEvents);
    }

    [Fact]
    public void Play_SpeechStarted_StopsSpeechBeforeStarting()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);
        var sound = new CurrentSound();
        new SayEngine(runner, sound).Speak("Thomas", "le chat");

        new AfplayPlayer(runner, sound).Play("/content/été.wav");

        Assert.Equal<string>(["start le chat", "stop le chat", "start /content/été.wav"], runner.SoundEvents);
    }

    [Fact]
    public void Play_StartFails_StillStopsPreviousRecording()
    {
        var runner = FakeProcessRunner.StartThrowingFor("/content/été.wav", new Win32Exception(2, "No such file or directory"));
        var player = new AfplayPlayer(runner, new CurrentSound());
        player.Play("/content/cat.wav");

        player.Play("/content/été.wav");

        Assert.Equal<string>(["start /content/cat.wav", "stop /content/cat.wav", "start /content/été.wav"], runner.SoundEvents);
    }

    [Fact]
    public void Play_PreviousStartFailed_StopsNothingMore()
    {
        var runner = FakeProcessRunner.StartThrowingFor("/content/été.wav", new Win32Exception(2, "No such file or directory"));
        var player = new AfplayPlayer(runner, new CurrentSound());
        player.Play("/content/cat.wav");
        player.Play("/content/été.wav");

        player.Play("/content/dog.wav");

        Assert.Equal<string>(
            ["start /content/cat.wav", "stop /content/cat.wav", "start /content/été.wav", "start /content/dog.wav"],
            runner.SoundEvents);
    }
}
