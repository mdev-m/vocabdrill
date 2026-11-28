namespace VocabDrill;

internal sealed class PracticeTimer(TimeProvider timeProvider)
{
    private static readonly TimeSpan IdleGapLimit = TimeSpan.FromSeconds(180);

    private readonly TimeProvider _timeProvider = timeProvider;
    private DateTimeOffset _lastMoment;
    private TimeSpan _total;

    public void Start()
    {
        _lastMoment = _timeProvider.GetUtcNow();
        _total = TimeSpan.Zero;
    }

    public void KeyPressed() => AddGapSinceLastMoment();

    public long Stop()
    {
        AddGapSinceLastMoment();
        return (long)_total.TotalSeconds;
    }

    private void AddGapSinceLastMoment()
    {
        var now = _timeProvider.GetUtcNow();
        var gap = now - _lastMoment;
        if (gap < IdleGapLimit)
        {
            _total += gap;
        }

        _lastMoment = now;
    }
}
