using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ExerciseSoundTests
{
    private readonly FakeAudioPlayer _player = new();
    private readonly List<string> _spoken = [];

    [Theory]
    [InlineData("cat.wav", true, true, "recording cat.wav")]
    [InlineData("cat.wav", true, false, "recording cat.wav")]
    [InlineData("cat.wav", false, true, "voice chat")]
    [InlineData("", true, true, "voice chat")]
    public void For_RecordingAndVoice_PlaysExpectedSound(string recording, bool recordingExists, bool voiceAvailable, string expected)
    {
        var sound = Sound(path => recordingExists && path == "cat.wav", voiceAvailable);

        sound.For(new Exercise("cat", "chat", recording: recording))!.Invoke();

        Assert.Equal([expected], Heard());
    }

    [Theory]
    [InlineData("cat.wav", false)]
    [InlineData("", true)]
    public void For_NoPlayableRecordingAndVoiceDisabled_ReturnsNoSound(string recording, bool recordingExists)
    {
        var sound = Sound(path => recordingExists && path == "cat.wav", voiceAvailable: false);

        var action = sound.For(new Exercise("cat", "chat", recording: recording));

        Assert.Null(action);
    }

    [Fact]
    public void For_NoRecordingAndAnyFileExistsAndVoiceAvailable_SpeaksTranslation()
    {
        var sound = Sound(_ => true);

        sound.For(new Exercise("cat", "chat"))!.Invoke();

        Assert.Equal(["voice chat"], Heard());
    }

    [Fact]
    public void For_NoRecordingAndAnyFileExistsAndVoiceDisabled_ReturnsNoSound()
    {
        var sound = Sound(_ => true, voiceAvailable: false);

        var action = sound.For(new Exercise("cat", "chat"));

        Assert.Null(action);
    }

    [Fact]
    public void For_SpokenSideOriginal_SpeaksOriginal()
    {
        var sound = Sound(_ => false, spokenSide: SpokenSide.Original);

        sound.For(new Exercise("cat", "chat"))!.Invoke();

        Assert.Equal(["voice cat"], Heard());
    }

    [Fact]
    public void For_SpokenSideOriginalAndRecordingMissing_SpeaksOriginal()
    {
        var sound = Sound(_ => false, spokenSide: SpokenSide.Original);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["voice cat"], Heard());
    }

    [Fact]
    public void For_SpokenSideOriginalAndRecordingExists_PlaysRecording()
    {
        var sound = Sound(path => path == "cat.wav", spokenSide: SpokenSide.Original);

        sound.For(RecordedCat())!.Invoke();

        Assert.Equal(["recording cat.wav"], Heard());
    }

    [Fact]
    public void For_TranslationWithParentheses_SpeaksRawTranslation()
    {
        var sound = Sound(_ => false);

        sound.For(new Exercise("the lead (metal)", "le plomb (Pb)"))!.Invoke();

        Assert.Equal(["voice le plomb (Pb)"], Heard());
    }

    [Fact]
    public void For_RecordingExists_PlaysNothingUntilActionRuns()
    {
        var sound = Sound(path => path == "cat.wav");

        sound.For(RecordedCat());

        Assert.Empty(_player.Played);
    }

    [Fact]
    public void For_NoRecordingAndVoiceAvailable_SpeaksNothingUntilActionRuns()
    {
        var sound = Sound(_ => false);

        sound.For(new Exercise("cat", "chat"));

        Assert.Empty(_spoken);
    }

    [Fact]
    public void For_RecordingDeletedAfterFor_StillPlaysRecording()
    {
        var exists = true;
        var sound = Sound(_ => exists);
        var action = sound.For(RecordedCat());
        exists = false;

        action!.Invoke();

        Assert.Equal(["recording cat.wav"], Heard());
    }

    [Fact]
    public void For_RecordingCreatedAfterFor_StillSpeaksText()
    {
        var exists = false;
        var sound = Sound(_ => exists);
        var action = sound.For(RecordedCat());
        exists = true;

        action!.Invoke();

        Assert.Equal(["voice chat"], Heard());
    }

    private static Exercise RecordedCat() => new("cat", "chat", recording: "cat.wav");

    private ExerciseSound Sound(
        Func<string, bool> fileExists,
        bool voiceAvailable = true,
        SpokenSide spokenSide = SpokenSide.Translation) =>
        new(fileExists, _player, voiceAvailable ? _spoken.Add : null, spokenSide);

    private string[] Heard() =>
        [.. _player.Played.Select(path => $"recording {path}"), .. _spoken.Select(text => $"voice {text}")];
}
