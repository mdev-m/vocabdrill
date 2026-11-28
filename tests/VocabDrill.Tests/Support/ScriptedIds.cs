namespace VocabDrill.Tests.Support;

internal sealed class ScriptedIds(params string[] ids)
{
    private readonly Queue<string> _ids = new(ids);

    public string Next() => _ids.Dequeue();
}
