using System.ComponentModel;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SayEngineTests
{
    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Amélie (French (Canada)) fr_CA    # Bonjour! Je m’appelle Amélie.\n" +
        "Bad News            en_US    # Hello! My name is Bad News.\n" +
        "Eddy (English (US)) en_US    # Hello! My name is Eddy.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
        "Jacques             fr_FR    # Bonjour, je m’appelle Jacques.\n";

    [Fact]
    public void ListVoices_Always_RunsSayVoiceListOnce()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        new SayEngine(runner, new CurrentSound()).ListVoices();

        var call = Assert.Single(runner.RunCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "?"], call.Arguments);
    }

    [Fact]
    public void ListVoices_Always_StartsNoProcess()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Empty(runner.StartCalls);
    }

    [Fact]
    public void ListVoices_SayOutput_ReturnsNamesAndLocalesInListedOrder()
    {
        var runner = FakeProcessRunner.Succeeding(Voices);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal(
            [
                new SystemVoice("Albert", "en_US"),
                new SystemVoice("Amélie (French (Canada))", "fr_CA"),
                new SystemVoice("Bad News", "en_US"),
                new SystemVoice("Eddy (English (US))", "en_US"),
                new SystemVoice("Thomas", "fr_FR"),
                new SystemVoice("Jacques", "fr_FR"),
            ],
            voices);
    }

    [Fact]
    public void ListVoices_EmptyOutput_ReturnsEmptyList()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Empty(voices);
    }

    [Fact]
    public void ListVoices_SayFails_ReturnsEmptyList()
    {
        var runner = FakeProcessRunner.Failing(Voices);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Empty(voices);
    }

    [Fact]
    public void ListVoices_OutputWithBlankLines_SkipsBlankLines()
    {
        const string output =
            "\n" +
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "   \n" +
            "\t\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
            "\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US"), new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Fact]
    public void ListVoices_LineWithoutHash_ParsesWholeLineAsNameAndLocale()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "Thomas              fr_FR\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US"), new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Fact]
    public void ListVoices_LineWithoutHashWithTrailingSpaces_ParsesLocale()
    {
        const string output = "Thomas              fr_FR    \n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Fact]
    public void ListVoices_LineWithoutHashAndNameWithSpaces_ParsesNameWithoutLocale()
    {
        const string output = "Bad News            en_US\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Bad News", "en_US")], voices);
    }

    [Fact]
    public void ListVoices_HashInsideSample_SplitsOnFirstHashOnly()
    {
        const string output = "Albert              en_US    # Hello! # My name is Albert.\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US")], voices);
    }

    [Fact]
    public void ListVoices_LocaleAfterSecondHash_UsesLocaleBeforeFirstHash()
    {
        const string output = "Albert              en_US    # Hello! # fr_FR\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US")], voices);
    }

    [Fact]
    public void ListVoices_LineWithTrailingSpaces_ParsesNameAndLocale()
    {
        const string output = "Bad News            en_US    # Hello! My name is Bad News.   \n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Bad News", "en_US")], voices);
    }

    [Fact]
    public void ListVoices_CrlfLineEndings_ParsesNamesAndLocales()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\r\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\r\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US"), new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Fact]
    public void ListVoices_CrlfLineEndingsWithoutHash_ParsesLocales()
    {
        const string output =
            "Albert              en_US\r\n" +
            "Thomas              fr_FR\r\n";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US"), new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Fact]
    public void ListVoices_LastLineWithoutNewline_ParsesLastLine()
    {
        const string output =
            "Albert              en_US    # Hello! My name is Albert.\n" +
            "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.";
        var runner = FakeProcessRunner.Succeeding(output);

        var voices = new SayEngine(runner, new CurrentSound()).ListVoices();

        Assert.Equal([new SystemVoice("Albert", "en_US"), new SystemVoice("Thomas", "fr_FR")], voices);
    }

    [Theory]
    [InlineData("J'ai un chien")]
    [InlineData("L'été coûte \"5 $\"")]
    [InlineData("Ça coûte 5 $ ; c'est cher")]
    public void Speak_Text_StartsSayWithVoiceAndTextAsArguments(string text)
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new SayEngine(runner, new CurrentSound()).Speak("Thomas", text);

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", text], call.Arguments);
    }

    [Fact]
    public void Speak_VoiceWithSpaces_PassesVoiceAsOneArgument()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new SayEngine(runner, new CurrentSound()).Speak("Eddy (English (US))", "le chat");

        var call = Assert.Single(runner.StartCalls);
        Assert.Equal(["-v", "Eddy (English (US))", "le chat"], call.Arguments);
    }

    [Fact]
    public void Speak_Always_RunsNoWaitingProcess()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);

        new SayEngine(runner, new CurrentSound()).Speak("Thomas", "le chat");

        Assert.Empty(runner.RunCalls);
    }

    [Fact]
    public void Speak_StartThrowsWin32Exception_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        var exception = Record.Exception(() => new SayEngine(runner, new CurrentSound()).Speak("Thomas", "le chat"));

        Assert.Null(exception);
    }

    [Fact]
    public void Speak_StartThrowsInvalidOperationException_DoesNotThrow()
    {
        var runner = FakeProcessRunner.StartThrowing(new InvalidOperationException("No file name was specified."));

        var exception = Record.Exception(() => new SayEngine(runner, new CurrentSound()).Speak("Thomas", "le chat"));

        Assert.Null(exception);
    }

    [Fact]
    public void Speak_StartThrows_StillAttemptedStartOnce()
    {
        var runner = FakeProcessRunner.StartThrowing(new Win32Exception(2, "No such file or directory"));

        Record.Exception(() => new SayEngine(runner, new CurrentSound()).Speak("Thomas", "le chat"));

        Assert.Single(runner.StartCalls);
    }

    [Fact]
    public void Speak_PreviousSpeechStarted_StopsItBeforeStarting()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);
        var engine = new SayEngine(runner, new CurrentSound());
        engine.Speak("Thomas", "le chat");

        engine.Speak("Thomas", "l'été");

        Assert.Equal<string>(["start le chat", "stop le chat", "start l'été"], runner.SoundEvents);
    }

    [Fact]
    public void Speak_RecordingStarted_StopsRecordingBeforeStarting()
    {
        var runner = FakeProcessRunner.Succeeding(string.Empty);
        var sound = new CurrentSound();
        new AfplayPlayer(runner, sound).Play("/content/cat.wav");

        new SayEngine(runner, sound).Speak("Thomas", "l'été");

        Assert.Equal<string>(["start /content/cat.wav", "stop /content/cat.wav", "start l'été"], runner.SoundEvents);
    }

    [Fact]
    public void Speak_StartFails_StillStopsPreviousSpeech()
    {
        var runner = FakeProcessRunner.StartThrowingFor("l'été", new Win32Exception(2, "No such file or directory"));
        var engine = new SayEngine(runner, new CurrentSound());
        engine.Speak("Thomas", "le chat");

        engine.Speak("Thomas", "l'été");

        Assert.Equal<string>(["start le chat", "stop le chat", "start l'été"], runner.SoundEvents);
    }

    [Fact]
    public void Speak_PreviousStartFailed_StopsNothingMore()
    {
        var runner = FakeProcessRunner.StartThrowingFor("l'été", new Win32Exception(2, "No such file or directory"));
        var engine = new SayEngine(runner, new CurrentSound());
        engine.Speak("Thomas", "le chat");
        engine.Speak("Thomas", "l'été");

        engine.Speak("Thomas", "le chien");

        Assert.Equal<string>(["start le chat", "stop le chat", "start l'été", "start le chien"], runner.SoundEvents);
    }
}
