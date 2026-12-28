namespace VocabDrill.Tests.Support;

internal static class AppFolder
{
    internal static void WriteAppConfig(
        this TemporaryFolder folder,
        string mode = "Simple",
        int repetitions = 5,
        int completionsForSuccess = 3,
        string theme = "Dark",
        string voice = "Thomas",
        string? autoPlay = null,
        string? playAtStart = null,
        string? displayVocabularyOnStart = null,
        string? autoTips = null,
        int? sessionWordsAmount = null,
        int? successRateForSuccess = null,
        int? repetitionsForSuccess = null)
    {
        folder.CreateFolder("configuration");
        folder.CreateFile(
            "{\n" +
            $"  \"WordRepetitionsAmount\": {repetitions},\n" +
            $"  \"FileCompletionsForSuccess\": {completionsForSuccess},\n" +
            $"  \"Theme\": \"{theme}\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            $"  \"Voice\": \"{voice}\",\n" +
            $"  \"Mode\": \"{mode}\"" +
            (autoPlay is null ? string.Empty : $",\n  \"AutoPlay\": {autoPlay}") +
            (playAtStart is null ? string.Empty : $",\n  \"PlayAtStart\": {playAtStart}") +
            (displayVocabularyOnStart is null ? string.Empty : $",\n  \"DisplayVocabularyOnStart\": {displayVocabularyOnStart}") +
            (autoTips is null ? string.Empty : $",\n  \"AutoTips\": {autoTips}") +
            (sessionWordsAmount is null ? string.Empty : $",\n  \"SessionWordsAmount\": {sessionWordsAmount}") +
            (successRateForSuccess is null ? string.Empty : $",\n  \"SuccessRateForSuccess\": {successRateForSuccess}") +
            (repetitionsForSuccess is null ? string.Empty : $",\n  \"RepetitionsForSuccess\": {repetitionsForSuccess}") +
            "\n}\n",
            "configuration/config.json");
    }

    internal static void AddContentFile(this TemporaryFolder folder, string relativePath, string id, params string[] exercises)
    {
        var path = Path.Combine(folder.Path, "content", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"# vocabdrill-id: {id}\n" + string.Concat(exercises.Select(line => line + "\n")));
    }

    internal static void AddPagedFiles(this TemporaryFolder folder)
    {
        for (var number = 1; number <= 101; number++)
        {
            folder.AddContentFile($"file{number:D3}.txt", $"{number:x8}", "cat\tchat");
        }
    }
}
