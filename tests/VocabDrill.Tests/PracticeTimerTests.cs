using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PracticeTimerTests
{
    private readonly ManualTimeProvider _clock = new();

    [Theory]
    [InlineData(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 10, 10)]
    [InlineData(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 189 }, 200, 200)]
    [InlineData(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 400 }, 410, 20)]
    public void Stop_TimerExampleRows_ReturnsPracticeSeconds(int[] keySeconds, int stopSecond, long expected)
    {
        var seconds = RunPractice(keySeconds, stopSecond);

        Assert.Equal(expected, seconds);
    }

    [Fact]
    public void Stop_GapOfExactly180Seconds_CountsNothingForThatGap()
    {
        var seconds = RunPractice([0, 10, 190], 200);

        Assert.Equal(20, seconds);
    }

    [Fact]
    public void Stop_GapJustUnder180Seconds_CountsGapBeforeTruncation()
    {
        var timer = new PracticeTimer(_clock);
        timer.Start();
        _clock.Advance(TimeSpan.FromMilliseconds(179_999));
        timer.KeyPressed();
        _clock.Advance(TimeSpan.FromSeconds(1));

        var seconds = timer.Stop();

        Assert.Equal(180, seconds);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(190)]
    public void Stop_LongGapBeforeStop_ExcludesThatGap(int stopSecond)
    {
        var seconds = RunPractice([0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10], stopSecond);

        Assert.Equal(10, seconds);
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(179, 179)]
    [InlineData(180, 0)]
    [InlineData(200, 0)]
    public void Stop_NoKeyPressesAfterStart_CountsOnlyGapShorterThan180Seconds(int stopSecond, long expected)
    {
        var seconds = RunPractice([], stopSecond);

        Assert.Equal(expected, seconds);
    }

    [Fact]
    public void Stop_FractionalTotal_TruncatesToWholeSeconds()
    {
        var timer = new PracticeTimer(_clock);
        timer.Start();
        _clock.Advance(TimeSpan.FromMilliseconds(10_900));

        var seconds = timer.Stop();

        Assert.Equal(10, seconds);
    }

    [Fact]
    public void Stop_FractionalGapsSummingPastWholeSecond_TruncatesSumNotGaps()
    {
        var timer = new PracticeTimer(_clock);
        timer.Start();
        _clock.Advance(TimeSpan.FromMilliseconds(600));
        timer.KeyPressed();
        _clock.Advance(TimeSpan.FromMilliseconds(600));

        var seconds = timer.Stop();

        Assert.Equal(1, seconds);
    }

    [Fact]
    public void Stop_SeveralLongIdleGaps_ExcludesEachGap()
    {
        var seconds = RunPractice([0, 10, 200, 210, 500, 510], 520);

        Assert.Equal(40, seconds);
    }

    [Fact]
    public void Stop_TimePassedBeforeStart_IsNotCounted()
    {
        _clock.Advance(TimeSpan.FromSeconds(100));
        var timer = new PracticeTimer(_clock);
        _clock.Advance(TimeSpan.FromSeconds(50));
        timer.Start();
        _clock.Advance(TimeSpan.FromSeconds(10));

        var seconds = timer.Stop();

        Assert.Equal(10, seconds);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Stop_WallClockJumpsBetweenKeyPresses_CountsMonotonicGap(int jumpHours)
    {
        var timer = new PracticeTimer(_clock);
        timer.Start();
        timer.KeyPressed();
        _clock.JumpWallClock(TimeSpan.FromHours(jumpHours));
        _clock.Advance(TimeSpan.FromSeconds(10));
        timer.KeyPressed();

        var seconds = timer.Stop();

        Assert.Equal(10, seconds);
    }

    private long RunPractice(int[] keySeconds, int stopSecond)
    {
        var timer = new PracticeTimer(_clock);
        timer.Start();
        var elapsed = 0;
        foreach (var keySecond in keySeconds)
        {
            _clock.Advance(TimeSpan.FromSeconds(keySecond - elapsed));
            elapsed = keySecond;
            timer.KeyPressed();
        }

        _clock.Advance(TimeSpan.FromSeconds(stopSecond - elapsed));
        return timer.Stop();
    }
}
