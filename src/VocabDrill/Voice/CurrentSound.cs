namespace VocabDrill;

internal sealed class CurrentSound
{
    private readonly Lock _gate = new();

    private Action? _stop;

    public void Replace(Func<Action?> start)
    {
        lock (_gate)
        {
            var stopPrevious = _stop;
            _stop = null;
            stopPrevious?.Invoke();
            _stop = start();
        }
    }
}
