using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SelectionPoolRows(SqliteConnection connection)
{
    private const string SelectLiveExercisesWithDaysNewestFirst = $"""
        SELECT {StoredPracticeItem.Columns}, ExerciseDay.Date, ExerciseDay.Correct, ExerciseDay.Wrong
        FROM Exercise
        JOIN Vocabulary Owner ON Owner.Id = Exercise.VocabularyId
        LEFT JOIN ExerciseDay ON ExerciseDay.ExerciseId = Exercise.Id
        WHERE Exercise.ExerciseType = $exerciseType
            AND Exercise.IsRemoved = 0
            AND Owner.IsCombined = 0
            AND Owner.IsArchived = 0
            AND Owner.IsMissing = 0
        ORDER BY Exercise.Id, ExerciseDay.Date DESC
        """;

    private const int DateColumn = 6;
    private const int CorrectColumn = 7;
    private const int WrongColumn = 8;

    internal IReadOnlyList<SelectionCandidate> Load(string exerciseType)
    {
        var histories = new List<History>();
        SqliteCommands.ForEachRow(
            connection,
            SelectLiveExercisesWithDaysNewestFirst,
            reader =>
            {
                var id = reader.GetInt64(0);
                if (histories.Count == 0 || histories[^1].Item.Id != id)
                {
                    histories.Add(new History(StoredPracticeItem.Read(reader)));
                }

                if (!reader.IsDBNull(DateColumn))
                {
                    histories[^1].Add(reader.GetString(DateColumn), reader.GetInt32(CorrectColumn), reader.GetInt32(WrongColumn));
                }
            },
            null,
            new SqliteParameter("$exerciseType", exerciseType));
        return histories.Select(history => history.Candidate()).ToList();
    }

    private sealed class History(PracticeItem item)
    {
        private readonly SuccessRates.NewestFirstDays _days = new();
        private int _attempts;
        private DateOnly? _lastPracticed;

        internal PracticeItem Item { get; } = item;

        internal void Add(string date, int correct, int wrong)
        {
            _lastPracticed ??= DateOnly.ParseExact(date, IsoDate.Format, CultureInfo.InvariantCulture);
            _attempts += correct + wrong;
            _days.Add(correct, wrong);
        }

        internal SelectionCandidate Candidate() => new(Item, _days.Rate, _attempts, _lastPracticed);
    }
}

internal sealed record SelectionCandidate(PracticeItem Item, double SuccessRate, int Attempts, DateOnly? LastPracticed);
