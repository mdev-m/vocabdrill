namespace VocabDrill;

internal sealed record MenuChrome(Func<IReadOnlyList<string>> MenuMessages, Action<MenuLine> WriteMenuLine, Func<bool> Leave);
