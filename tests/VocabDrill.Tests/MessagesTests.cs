namespace VocabDrill.Tests;

public sealed class MessagesTests
{
    [Fact]
    public void MenuPrompt_Always_ReturnsSpecText()
    {
        Assert.Equal("Enter a file name or number:", Messages.MenuPrompt);
    }

    [Fact]
    public void FileNotFound_Always_ReturnsSpecText()
    {
        Assert.Equal("File not found.", Messages.FileNotFound);
    }

    [Fact]
    public void InvalidRepetitions_Always_ReturnsSpecText()
    {
        Assert.Equal("Invalid input. Enter a number from 1 to 99.", Messages.InvalidRepetitions);
    }

    [Fact]
    public void RepetitionsPrompt_DefaultFive_ReturnsSpecText()
    {
        Assert.Equal("Enter repetitions per word (5):", Messages.RepetitionsPrompt(5));
    }

    [Fact]
    public void RepetitionsPrompt_DefaultTwelve_ShowsTwelve()
    {
        Assert.Equal("Enter repetitions per word (12):", Messages.RepetitionsPrompt(12));
    }

    [Fact]
    public void DuplicateNames_TwoNumbers_ReturnsSpecText()
    {
        var message = Messages.DuplicateNames("irregular", [3, 4]);

        Assert.Equal("Several files are named \"irregular\": 3, 4. Enter the file number.", message);
    }

    [Fact]
    public void DuplicateNames_ThreeNumbers_SeparatesWithCommaAndSpace()
    {
        var message = Messages.DuplicateNames("food", [2, 17, 105]);

        Assert.Equal("Several files are named \"food\": 2, 17, 105. Enter the file number.", message);
    }

    [Theory]
    [InlineData("{0}", "Several files are named \"{0}\": 3, 4. Enter the file number.")]
    [InlineData("\"été\"", "Several files are named \"\"été\"\": 3, 4. Enter the file number.")]
    public void DuplicateNames_NameWithBracesOrQuotes_InsertsNameLiterally(string name, string expected)
    {
        var message = Messages.DuplicateNames(name, [3, 4]);

        Assert.Equal(expected, message);
    }

    [Theory]
    [InlineData("Thomas", "Voice is unavailable: no voice found for Thomas.")]
    [InlineData("fr_FR", "Voice is unavailable: no voice found for fr_FR.")]
    [InlineData("Bad News", "Voice is unavailable: no voice found for Bad News.")]
    [InlineData("{0}", "Voice is unavailable: no voice found for {0}.")]
    public void VoiceUnavailable_Voice_ReturnsSpecText(string voice, string expected)
    {
        Assert.Equal(expected, Messages.VoiceUnavailable(voice));
    }

    [Fact]
    public void TranslationPrompt_Always_ReturnsSpecText()
    {
        Assert.Equal("Enter the translation:", Messages.TranslationPrompt);
    }

    [Fact]
    public void Correct_Always_ReturnsSpecText()
    {
        Assert.Equal("Great!", Messages.Correct);
    }

    [Theory]
    [InlineData("chien", "Wrong. The correct answer is: chien")]
    [InlineData("été", "Wrong. The correct answer is: été")]
    [InlineData("{0}", "Wrong. The correct answer is: {0}")]
    public void Wrong_Translation_ReturnsSpecText(string translation, string expected)
    {
        Assert.Equal(expected, Messages.Wrong(translation));
    }

    [Theory]
    [InlineData("chat", "The correct answer is: chat")]
    [InlineData("garçon", "The correct answer is: garçon")]
    [InlineData("{0}", "The correct answer is: {0}")]
    public void Skipped_Translation_ReturnsSpecText(string translation, string expected)
    {
        Assert.Equal(expected, Messages.Skipped(translation));
    }

    [Fact]
    public void ExitSession_Always_ReturnsSpecText()
    {
        Assert.Equal("End this session? (y/n)", Messages.ExitSession);
    }

    [Fact]
    public void Congratulations_Always_ReturnsSpecText()
    {
        Assert.Equal("CONGRATULATIONS!!!", Messages.Congratulations);
    }

    [Theory]
    [InlineData("1 minute, 5 seconds", "Practice time: 1 minute, 5 seconds")]
    [InlineData("95 minutes, 30 seconds", "Practice time: 95 minutes, 30 seconds")]
    public void PracticeTime_Time_ReturnsSpecText(string time, string expected)
    {
        Assert.Equal(expected, Messages.PracticeTime(time));
    }

    [Fact]
    public void ReturnToMenu_Always_ReturnsSpecText()
    {
        Assert.Equal("Press any key to return to the menu.", Messages.ReturnToMenu);
    }
}
