using System.ComponentModel;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class VoiceModuleTests
{
    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Amélie (French (Canada)) fr_CA    # Bonjour! Je m’appelle Amélie.\n" +
        "Bad News            en_US    # Hello! My name is Bad News.\n" +
        "Eddy (English (US)) en_US    # Hello! My name is Eddy.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
        "Jacques             fr_FR    # Bonjour, je m’appelle Jacques.\n";

    [Fact]
    public void Resolve_Always_RunsSayVoiceListOnce()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        VoiceModule.Resolve(runner, "Thomas", "fr_FR");

        var call = Assert.Single(runner.RunCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "?"], call.Arguments);
    }

    [Fact]
    public void Resolve_Always_StartsNoProcess()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Empty(runner.StartCalls);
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
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, voice, "en_US");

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
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, voice, "fr_FR");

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
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, voice, "en_US");

        Assert.Equal(new VoiceResolution.Unavailable(voice), result);
    }

    [Fact]
    public void Resolve_VoiceNotListedButLocaleHasVoices_ReturnsUnavailableWithVoice()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, "Daniel", "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("Daniel"), result);
    }

    [Theory]
    [InlineData("fr_FR", "Thomas")]
    [InlineData("en_US", "Albert")]
    [InlineData("fr_CA", "Amélie (French (Canada))")]
    public void Resolve_VoiceEmpty_ReturnsFirstListedVoiceOfTargetLanguage(string targetLanguage, string expected)
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, string.Empty, targetLanguage);

        Assert.Equal(new VoiceResolution.Available(expected), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndJacquesListedBeforeThomas_ReturnsJacques()
    {
        const string output =
            "Jacques             fr_FR    # Bonjour, je m’appelle Jacques.\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Jacques"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndFirstVoiceOfLocaleHasSpaces_ReturnsFullName()
    {
        const string output =
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
            "Bad News            en_US    # Hello! My name is Bad News.\n" +
            "Albert              en_US    # Hello! My name is Albert.\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "en_US");

        Assert.Equal(new VoiceResolution.Available("Bad News"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndNoVoiceOfTargetLanguage_ReturnsUnavailableWithTargetLanguage()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        var result = VoiceModule.Resolve(runner, string.Empty, "en_GB");

        Assert.Equal(new VoiceResolution.Unavailable("en_GB"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndOnlyFrenchCanadaVoice_ReturnsUnavailableForFrenchFrance()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "Amélie (French (Canada)) fr_CA    # Bonjour! Je m’appelle Amélie.\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("fr_FR"), result);
    }

    [Fact]
    public void Resolve_VoiceEmptyAndEmptyOutput_ReturnsUnavailableWithTargetLanguage()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("fr_FR"), result);
    }

    [Fact]
    public void Resolve_SayFailsAndVoiceSet_ReturnsUnavailableWithVoice()
    {
        var runner = FakeProcessRunner.Failing(Voices);

        var result = VoiceModule.Resolve(runner, "Thomas", "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("Thomas"), result);
    }

    [Fact]
    public void Resolve_SayFailsAndVoiceEmpty_ReturnsUnavailableWithTargetLanguage()
    {
        var runner = FakeProcessRunner.Failing(Voices);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Unavailable("fr_FR"), result);
    }

    [Fact]
    public void Resolve_OutputWithBlankLines_ReturnsListedVoice()
    {
        const string output =
            "\n" +
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "   \n" +
            "\t\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
            "\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Fact]
    public void Resolve_LineWithoutHash_ParsesWholeLineAsNameAndLocale()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "Thomas              fr_FR\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Fact]
    public void Resolve_LineWithoutHashWithTrailingSpaces_ParsesLocale()
    {
        const string output = "Thomas              fr_FR    \n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Fact]
    public void Resolve_LineWithoutHashAndVoiceSet_MatchesNameWithoutLocale()
    {
        const string output = "Bad News            en_US\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, "bad news", "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Bad News"), result);
    }

    [Fact]
    public void Resolve_HashInsideSample_SplitsOnFirstHashOnly()
    {
        const string output = "Albert              en_US    # Hello! # My name is Albert.\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, "Albert", "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Albert"), result);
    }

    [Fact]
    public void Resolve_HashInsideSampleAndVoiceEmpty_UsesLocaleBeforeFirstHash()
    {
        const string output = "Albert              en_US    # Hello! # fr_FR\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "en_US");

        Assert.Equal(new VoiceResolution.Available("Albert"), result);
    }

    [Fact]
    public void Resolve_LineWithTrailingSpaces_ReturnsListedVoice()
    {
        const string output = "Bad News            en_US    # Hello! My name is Bad News.   \n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, "Bad News", "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Bad News"), result);
    }

    [Fact]
    public void Resolve_CrlfLineEndings_ReturnsListedVoice()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\r\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\r\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, "thomas", "en_US");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Fact]
    public void Resolve_CrlfLineEndingsWithoutHash_ParsesLocale()
    {
        const string output =
            "Albert              en_US\r\n" +
            "Thomas              fr_FR\r\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Fact]
    public void Resolve_LastLineWithoutNewline_ReturnsListedVoice()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.";
        var runner = FakeProcessRunner.Succeeding(output);

        var result = VoiceModule.Resolve(runner, string.Empty, "fr_FR");

        Assert.Equal(new VoiceResolution.Available("Thomas"), result);
    }

    [Theory]
    [InlineData("J'ai un chien")]
    [InlineData("L'été coûte \"5 $\"")]
    [InlineData("Ça coûte 5 $ ; c'est cher")]
    public void Speak_Translation_StartsSayWithVoiceAndTranslationAsArguments(string translation)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Thomas", translation);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", translation], call.Arguments);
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
    public void Speak_TextWithParentheses_StartsSayWithoutParenthesesParts(string text, string expected)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Thomas", text);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal(["-v", "Thomas", expected], call.Arguments);
    }

    [Theory]
    [InlineData("le  garçon", "le garçon")]
    [InlineData("  le chat  ", "le chat")]
    [InlineData("le \t chat", "le chat")]
    [InlineData("le chat (cat)  ", "le chat")]
    public void Speak_TextWithExtraWhitespace_StartsSayWithWhitespaceTrimmedAndCollapsed(string text, string expected)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Thomas", text);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal(["-v", "Thomas", expected], call.Arguments);
    }

    [Theory]
    [InlineData("(seulement un indice)")]
    [InlineData("  (un indice)  (m) ")]
    [InlineData("()")]
    public void Speak_NothingLeftAfterRemovingParentheses_StartsNoProcess(string text)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Thomas", text);

        Assert.Empty(runner.StartCalls);
        Assert.Empty(runner.RunCalls);
    }

    [Fact]
    public void Speak_VoiceWithSpaces_PassesVoiceAsOneArgument()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Eddy (English (US))", "le chat");

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal(["-v", "Eddy (English (US))", "le chat"], call.Arguments);
    }

    [Fact]
    public void Speak_Always_RunsNoWaitingProcess()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        VoiceModule.Speak(runner, "Thomas", "le chat");

        Assert.Empty(runner.RunCalls);
    }

    [Fact]
    public void Speak_StartThrowsWin32Exception_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        var exception = Record.Exception(() => VoiceModule.Speak(runner, "Thomas", "le chat"));

        Assert.Null(exception);
    }

    [Fact]
    public void Speak_StartThrowsInvalidOperationException_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new InvalidOperationException("No file name was specified."));

        var exception = Record.Exception(() => VoiceModule.Speak(runner, "Thomas", "le chat"));

        Assert.Null(exception);
    }

    [Fact]
    public void Speak_StartThrows_StillAttemptedStartOnce()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        Record.Exception(() => VoiceModule.Speak(runner, "Thomas", "le chat"));

        Assert.Single(runner.StartCalls);
    }
}
