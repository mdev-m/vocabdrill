namespace VocabDrill;

internal static class StoredSpokenSide
{
    private const string OriginalName = "original";
    private const string TranslationName = "translation";

    internal static string Name(SpokenSide side) => side == SpokenSide.Original ? OriginalName : TranslationName;

    internal static SpokenSide Parse(string name) => name == OriginalName ? SpokenSide.Original : SpokenSide.Translation;
}
