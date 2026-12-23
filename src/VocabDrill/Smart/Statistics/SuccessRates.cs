namespace VocabDrill;

internal static class SuccessRates
{
    private const int RatedDates = 30;

    internal static double ExerciseRate(IEnumerable<AttemptDay> days)
    {
        var newestFirst = new NewestFirstDays();
        foreach (var day in days.OrderByDescending(day => day.Date))
        {
            newestFirst.Add(day.Correct, day.Wrong);
        }

        return newestFirst.Rate;
    }

    internal static double VocabularyRate(IEnumerable<double> exerciseRates)
    {
        var rates = exerciseRates.ToList();
        return rates.Count == 0 ? 0d : rates.Average();
    }

    internal static int Percent(double rate) => (int)decimal.Floor((decimal)rate * 100);

    internal static bool IsSuccess(double rate, int successRateForSuccess) => Percent(rate) >= successRateForSuccess;

    internal sealed class NewestFirstDays
    {
        private int _dates;
        private int _correct;
        private int _wrong;

        internal double Rate => _correct + _wrong == 0 ? 0d : (double)_correct / (_correct + _wrong);

        internal void Add(int correct, int wrong)
        {
            if (_dates++ < RatedDates)
            {
                _correct += correct;
                _wrong += wrong;
            }
        }
    }
}
