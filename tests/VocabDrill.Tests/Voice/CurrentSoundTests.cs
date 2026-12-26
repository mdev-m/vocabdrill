namespace VocabDrill.Tests;

public sealed class CurrentSoundTests
{
    private readonly CurrentSound _sound = new();

    private readonly List<string> _events = [];

    [Fact]
    public void Replace_NoPreviousSound_OnlyStartsNewSound()
    {
        _sound.Replace(Start("chat"));

        Assert.Equal<string>(["start chat"], _events);
    }

    [Fact]
    public void Replace_PreviousSound_StopsItBeforeStartingNewSound()
    {
        _sound.Replace(Start("chat"));

        _sound.Replace(Start("été"));

        Assert.Equal<string>(["start chat", "stop chat", "start été"], _events);
    }

    [Fact]
    public void Replace_ThirdSound_StopsOnlySecondSound()
    {
        _sound.Replace(Start("chat"));
        _sound.Replace(Start("été"));
        _events.Clear();

        _sound.Replace(Start("chien"));

        Assert.Equal<string>(["stop été", "start chien"], _events);
    }

    [Fact]
    public void Replace_PreviousStartReturnedNull_StopsNothing()
    {
        _sound.Replace(Start("chat"));
        _sound.Replace(() => null);
        _events.Clear();

        _sound.Replace(Start("été"));

        Assert.Equal<string>(["start été"], _events);
    }

    [Fact]
    public void Replace_PreviousStartThrew_DoesNotStopEarlierSoundAgain()
    {
        _sound.Replace(Start("chat"));
        Assert.Throws<InvalidOperationException>(() => _sound.Replace(() => throw new InvalidOperationException("été")));

        _sound.Replace(Start("chien"));

        Assert.Equal<string>(["start chat", "stop chat", "start chien"], _events);
    }

    [Fact]
    public async Task Replace_WhileAnotherSoundIsStarting_WaitsUntilItHasStarted()
    {
        using var secondStarted = new ManualResetEventSlim();
        var second = Task.CompletedTask;
        var overlapped = false;

        _sound.Replace(() =>
        {
            second = Task.Run(() => _sound.Replace(() =>
            {
                secondStarted.Set();
                return null;
            }));
            overlapped = secondStarted.Wait(TimeSpan.FromMilliseconds(200));
            return null;
        });
        await second;

        Assert.False(overlapped);
    }

    private Func<Action?> Start(string name) => () =>
    {
        _events.Add($"start {name}");
        return () => _events.Add($"stop {name}");
    };
}
