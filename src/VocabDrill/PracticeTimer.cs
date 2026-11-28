namespace VocabDrill;

internal sealed class PracticeTimer(TimeProvider timeProvider)
{
    private static readonly TimeSpan IdleGapLimit = TimeSpan.FromSeconds(180);

    private long _lastTimestamp;
    private TimeSpan _total;

    public void Start() => _lastTimestamp = timeProvider.GetTimestamp();

    public void KeyPressed() => AddGapSinceLastTimestamp();

    public long Stop()
    {
        AddGapSinceLastTimestamp();
        return (long)_total.TotalSeconds;
    }

    private void AddGapSinceLastTimestamp()
    {
        var now = timeProvider.GetTimestamp();
        var gap = timeProvider.GetElapsedTime(_lastTimestamp, now);
        if (gap < IdleGapLimit)
        {
            _total += gap;
        }

        _lastTimestamp = now;
    }
}
