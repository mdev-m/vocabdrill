namespace VocabDrill;

internal static class SuccessRates
{
    private const int RatedDates = 30;

    internal static double ExerciseRate(IEnumerable<AttemptDay> days)
    {
        var rated = days.OrderByDescending(day => day.Date).Take(RatedDates).ToList();
        var correct = rated.Sum(day => day.Correct);
        var attempts = correct + rated.Sum(day => day.Wrong);
        return attempts == 0 ? 0d : (double)correct / attempts;
    }

    internal static double VocabularyRate(IEnumerable<double> exerciseRates)
    {
        var rates = exerciseRates.ToList();
        return rates.Count == 0 ? 0d : rates.Average();
    }

    internal static int Percent(double rate) => (int)decimal.Floor((decimal)rate * 100);
}
