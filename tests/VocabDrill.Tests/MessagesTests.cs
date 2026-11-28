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
}
