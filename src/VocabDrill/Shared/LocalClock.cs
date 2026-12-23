namespace VocabDrill;

internal static class LocalClock
{
    internal static DateTime LocalNow(this TimeProvider timeProvider) => timeProvider.GetLocalNow().DateTime;

    internal static DateOnly LocalToday(this TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.LocalNow());
}
