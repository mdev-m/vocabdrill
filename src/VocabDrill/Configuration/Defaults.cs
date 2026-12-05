namespace VocabDrill;

internal static class Defaults
{
    internal static Config DefaultConfig { get; } = new(5, 3, "Dark", "en_US", "", AutoPlay: false, PlayAtStart: true, DisplayVocabularyOnStart: true, AutoTips: false);

    internal const string ConfigText =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"en_US\",\n" +
        "  \"Voice\": \"\",\n" +
        "  \"AutoPlay\": false,\n" +
        "  \"PlayAtStart\": true,\n" +
        "  \"DisplayVocabularyOnStart\": true,\n" +
        "  \"AutoTips\": false\n" +
        "}\n";

    internal static Theme Dark { get; } = new("#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700");

    internal static IReadOnlyList<KeyValuePair<string, Theme>> BuiltInThemes { get; } =
    [
        new("Dark", Dark),
        new("Light", new Theme("#FFFFFF", "#1E1E1E", "#107C10", "#C50F1F", "#986801")),
        new("Blue", new Theme("#012456", "#FFFFFF", "#3BD16F", "#FF6B6B", "#FFD700")),
        new("SolarizedDark", new Theme("#002B36", "#93A1A1", "#859900", "#DC322F", "#B58900")),
        new("Nord", new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B")),
        new("Gruvbox", new Theme("#282828", "#EBDBB2", "#B8BB26", "#FB4934", "#FABD2F")),
        new("Dracula", new Theme("#282A36", "#F8F8F2", "#50FA7B", "#FF5555", "#F1FA8C")),
        new("Monokai", new Theme("#272822", "#F8F8F2", "#A6E22E", "#F92672", "#E6DB74")),
    ];
}
