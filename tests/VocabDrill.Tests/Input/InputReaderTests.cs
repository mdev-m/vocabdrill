using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class InputReaderTests
{
    private int _plays;
    private int _tips;

    [Fact]
    public void ReadLine_WordThenEnter_ReturnsEnteredWord()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("bonjour"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("bonjour", line);
    }

    [Fact]
    public void ReadLine_WordThenEnter_EchoesWordAndNewLine()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("bonjour"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("bonjour\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_EnterOnEmptyInput_ReturnsEmptyEntered()
    {
        var terminal = new ScriptedTerminal(Keys.Enter);

        var line = InputReader.ReadLine(terminal, true, Play);

        AssertEntered("", line);
    }

    [Fact]
    public void ReadLine_EnterOnEmptyInput_EchoesNewLine()
    {
        var terminal = new ScriptedTerminal(Keys.Enter);

        InputReader.ReadLine(terminal, true, Play);

        Assert.Equal("\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_KeysAfterEnter_AreNotRead()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chat"), Keys.Enter, Keys.Char('x')]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Theory]
    [InlineData("été")]
    [InlineData("garçon")]
    [InlineData("cœur")]
    [InlineData("le chat")]
    public void ReadLine_FrenchText_ReturnsTextAsTyped(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered(text, line);
    }

    [Theory]
    [InlineData("été")]
    [InlineData("garçon")]
    [InlineData("cœur")]
    public void ReadLine_FrenchText_EchoesTextAsTyped(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal(text + "\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_BackspaceAfterText_RemovesLastCharacter()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chienn"), Keys.Backspace, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("chien", line);
    }

    [Fact]
    public void ReadLine_BackspaceAfterText_EchoesErase()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chienn"), Keys.Backspace, Keys.Enter]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("chienn\b \b\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_TwoBackspaces_RemoveTwoCharacters()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chatte"), Keys.Backspace, Keys.Backspace, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("chat", line);
    }

    [Fact]
    public void ReadLine_BackspaceOnEmptyInput_EchoesNothing()
    {
        var terminal = new ScriptedTerminal(Keys.Backspace, Keys.Enter);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_BackspaceOnEmptyInputThenText_ReturnsText()
    {
        var terminal = new ScriptedTerminal([Keys.Backspace, .. Keys.Text("chat"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("chat", line);
    }

    [Fact]
    public void ReadLine_BackspaceAfterPrecomposedAccent_RemovesAccentedLetter()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("café"), Keys.Backspace, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("caf", line);
    }

    [Fact]
    public void ReadLine_BackspaceAfterDecomposedAccent_RemovesWholeLetter()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("cafe\u0301"), Keys.Backspace, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("caf", line);
    }

    [Fact]
    public void ReadLine_BackspaceAfterDecomposedAccent_EchoesOneErase()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("cafe\u0301"), Keys.Backspace, Keys.Enter]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("cafe\u0301\b \b\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_EscapeWhileTyping_ReturnsEscaped()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("bon"), Keys.Escape]);

        var line = InputReader.ReadLine(terminal, false, null);

        Assert.IsType<InputLine.Escaped>(line);
    }

    [Fact]
    public void ReadLine_EscapeWhileTyping_EchoesNothingMore()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("bon"), Keys.Escape]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("bon", terminal.Output);
    }

    [Fact]
    public void ReadLine_EscapeOnEmptyInput_ReturnsEscaped()
    {
        var terminal = new ScriptedTerminal(Keys.Escape);

        var line = InputReader.ReadLine(terminal, true, Play);

        Assert.IsType<InputLine.Escaped>(line);
    }

    [Fact]
    public void ReadLine_LeftArrowOnEmptyInputWithPages_ReturnsPreviousPage()
    {
        var terminal = new ScriptedTerminal(Keys.LeftArrow);

        var line = InputReader.ReadLine(terminal, true, null);

        Assert.IsType<InputLine.PreviousPage>(line);
    }

    [Fact]
    public void ReadLine_RightArrowOnEmptyInputWithPages_ReturnsNextPage()
    {
        var terminal = new ScriptedTerminal(Keys.RightArrow);

        var line = InputReader.ReadLine(terminal, true, null);

        Assert.IsType<InputLine.NextPage>(line);
    }

    [Fact]
    public void ReadLine_ArrowOnEmptyInputWithPages_EchoesNothing()
    {
        var terminal = new ScriptedTerminal(Keys.RightArrow);

        InputReader.ReadLine(terminal, true, null);

        Assert.Equal("", terminal.Output);
    }

    [Fact]
    public void ReadLine_LeftArrowAfterInputErased_ReturnsPreviousPage()
    {
        var terminal = new ScriptedTerminal(Keys.Char('a'), Keys.Backspace, Keys.LeftArrow);

        var line = InputReader.ReadLine(terminal, true, null);

        Assert.IsType<InputLine.PreviousPage>(line);
    }

    [Fact]
    public void ReadLine_ArrowsOnNonEmptyInputWithPages_AreIgnored()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), Keys.LeftArrow, Keys.RightArrow, .. Keys.Text("at"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, true, null);

        AssertEntered("chat", line);
    }

    [Fact]
    public void ReadLine_ArrowsOnNonEmptyInputWithPages_EchoNothing()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), Keys.LeftArrow, Keys.RightArrow, .. Keys.Text("at"), Keys.Enter]);

        InputReader.ReadLine(terminal, true, null);

        Assert.Equal("chat\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_ArrowsOnEmptyInputWithoutPages_AreIgnored()
    {
        var terminal = new ScriptedTerminal([Keys.LeftArrow, Keys.RightArrow, .. Keys.Text("chat"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("chat", line);
    }

    [Fact]
    public void ReadLine_ArrowsOnEmptyInputWithoutPages_EchoNothing()
    {
        var terminal = new ScriptedTerminal([Keys.LeftArrow, Keys.RightArrow, .. Keys.Text("chat"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("chat\n", terminal.Output);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyOnEmptyInputAtMenuPrompt_ReturnsRefresh(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal(refreshKey, Keys.Enter);

        var line = InputReader.ReadLine(terminal, true, null);

        Assert.IsType<InputLine.Refresh>(line);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyAfterTextAtMenuPrompt_ReturnsRefresh(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chat"), refreshKey, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, true, null);

        Assert.IsType<InputLine.Refresh>(line);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyAfterTextAtMenuPrompt_EchoesNothingMore(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chat"), refreshKey, Keys.Enter]);

        InputReader.ReadLine(terminal, true, null);

        Assert.Equal("chat", terminal.Output);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyAfterTextAtMenuPrompt_ReadsNoFurtherKeys(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("chat"), refreshKey, Keys.Enter]);

        InputReader.ReadLine(terminal, true, null);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyWhileTypingAtOtherPrompt_IsIgnored(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), refreshKey, .. Keys.Text("at"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("chat", line);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyWhileTypingAtOtherPrompt_EchoesNothing(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), refreshKey, .. Keys.Text("at"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("chat\n", terminal.Output);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void ReadLine_RefreshKeyOnEmptyInputAtOtherPrompt_IsIgnored(ConsoleKeyInfo refreshKey)
    {
        var terminal = new ScriptedTerminal(refreshKey, Keys.Enter);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("", line);
    }

    [Theory]
    [InlineData('r')]
    [InlineData('R')]
    public void ReadLine_RWithoutControlAtMenuPrompt_IsText(char letter)
    {
        var terminal = new ScriptedTerminal(Keys.Char(letter), Keys.Enter);

        var line = InputReader.ReadLine(terminal, true, null);

        AssertEntered(letter.ToString(), line);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.Delete)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    [InlineData('\0', ConsoleKey.DownArrow)]
    [InlineData('\0', ConsoleKey.Home)]
    [InlineData('\0', ConsoleKey.F1)]
    public void ReadLine_UnlistedKeyWhileTyping_IsIgnored(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), Keys.Special(keyChar, key), .. Keys.Text("at"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, true, Play);

        AssertEntered("chat", line);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.Delete)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    [InlineData('\0', ConsoleKey.DownArrow)]
    [InlineData('\0', ConsoleKey.Home)]
    [InlineData('\0', ConsoleKey.F1)]
    public void ReadLine_UnlistedKeyWhileTyping_EchoesNothing(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ch"), Keys.Special(keyChar, key), .. Keys.Text("at"), Keys.Enter]);

        InputReader.ReadLine(terminal, true, Play);

        Assert.Equal("chat\n", terminal.Output);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void ReadLine_UnlistedKeyOnEmptyInput_IsIgnored(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Special(keyChar, key), Keys.Enter);

        var line = InputReader.ReadLine(terminal, true, Play);

        AssertEntered("", line);
    }

    [Fact]
    public void ReadLine_PpOnEmptyInput_PlaysOnce()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(1, _plays);
    }

    [Fact]
    public void ReadLine_PpOnEmptyInput_EchoesFirstPAndErasesIt()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("p\b \b\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_PpThenWord_ReturnsWordOnly()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ppchat"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("chat", line);
    }

    [Fact]
    public void ReadLine_PpThenWord_EchoesEraseThenWord()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ppchat"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("p\b \bchat\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_PpTwice_PlaysTwice()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pppp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(2, _plays);
    }

    [Fact]
    public void ReadLine_PpTwice_ReturnsEmptyEntered()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pppp"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("", line);
    }

    [Fact]
    public void ReadLine_PpThenSingleP_ReturnsP()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ppp"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("p", line);
    }

    [Fact]
    public void ReadLine_PpThenSingleP_EchoesP()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ppp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("p\b \bp\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_PpAfterInputErased_Plays()
    {
        var terminal = new ScriptedTerminal([Keys.Char('a'), Keys.Backspace, .. Keys.Text("pp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(1, _plays);
    }

    [Fact]
    public void ReadLine_BackspaceAfterPp_EchoesNothing()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Backspace, Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("p\b \b\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_BackspaceAfterPp_ReturnsEmptyEntered()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Backspace, Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("", line);
    }

    [Theory]
    [InlineData("pa")]
    [InlineData("app")]
    [InlineData("PP")]
    [InlineData("pP")]
    [InlineData("Pp")]
    [InlineData("p")]
    public void ReadLine_NotPpOnEmptyInput_ReturnsTextAsTyped(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered(text, line);
    }

    [Theory]
    [InlineData("pa")]
    [InlineData("app")]
    [InlineData("PP")]
    [InlineData("pP")]
    [InlineData("Pp")]
    [InlineData("p")]
    public void ReadLine_NotPpOnEmptyInput_DoesNotPlay(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(0, _plays);
    }

    [Fact]
    public void ReadLine_NotPpOnEmptyInput_EchoesTextAsTyped()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("app"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("app\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_PEscape_ReturnsEscaped()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Escape);

        var line = InputReader.ReadLine(terminal, false, Play);

        Assert.IsType<InputLine.Escaped>(line);
    }

    [Fact]
    public void ReadLine_PpWithoutPlay_ReturnsPp()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null);

        AssertEntered("pp", line);
    }

    [Fact]
    public void ReadLine_PpWithoutPlay_EchoesPp()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null);

        Assert.Equal("pp\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_PBackspaceP_ReturnsP()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Backspace, Keys.Char('p'), Keys.Enter);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("p", line);
    }

    [Fact]
    public void ReadLine_PBackspaceP_DoesNotPlay()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Backspace, Keys.Char('p'), Keys.Enter);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(0, _plays);
    }

    [Fact]
    public void ReadLine_PBackspaceP_EchoesPEraseP()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Backspace, Keys.Char('p'), Keys.Enter);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("p\b \bp\n", terminal.Output);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void ReadLine_IgnoredKeyBetweenPs_ReturnsPp(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Special(keyChar, key), Keys.Char('p'), Keys.Enter);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("pp", line);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void ReadLine_IgnoredKeyBetweenPs_DoesNotPlay(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Special(keyChar, key), Keys.Char('p'), Keys.Enter);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal(0, _plays);
    }

    [Fact]
    public void ReadLine_LeftArrowBetweenPsWithPages_ReturnsPp()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.LeftArrow, Keys.Char('p'), Keys.Enter);

        var line = InputReader.ReadLine(terminal, true, Play);

        AssertEntered("pp", line);
    }

    [Fact]
    public void ReadLine_LeftArrowBetweenPsWithPages_DoesNotPlay()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.LeftArrow, Keys.Char('p'), Keys.Enter);

        InputReader.ReadLine(terminal, true, Play);

        Assert.Equal(0, _plays);
    }

    [Fact]
    public void ReadLine_TtOnEmptyInput_ShowsTipOnce()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(1, _tips);
    }

    [Fact]
    public void ReadLine_TtOnEmptyInput_EchoesFirstTAndErasesItBeforeTip()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, WritingTip(terminal));

        Assert.Equal("t\b \b<tip>\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_TtOnEmptyInput_ReturnsEmptyEntered()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("", line);
    }

    [Fact]
    public void ReadLine_TtThenWord_ReturnsWordOnly()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ttune fenêtre"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("une fenêtre", line);
    }

    [Fact]
    public void ReadLine_TtThenWord_EchoesEraseTipThenWord()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ttune fenêtre"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, WritingTip(terminal));

        Assert.Equal("t\b \b<tip>une fenêtre\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_TtTwice_ShowsTipOnce()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tttt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(1, _tips);
    }

    [Fact]
    public void ReadLine_TtTwice_ReturnsSecondTtAsText()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tttt"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("tt", line);
    }

    [Fact]
    public void ReadLine_TtTwice_EchoesSecondTt()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tttt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, WritingTip(terminal));

        Assert.Equal("t\b \b<tip>tt\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_TtThenSingleT_ReturnsT()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ttt"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("t", line);
    }

    [Fact]
    public void ReadLine_TtAfterInputErased_ShowsTip()
    {
        var terminal = new ScriptedTerminal([Keys.Char('a'), Keys.Backspace, .. Keys.Text("tt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(1, _tips);
    }

    [Fact]
    public void ReadLine_BackspaceAfterTt_EchoesNothing()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Backspace, Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, WritingTip(terminal));

        Assert.Equal("t\b \b<tip>\n", terminal.Output);
    }

    [Theory]
    [InlineData("ta")]
    [InlineData("att")]
    [InlineData("TT")]
    [InlineData("tT")]
    [InlineData("Tt")]
    [InlineData("t")]
    public void ReadLine_NotTtOnEmptyInput_ReturnsTextAsTyped(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered(text, line);
    }

    [Theory]
    [InlineData("ta")]
    [InlineData("att")]
    [InlineData("TT")]
    [InlineData("tT")]
    [InlineData("Tt")]
    [InlineData("t")]
    public void ReadLine_NotTtOnEmptyInput_DoesNotShowTip(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(0, _tips);
    }

    [Fact]
    public void ReadLine_TtWithoutTip_ReturnsTt()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play);

        AssertEntered("tt", line);
    }

    [Fact]
    public void ReadLine_TtWithoutTip_EchoesTt()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play);

        Assert.Equal("tt\n", terminal.Output);
    }

    [Fact]
    public void ReadLine_TBackspaceT_DoesNotShowTip()
    {
        var terminal = new ScriptedTerminal(Keys.Char('t'), Keys.Backspace, Keys.Char('t'), Keys.Enter);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(0, _tips);
    }

    [Fact]
    public void ReadLine_TBackspaceT_ReturnsT()
    {
        var terminal = new ScriptedTerminal(Keys.Char('t'), Keys.Backspace, Keys.Char('t'), Keys.Enter);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("t", line);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void ReadLine_IgnoredKeyBetweenTs_ReturnsTt(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Char('t'), Keys.Special(keyChar, key), Keys.Char('t'), Keys.Enter);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("tt", line);
    }

    [Theory]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void ReadLine_IgnoredKeyBetweenTs_DoesNotShowTip(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Char('t'), Keys.Special(keyChar, key), Keys.Char('t'), Keys.Enter);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(0, _tips);
    }

    [Theory]
    [InlineData("pt")]
    [InlineData("tp")]
    public void ReadLine_MixedPairOnEmptyInput_ReturnsTextAsTyped(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play, Tip);

        AssertEntered(text, line);
    }

    [Theory]
    [InlineData("pt")]
    [InlineData("tp")]
    public void ReadLine_MixedPairOnEmptyInput_DoesNotPlay(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal(0, _plays);
    }

    [Theory]
    [InlineData("pt")]
    [InlineData("tp")]
    public void ReadLine_MixedPairOnEmptyInput_DoesNotShowTip(string text)
    {
        var terminal = new ScriptedTerminal([.. Keys.Text(text), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal(0, _tips);
    }

    [Fact]
    public void ReadLine_TtWithPlayAndTip_ShowsTipWithoutPlaying()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("tt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal((0, 1), (_plays, _tips));
    }

    [Fact]
    public void ReadLine_PpWithPlayAndTip_PlaysWithoutShowingTip()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal((1, 0), (_plays, _tips));
    }

    [Fact]
    public void ReadLine_PpThenTt_PlaysAndShowsTip()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pptt"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal((1, 1), (_plays, _tips));
    }

    [Fact]
    public void ReadLine_TtThenPp_ShowsTipAndPlays()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ttpp"), Keys.Enter]);

        InputReader.ReadLine(terminal, false, Play, Tip);

        Assert.Equal((1, 1), (_plays, _tips));
    }

    [Fact]
    public void ReadLine_TtThenPp_ReturnsEmptyEntered()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("ttpp"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, Play, Tip);

        AssertEntered("", line);
    }

    [Fact]
    public void ReadLine_PpWithTipOnly_ReturnsPp()
    {
        var terminal = new ScriptedTerminal([.. Keys.Text("pp"), Keys.Enter]);

        var line = InputReader.ReadLine(terminal, false, null, Tip);

        AssertEntered("pp", line);
    }

    [Fact]
    public void ReadLine_TThenEscape_DoesNotShowTip()
    {
        var terminal = new ScriptedTerminal(Keys.Char('t'), Keys.Escape);

        InputReader.ReadLine(terminal, false, null, Tip);

        Assert.Equal(0, _tips);
    }

    [Theory]
    [InlineData('y')]
    [InlineData('Y')]
    public void ReadYesNo_Yes_ReturnsTrue(char answer)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        var result = InputReader.ReadYesNo(terminal);

        Assert.True(result);
    }

    [Theory]
    [InlineData('n')]
    [InlineData('N')]
    public void ReadYesNo_No_ReturnsFalse(char answer)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        var result = InputReader.ReadYesNo(terminal);

        Assert.False(result);
    }

    [Theory]
    [InlineData('y', "y\n")]
    [InlineData('Y', "Y\n")]
    [InlineData('n', "n\n")]
    [InlineData('N', "N\n")]
    public void ReadYesNo_Answer_EchoesLetterAsTypedAndNewLine(char answer, string expected)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        InputReader.ReadYesNo(terminal);

        Assert.Equal(expected, terminal.Output);
    }

    [Fact]
    public void ReadYesNo_OtherKeysBeforeYes_ReturnsTrue()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Enter, Keys.Escape, Keys.Char('1'), Keys.Backspace, Keys.LeftArrow, Keys.Char('y'));

        var result = InputReader.ReadYesNo(terminal);

        Assert.True(result);
    }

    [Fact]
    public void ReadYesNo_OtherKeysBeforeNo_ReturnsFalse()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Enter, Keys.Escape, Keys.Char('1'), Keys.Char('n'));

        var result = InputReader.ReadYesNo(terminal);

        Assert.False(result);
    }

    [Fact]
    public void ReadYesNo_OtherKeysBeforeAnswer_EchoOnlyAnswer()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Enter, Keys.Escape, Keys.Char('1'), Keys.Backspace, Keys.Char('n'));

        InputReader.ReadYesNo(terminal);

        Assert.Equal("n\n", terminal.Output);
    }

    [Fact]
    public void ReadYesNo_KeysAfterAnswer_AreNotRead()
    {
        var terminal = new ScriptedTerminal(Keys.Char('y'), Keys.Char('n'));

        InputReader.ReadYesNo(terminal);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void ReadYesNoDefaultYes_Enter_ReturnsTrue()
    {
        var terminal = new ScriptedTerminal(Keys.Enter);

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.True(result);
    }

    [Fact]
    public void ReadYesNoDefaultYes_Enter_EchoesOnlyNewLine()
    {
        var terminal = new ScriptedTerminal(Keys.Enter);

        InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Equal("\n", terminal.Output);
    }

    [Theory]
    [InlineData('y')]
    [InlineData('Y')]
    public void ReadYesNoDefaultYes_Yes_ReturnsTrue(char answer)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.True(result);
    }

    [Theory]
    [InlineData('n')]
    [InlineData('N')]
    public void ReadYesNoDefaultYes_No_ReturnsFalse(char answer)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.False(result);
    }

    [Theory]
    [InlineData('y', "y\n")]
    [InlineData('Y', "Y\n")]
    [InlineData('n', "n\n")]
    [InlineData('N', "N\n")]
    public void ReadYesNoDefaultYes_Letter_EchoesLetterAsTypedAndNewLine(char answer, string expected)
    {
        var terminal = new ScriptedTerminal(Keys.Char(answer));

        InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Equal(expected, terminal.Output);
    }

    [Fact]
    public void ReadYesNoDefaultYes_XThenNo_ReturnsFalse()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Char('n'));

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.False(result);
    }

    [Fact]
    public void ReadYesNoDefaultYes_OtherKeysBeforeNo_EchoOnlyAnswer()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Char('1'), Keys.Char('é'), Keys.Backspace, Keys.LeftArrow, Keys.Char('n'));

        InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Equal("n\n", terminal.Output);
    }

    [Fact]
    public void ReadYesNoDefaultYes_OtherKeysBeforeEnter_ReturnsTrue()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Char('1'), Keys.Backspace, Keys.RightArrow, Keys.Enter);

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.True(result);
    }

    [Fact]
    public void ReadYesNoDefaultYes_Escape_ReturnsNull()
    {
        var terminal = new ScriptedTerminal(Keys.Escape);

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Null(result);
    }

    [Fact]
    public void ReadYesNoDefaultYes_Escape_EchoesNothing()
    {
        var terminal = new ScriptedTerminal(Keys.Escape);

        InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Equal(string.Empty, terminal.Output);
    }

    [Fact]
    public void ReadYesNoDefaultYes_XThenEscape_ReturnsNull()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Escape);

        var result = InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Null(result);
    }

    [Fact]
    public void ReadYesNoDefaultYes_KeysAfterAnswer_AreNotRead()
    {
        var terminal = new ScriptedTerminal(Keys.Enter, Keys.Char('n'));

        InputReader.ReadYesNoDefaultYes(terminal);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void WaitForEnter_OtherKeysBeforeEnter_ReadsUpToEnter()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Escape, Keys.Char('y'), Keys.Backspace, Keys.Enter, Keys.Char('a'));

        InputReader.WaitForEnter(terminal);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void WaitForEnter_OtherKeysBeforeEnter_EchoesNothing()
    {
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Escape, Keys.Char('y'), Keys.Enter);

        InputReader.WaitForEnter(terminal);

        Assert.Equal("", terminal.Output);
    }

    [Theory]
    [InlineData('a', ConsoleKey.A)]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData('\u001b', ConsoleKey.Escape)]
    [InlineData('\0', ConsoleKey.LeftArrow)]
    [InlineData('\t', ConsoleKey.Tab)]
    public void WaitForAnyKey_AnyKey_ReadsOneKey(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Special(keyChar, key), Keys.Char('a'));

        InputReader.WaitForAnyKey(terminal);

        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void WaitForAnyKey_LetterKey_EchoesNothing()
    {
        var terminal = new ScriptedTerminal(Keys.Char('a'));

        InputReader.WaitForAnyKey(terminal);

        Assert.Equal("", terminal.Output);
    }

    [Theory]
    [InlineData('\u001b', ConsoleKey.Escape)]
    [InlineData('\r', ConsoleKey.Enter)]
    public void ReadPageKey_EscapeOrEnter_ReturnsEscaped(char keyChar, ConsoleKey consoleKey)
    {
        var terminal = new ScriptedTerminal(Keys.Special(keyChar, consoleKey));

        var key = InputReader.ReadPageKey(terminal);

        Assert.IsType<InputLine.Escaped>(key);
    }

    [Fact]
    public void ReadPageKey_LeftArrow_ReturnsPreviousPage()
    {
        var terminal = new ScriptedTerminal(Keys.LeftArrow);

        var key = InputReader.ReadPageKey(terminal);

        Assert.IsType<InputLine.PreviousPage>(key);
    }

    [Fact]
    public void ReadPageKey_RightArrow_ReturnsNextPage()
    {
        var terminal = new ScriptedTerminal(Keys.RightArrow);

        var key = InputReader.ReadPageKey(terminal);

        Assert.IsType<InputLine.NextPage>(key);
    }

    [Fact]
    public void ReadPageKey_OtherKeysBeforeEscape_ReadsUpToEscape()
    {
        var terminal = new ScriptedTerminal(
            Keys.Char('c'), Keys.Char('é'), Keys.Backspace, Keys.F5, Keys.CtrlR,
            Keys.Special('\t', ConsoleKey.Tab), Keys.Special('\0', ConsoleKey.UpArrow), Keys.Char(' '), Keys.Escape, Keys.Char('a'));

        var key = InputReader.ReadPageKey(terminal);

        Assert.IsType<InputLine.Escaped>(key);
        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void ReadPageKey_OtherKeysBeforeRightArrow_ReturnsNextPage()
    {
        var terminal = new ScriptedTerminal(Keys.Char('s'), Keys.Backspace, Keys.RightArrow);

        var key = InputReader.ReadPageKey(terminal);

        Assert.IsType<InputLine.NextPage>(key);
    }

    [Fact]
    public void ReadPageKey_KeysUntilEscape_EchoNothing()
    {
        var terminal = new ScriptedTerminal(Keys.Char('c'), Keys.Char('é'), Keys.Backspace, Keys.F5, Keys.CtrlR, Keys.Escape);

        InputReader.ReadPageKey(terminal);

        Assert.Equal("", terminal.Output);
    }

    [Theory]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    public void WaitForContinue_EnterOrSpace_ReturnsTrue(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Special(keyChar, key));

        var result = InputReader.WaitForContinue(terminal);

        Assert.True(result);
    }

    [Fact]
    public void WaitForContinue_Escape_ReturnsFalse()
    {
        var terminal = new ScriptedTerminal(Keys.Escape);

        var result = InputReader.WaitForContinue(terminal);

        Assert.False(result);
    }

    [Fact]
    public void WaitForContinue_OtherKeysBeforeSpace_ReadsUpToSpace()
    {
        var terminal = new ScriptedTerminal(
            Keys.Char('c'), Keys.Char('y'), Keys.Char('n'), Keys.Char('é'), Keys.Backspace, Keys.LeftArrow, Keys.RightArrow,
            Keys.Special('\t', ConsoleKey.Tab), Keys.Char(' '), Keys.Char('a'));

        var result = InputReader.WaitForContinue(terminal);

        Assert.True(result);
        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Fact]
    public void WaitForContinue_OtherKeysBeforeEscape_ReturnsFalse()
    {
        var terminal = new ScriptedTerminal(Keys.Char('c'), Keys.Backspace, Keys.RightArrow, Keys.Escape, Keys.Char('a'));

        var result = InputReader.WaitForContinue(terminal);

        Assert.False(result);
        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Theory]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    [InlineData('\u001b', ConsoleKey.Escape)]
    public void WaitForContinue_AnyKeys_EchoesNothing(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Char('c'), Keys.Char('h'), Keys.Backspace, Keys.Special(keyChar, key));

        InputReader.WaitForContinue(terminal);

        Assert.Equal("", terminal.Output);
    }

    [Theory]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    public void ReadContinue_EnterOrSpace_ReturnsTrue(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal(Keys.Special(keyChar, key));

        var result = InputReader.ReadContinue(terminal, Play);

        Assert.True(result);
    }

    [Fact]
    public void ReadContinue_Escape_ReturnsFalse()
    {
        var terminal = new ScriptedTerminal(Keys.Escape);

        var result = InputReader.ReadContinue(terminal, Play);

        Assert.False(result);
    }

    [Fact]
    public void ReadContinue_OtherKeysBeforeSpace_ReadsUpToSpace()
    {
        var terminal = new ScriptedTerminal(
            Keys.Char('c'), Keys.Char('y'), Keys.Char('n'), Keys.Char('é'), Keys.Backspace, Keys.LeftArrow, Keys.RightArrow,
            Keys.F5, Keys.Special('\t', ConsoleKey.Tab), Keys.Char(' '), Keys.Char('a'));

        var result = InputReader.ReadContinue(terminal, Play);

        Assert.True(result);
        Assert.Equal(1, terminal.RemainingKeys);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("p", 0)]
    [InlineData("pp", 1)]
    [InlineData("ppp", 1)]
    [InlineData("pppp", 2)]
    [InlineData("cpp", 1)]
    [InlineData("pcp", 0)]
    [InlineData("pcpp", 1)]
    [InlineData("PP", 0)]
    [InlineData("pP", 0)]
    [InlineData("tt", 0)]
    public void ReadContinue_TypedKeys_PlaysOncePerConsecutivePair(string typed, int expectedPlays)
    {
        var terminal = new ScriptedTerminal().Type(typed).Press(Keys.Enter);

        InputReader.ReadContinue(terminal, Play);

        Assert.Equal(expectedPlays, _plays);
    }

    [Fact]
    public void ReadContinue_BackspaceBetweenPlayKeys_DoesNotPlay()
    {
        var terminal = new ScriptedTerminal(Keys.Char('p'), Keys.Backspace, Keys.Char('p'), Keys.Enter);

        InputReader.ReadContinue(terminal, Play);

        Assert.Equal(0, _plays);
    }

    [Fact]
    public void ReadContinue_PlayKeysWithoutSound_AreIgnored()
    {
        var terminal = new ScriptedTerminal().Type("pp").Press(Keys.Enter);

        var result = InputReader.ReadContinue(terminal, null);

        Assert.True(result);
        Assert.Equal(0, terminal.RemainingKeys);
    }

    [Fact]
    public void ReadContinue_PlayKeysAndOtherKeys_EchoNothing()
    {
        string? output = null;
        var terminal = new ScriptedTerminal();
        terminal.Type("ppchat").Press(Keys.Backspace).Do(() => output = terminal.Output).Press(Keys.Enter);

        InputReader.ReadContinue(terminal, Play);

        Assert.Equal(string.Empty, output);
    }

    private void Play()
    {
        _plays++;
    }

    private void Tip()
    {
        _tips++;
    }

    private static Action WritingTip(ScriptedTerminal terminal) => () => terminal.Write("<tip>");

    private static void AssertEntered(string expected, InputLine line)
    {
        var entered = Assert.IsType<InputLine.Entered>(line);
        Assert.Equal(expected, entered.Text);
    }
}
