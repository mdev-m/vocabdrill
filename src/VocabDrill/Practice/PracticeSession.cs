namespace VocabDrill;

internal sealed class PracticeSession(IReadOnlyList<Exercise> exercises, int repetitions, bool shuffle)
{
    private readonly List<Exercise> _remaining = [.. exercises];
    private readonly HashSet<Exercise> _shown = new(ReferenceEqualityComparer.Instance);
    private readonly int _total = exercises.Count;
    private Exercise? _current;
    private int _position = -1;
    private bool _repeatCurrent;

    public Exercise Current => _current!;

    public bool IsFinished => _remaining.Count == 0;

    public bool AllShown => _shown.Count == _total;

    public Exercise Next(Random random)
    {
        var pick = shuffle ? RandomPick(random) : FileOrderPick();
        _current = pick;
        _shown.Add(pick);
        return pick;
    }

    public AnswerResult Answer(string input)
    {
        var result = Evaluate(input);
        if (result is AnswerResult.Correct)
        {
            return AnswerCorrectly();
        }

        _repeatCurrent = true;
        return result;
    }

    public AnswerResult AnswerCorrectly()
    {
        _repeatCurrent = false;
        Current.SuccessAmount++;
        if (Current.SuccessAmount == repetitions)
        {
            _remaining.Remove(Current);
        }

        return AnswerResult.Correct;
    }

    private Exercise RandomPick(Random random)
    {
        var pick = _remaining[random.Next(_remaining.Count)];
        while (_remaining.Count > 1 && ReferenceEquals(pick, _current))
        {
            pick = _remaining[random.Next(_remaining.Count)];
        }

        return pick;
    }

    private Exercise FileOrderPick()
    {
        if (_repeatCurrent)
        {
            return Current;
        }

        do
        {
            _position = (_position + 1) % _total;
        }
        while (!_remaining.Contains(exercises[_position]));

        return exercises[_position];
    }

    private AnswerResult Evaluate(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return AnswerResult.Skipped;
        }

        return TextComparison.Matches(Current.Translation, input) ? AnswerResult.Correct : AnswerResult.Wrong;
    }
}
