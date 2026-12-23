using System.Globalization;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SessionRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public SessionRowsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Add_SessionOfPracticedVocabulary_AddsRowWithSavedAtSecondsTypeAndVocabulary()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");

        Rows().Add(new DateTime(2026, 12, 23, 14, 30, 5), 754, "Translation", food);

        Assert.Equal([new SessionRow("2026-12-23T14:30:05", 754, "Translation", food)], SmartRows.Sessions(_database.Connection));
    }

    [Fact]
    public void Add_NoVocabulary_AddsRowWithNullVocabulary()
    {
        Rows().Add(new DateTime(2026, 12, 23, 14, 30, 5), 754, "Translation", null);

        Assert.Null(Assert.Single(SmartRows.Sessions(_database.Connection)).VocabularyId);
    }

    [Fact]
    public void Add_CombinedType_StoresCombined()
    {
        Rows().Add(new DateTime(2026, 12, 23, 14, 30, 5), 754, "Combined", null);

        Assert.Equal("Combined", Assert.Single(SmartRows.Sessions(_database.Connection)).ExerciseType);
    }

    [Theory]
    [InlineData(2026, 1, 2, 3, 4, 5, "2026-01-02T03:04:05")]
    [InlineData(2026, 12, 23, 0, 0, 0, "2026-12-23T00:00:00")]
    [InlineData(2026, 12, 31, 23, 59, 59, "2026-12-31T23:59:59")]
    public void Add_LocalDateTime_StoresSavedAtWithLeadingZerosAnd24HourClock(
        int year, int month, int day, int hour, int minute, int second, string expected)
    {
        Rows().Add(new DateTime(year, month, day, hour, minute, second), 61, "Translation", null);

        Assert.Equal(expected, Assert.Single(SmartRows.Sessions(_database.Connection)).SavedAt);
    }

    [Fact]
    public void Add_FractionalSecondsInSavedAt_StoresWholeSeconds()
    {
        Rows().Add(new DateTime(2026, 12, 23, 14, 30, 5, 999), 61, "Translation", null);

        Assert.Equal("2026-12-23T14:30:05", Assert.Single(SmartRows.Sessions(_database.Connection)).SavedAt);
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("th-TH")]
    public void Add_NonInvariantCurrentCulture_StoresInvariantSavedAt(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            Rows().Add(new DateTime(2026, 12, 23, 14, 30, 5), 61, "Translation", null);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        Assert.Equal("2026-12-23T14:30:05", Assert.Single(SmartRows.Sessions(_database.Connection)).SavedAt);
    }

    [Fact]
    public void Add_TwoSessions_AddsTwoRowsInOrder()
    {
        Rows().Add(new DateTime(2026, 12, 23, 9, 0, 0), 300, "Translation", null);

        Rows().Add(new DateTime(2026, 12, 23, 18, 0, 0), 450, "Translation", null);

        Assert.Equal(
            [new SessionRow("2026-12-23T09:00:00", 300, "Translation", null), new SessionRow("2026-12-23T18:00:00", 450, "Translation", null)],
            SmartRows.Sessions(_database.Connection));
    }

    private SessionRows Rows() => new(_database.Connection);
}
