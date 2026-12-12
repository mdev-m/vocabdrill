using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class VoiceModuleTests
{
    private static readonly SystemVoice[] Voices =
    [
        new("Albert", "en_US"),
        new("Amélie (French (Canada))", "fr_CA"),
        new("Bad News", "en_US"),
        new("Eddy (English (US))", "en_US"),
        new("Thomas", "fr_FR"),
        new("Jacques", "fr_FR"),
    ];

    [Fact]
    public void Resolve_Always_ListsVoicesOnce()
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Resolve(speech, "Thomas", "fr_FR");

        Assert.Equal(1, speech.ListCalls);
    }

    [Fact]
    public void Resolve_VoiceEmpty_ListsVoicesOnce()
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Resolve(speech, string.Empty, "fr_FR");

        Assert.Equal(1, speech.ListCalls);
    }

    [Fact]
    public void Resolve_Always_SpeaksNothing()
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Resolve(speech, string.Empty, "fr_FR");

        Assert.Empty(speech.SpeakCalls);
    }

    [Theory]
    [InlineData("Thomas", "Thomas")]
    [InlineData("Jacques", "Jacques")]
    [InlineData("Albert", "Albert")]
    [InlineData("Bad News", "Bad News")]
    [InlineData("Eddy (English (US))", "Eddy (English (US))")]
    [InlineData("Amélie (French (Canada))", "Amélie (French (Canada))")]
    public void Resolve_VoiceListed_ReturnsAvailableVoice(string voice, string expected)
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, voice, "en_US");

        Assert.Equal(new VoiceResolution.Available(expected), result);
    }

    [Theory]
    [InlineData("thomas", "Thomas")]
    [InlineData("THOMAS", "Thomas")]
    [InlineData("bad news", "Bad News")]
    [InlineData("eddy (english (us))", "Eddy (English (US))")]
    [InlineData("AMÉLIE (FRENCH (CANADA))", "Amélie (French (Canada))")]
    public void Resolve_VoiceInDifferentCase_ReturnsListedName(string voice, string expected)
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, voice, "fr_FR");

        Assert.Equal(new VoiceResolution.Available(expected), result);
    }

    [Theory]
    [InlineData("Daniel")]
    [InlineData("daniel")]
    [InlineData("Bad")]
    [InlineData("News")]
    [InlineData("Eddy")]
    [InlineData("Albert en_US")]
    [InlineData("en_US")]
    [InlineData("Hello! My name is Albert.")]
    public void Resolve_VoiceNotListed_ReturnsUnavailableWithVoice(string voice)
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, voice, "en_US");

        Assert.Equal(new VoiceResolution.Unavailable(voice), result);
    }

    [Fact]
    public void Resolve_VoiceNotListedButLocaleHasVoices_ReturnsUnavailableWithVoice()
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, "Daniel", "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("Daniel"), result);
    }

    [Theory]
    [InlineData("fr_FR", "Thomas")]
    [InlineData("en_US", "Albert")]
    [InlineData("fr_CA", "Amélie (French (Canada))")]
    public void Resolve_VoiceEmpty_ReturnsFirstListedVoiceOfTargetLanguage(string targetLanguage, string expected)
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, string.Empty, targetLanguage);

        Assert.Equal(new VoiceResolution.Available(expected), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndJacquesListedBeforeThomas_ReturnsJacques()
    {
        var speech = new FakeSpeechEngine(new SystemVoice("Jacques", "fr_FR"), new SystemVoice("Thomas", "fr_FR"));

        var result = VoiceModule.Resolve(speech, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Jacques"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndFirstVoiceOfLocaleHasSpaces_ReturnsFullName()
    {
        var speech = new FakeSpeechEngine(
            new SystemVoice("Thomas", "fr_FR"),
            new SystemVoice("Bad News", "en_US"),
            new SystemVoice("Albert", "en_US"));

        var result = VoiceModule.Resolve(speech, string.Empty, "en_US");

        Assert.Equal(new VoiceResolution.Available("Bad News"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndNoVoiceOfTargetLanguage_ReturnsUnavailableWithTargetLanguage()
    {
        var speech = new FakeSpeechEngine(Voices);

        var result = VoiceModule.Resolve(speech, string.Empty, "en_GB");

        Assert.Equal(new VoiceResolution.Unavailable("en_GB"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndOnlyFrenchCanadaVoice_ReturnsUnavailableForFrenchFrance()
    {
        var speech = new FakeSpeechEngine(
            new SystemVoice("Albert", "en_US"),
            new SystemVoice("Amélie (French (Canada))", "fr_CA"));

        var result = VoiceModule.Resolve(speech, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("fr_FR"), result);
    }

    [Fact]
    public void Resolve_NoVoicesAndVoiceSet_ReturnsUnavailableWithVoice()
    {
        var speech = new FakeSpeechEngine();

        var result = VoiceModule.Resolve(speech, "Thomas", "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("Thomas"), result);
    }

    [Fact]
    public void Resolve_NoVoicesAndVoiceEmpty_ReturnsUnavailableWithTargetLanguage()
    {
        var speech = new FakeSpeechEngine();

        var result = VoiceModule.Resolve(speech, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("fr_FR"), result);
    }

    [Theory]
    [InlineData("J'ai un chien")]
    [InlineData("L'été coûte \"5 $\"")]
    [InlineData("Ça coûte 5 $ ; c'est cher")]
    public void Speak_Translation_SpeaksTranslationWithVoiceOnce(string translation)
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Thomas", translation);

        Assert.Equal(new SpeechCall("Thomas", translation), Assert.Single(speech.SpeakCalls));
    }

    [Theory]
    [InlineData("Vous avez (you have)", "Vous avez")]
    [InlineData("le plomb (Pb)", "le plomb")]
    [InlineData("a (b) c (d) e", "a c e")]
    [InlineData("le (m) chat (cat) noir", "le chat noir")]
    [InlineData("(the) été", "été")]
    [InlineData("le chat(s)", "le chat")]
    [InlineData("a (b", "a (b")]
    [InlineData("le chat) noir", "le chat) noir")]
    public void Speak_TextWithParentheses_SpeaksTextWithoutParenthesesParts(string text, string expected)
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Thomas", text);

        Assert.Equal(new SpeechCall("Thomas", expected), Assert.Single(speech.SpeakCalls));
    }

    [Theory]
    [InlineData("le  garçon", "le garçon")]
    [InlineData("  le chat  ", "le chat")]
    [InlineData("le \t chat", "le chat")]
    [InlineData("le chat (cat)  ", "le chat")]
    public void Speak_TextWithExtraWhitespace_SpeaksTextWithWhitespaceTrimmedAndCollapsed(string text, string expected)
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Thomas", text);

        Assert.Equal(new SpeechCall("Thomas", expected), Assert.Single(speech.SpeakCalls));
    }

    [Theory]
    [InlineData("(seulement un indice)")]
    [InlineData("  (un indice)  (m) ")]
    [InlineData("()")]
    public void Speak_NothingLeftAfterRemovingParentheses_SpeaksNothing(string text)
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Thomas", text);

        Assert.Empty(speech.SpeakCalls);
    }

    [Fact]
    public void Speak_VoiceWithSpaces_PassesVoiceUnchanged()
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Eddy (English (US))", "le chat");

        Assert.Equal(new SpeechCall("Eddy (English (US))", "le chat"), Assert.Single(speech.SpeakCalls));
    }

    [Fact]
    public void Speak_Always_ListsNoVoices()
    {
        var speech = new FakeSpeechEngine(Voices);

        VoiceModule.Speak(speech, "Thomas", "le chat");

        Assert.Equal(0, speech.ListCalls);
    }
}
