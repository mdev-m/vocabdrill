namespace VocabDrill;

internal static class LocalClock
{
    internal static DateOnly LocalToday(this TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
}
