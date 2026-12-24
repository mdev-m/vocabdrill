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

    private static PracticeItem Item(string recording) =>
        new(7, new Exercise("summer", "été", "la saison chaude", recording), SpokenSide.Original);
}
