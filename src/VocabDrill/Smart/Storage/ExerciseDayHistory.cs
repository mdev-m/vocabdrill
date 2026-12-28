using System.Globalization;

namespace VocabDrill;

internal sealed class ExerciseDayHistory
{
    private readonly SuccessRates.NewestFirstDays _days = new();

    internal double Rate => _days.Rate;

    internal int Attempts { get; private set; }

    internal int Repetitions { get; private set; }

    internal DateOnly? LastPracticed { get; private set; }

    internal SelectionCandidate Candidate(PracticeItem item, long vocabularyId, long? categoryId) =>
        new(item, vocabularyId, categoryId, Rate, Attempts, LastPracticed);

    internal void Add(string date, int correct, int wrong)
    {
        LastPracticed ??= DateOnly.ParseExact(date, IsoDate.Format, CultureInfo.InvariantCulture);
        Attempts += correct + wrong;
        Repetitions += correct;
        _days.Add(correct, wrong);
    }
}
