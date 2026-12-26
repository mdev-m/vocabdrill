namespace VocabDrill.Tests;

public sealed class StoredRecordingTests
{
    private static readonly string AppFolder = Path.Combine(Path.GetTempPath(), "vocabdrill");

    [Fact]
    public void Resolve_RecordingRelativeToAppFolder_ReturnsRecordingUnderAppFolder()
    {
        var item = Item("content/French/food/cat.wav");

        var resolved = StoredRecording.Resolve(item, AppFolder);

        Assert.Equal(Path.Combine(AppFolder, "content", "French", "food", "cat.wav"), resolved.Exercise.Recording);
    }

    [Fact]
    public void Resolve_EmptyRecording_KeepsRecordingEmpty()
    {
        var item = Item(string.Empty);

        var resolved = StoredRecording.Resolve(item, AppFolder);

        Assert.Equal(string.Empty, resolved.Exercise.Recording);
    }

    [Fact]
    public void Resolve_ItemWithRecording_KeepsIdOriginalTranslationTipAndSpokenSide()
    {
        var item = Item("content/French/food/cat.wav");

        var resolved = StoredRecording.Resolve(item, AppFolder);

        Assert.Equal(
            (7L, "summer", "été", "la saison chaude", SpokenSide.Original),
            (resolved.Id, resolved.Exercise.Original, resolved.Exercise.Translation, resolved.Exercise.Tip, resolved.SpokenSide));
    }

    [Fact]
    public void Resolve_PronunciationItemWithRecording_KeepsTypePronunciation()
    {
        var exercise = new Exercise("cat", "chat", recording: "content/French/food/cat.wav", type: ExerciseType.Pronunciation);

        var resolved = StoredRecording.Resolve(new PracticeItem(7, exercise, SpokenSide.Translation), AppFolder);

        Assert.Equal(ExerciseType.Pronunciation, resolved.Exercise.Type);
    }

    private static PracticeItem Item(string recording) =>
        new(7, new Exercise("summer", "été", "la saison chaude", recording), SpokenSide.Original);
}
