using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ExerciseSoundTests
{
    private readonly FakeAudioPlayer _player = new();
    private readonly List<string> _spoken = [];

    [Fact]
    public void For_RecordingExistsAndVoiceAvailable_PlaysRecording()
    {
        var sound = new ExerciseSound(path => path == "cat.wav", _player, _spoken.Add, SpokenSide.Translation);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void For_RecordingExistsAndVoiceAvailable_SpeaksNothing()
    {
        var sound = new ExerciseSound(path => path == "cat.wav", _player, _spoken.Add, SpokenSide.Translation);

        sound.For(RecordedCat())!.Invoke();

        Assert.Empty(_spoken);
    }

    [Fact]
    public void For_RecordingExistsAndVoiceDisabled_PlaysRecording()
    {
        var sound = new ExerciseSound(path => path == "cat.wav", _player, null, SpokenSide.Translation);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void For_RecordingMissingAndVoiceAvailable_SpeaksTranslation()
    {
        var sound = new ExerciseSound(_ => false, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["chat"], _spoken);
    }

    [Fact]
    public void For_RecordingMissingAndVoiceAvailable_PlaysNoRecording()
    {
        var sound = new ExerciseSound(_ => false, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(RecordedCat())!.Invoke();

        Assert.Empty(_player.Played);
    }

    [Fact]
    public void For_RecordingMissingAndVoiceDisabled_ReturnsNoSound()
    {
        var sound = new ExerciseSound(_ => false, _player, null, SpokenSide.Translation);

        var action = sound.For(RecordedCat());

        Assert.Null(action);
    }

    [Fact]
    public void For_NoRecordingAndVoiceAvailable_SpeaksTranslation()
    {
        var sound = new ExerciseSound(_ => true, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(new Exercise("cat", "chat"))!.Invoke();

        Assert.Equal(["chat"], _spoken);
    }

    [Fact]
    public void For_NoRecordingAndVoiceAvailable_PlaysNoRecording()
    {
        var sound = new ExerciseSound(_ => true, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(new Exercise("cat", "chat"))!.Invoke();

        Assert.Empty(_player.Played);
    }

    [Fact]
    public void For_NoRecordingAndVoiceDisabled_ReturnsNoSound()
    {
        var sound = new ExerciseSound(_ => true, _player, null, SpokenSide.Translation);

        var action = sound.For(new Exercise("cat", "chat"));

        Assert.Null(action);
    }

    [Fact]
    public void For_SpokenSideOriginal_SpeaksOriginal()
    {
        var sound = new ExerciseSound(_ => false, _player, _spoken.Add, SpokenSide.Original);

        sound.For(new Exercise("cat", "chat"))!.Invoke();

        Assert.Equal(["cat"], _spoken);
    }

    [Fact]
    public void For_SpokenSideOriginalAndRecordingExists_PlaysRecording()
    {
        var sound = new ExerciseSound(path => path == "cat.wav", _player, _spoken.Add, SpokenSide.Original);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void For_TranslationWithParentheses_SpeaksRawTranslation()
    {
        var sound = new ExerciseSound(_ => false, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(new Exercise("the lead (metal)", "le plomb (Pb)"))!.Invoke();

        Assert.Equal(["le plomb (Pb)"], _spoken);
    }

    [Fact]
    public void For_RecordingExists_PlaysNothingUntilActionRuns()
    {
        var sound = new ExerciseSound(path => path == "cat.wav", _player, _spoken.Add, SpokenSide.Translation);

        sound.For(RecordedCat());

        Assert.Empty(_player.Played);
    }

    [Fact]
    public void For_NoRecordingAndVoiceAvailable_SpeaksNothingUntilActionRuns()
    {
        var sound = new ExerciseSound(_ => false, _player, _spoken.Add, SpokenSide.Translation);

        sound.For(new Exercise("cat", "chat"));

        Assert.Empty(_spoken);
    }

    [Fact]
    public void For_RecordingDeletedAfterFor_StillPlaysRecording()
    {
        var exists = true;
        var sound = new ExerciseSound(_ => exists, _player, _spoken.Add, SpokenSide.Translation);
        var action = sound.For(RecordedCat());
        exists = false;

        action!.Invoke();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void For_RecordingCreatedAfterFor_StillSpeaksText()
    {
        var exists = false;
        var sound = new ExerciseSound(_ => exists, _player, _spoken.Add, SpokenSide.Translation);
        var action = sound.For(RecordedCat());
        exists = true;

        action!.Invoke();

        Assert.Equal(["chat"], _spoken);
    }

    private static Exercise RecordedCat() => new("cat", "chat", recording: "cat.wav");
}
