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
    public void ShufflePrompt_Always_ReturnsSpecText()
    {
        Assert.Equal("Shuffle the words? (Y/n)", Messages.ShufflePrompt);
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

    [Theory]
    [InlineData(2, "Notes are not closed: \"----\" on line 2 has no closing \"----\".")]
    [InlineData(15, "Notes are not closed: \"----\" on line 15 has no closing \"----\".")]
    public void NotesNotClosed_Line_ReturnsSpecText(int line, string expected)
    {
        Assert.Equal(expected, Messages.NotesNotClosed(line));
    }

    [Fact]
    public void ConfigInvalid_Always_ReturnsSpecText()
    {
        Assert.Equal("The config file is invalid. Would you like to restore the default? (y/n)", Messages.ConfigInvalid);
    }

    [Fact]
    public void ConfigExit_Always_ReturnsSpecText()
    {
        Assert.Equal(
            "Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.",
            Messages.ConfigExit);
    }

    [Theory]
    [InlineData("Ocean", "Theme file Ocean.json is invalid. Using Dark.")]
    [InlineData("Été", "Theme file Été.json is invalid. Using Dark.")]
    [InlineData("{0}", "Theme file {0}.json is invalid. Using Dark.")]
    public void ThemeInvalid_Name_ReturnsSpecText(string name, string expected)
    {
        Assert.Equal(expected, Messages.ThemeInvalid(name));
    }

    [Fact]
    public void NarrowWindow_Always_ReturnsSpecText()
    {
        Assert.Equal("Please widen the window to at least 80 columns.", Messages.NarrowWindow);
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
    public void QuitApp_Always_ReturnsSpecText()
    {
        Assert.Equal("Quit vocabdrill? (y/n)", Messages.QuitApp);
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

    [Fact]
    public void FileEmpty_Always_ReturnsSpecText()
    {
        Assert.Equal("The file is empty.", Messages.FileEmpty);
    }

    [Theory]
    [InlineData(1, "Invalid file structure on line 1. Each line must be: original<Tab>translation.")]
    [InlineData(1234, "Invalid file structure on line 1234. Each line must be: original<Tab>translation.")]
    public void FileInvalidStructure_Line_ReturnsSpecText(int line, string expected)
    {
        Assert.Equal(expected, Messages.FileInvalidStructure(line));
    }

    [Fact]
    public void FileInvalidEncoding_Always_ReturnsSpecText()
    {
        Assert.Equal("The file must be UTF-8 encoded.", Messages.FileInvalidEncoding);
    }

    [Fact]
    public void FileAccessDenied_Always_ReturnsSpecText()
    {
        Assert.Equal("Cannot read the file: permission denied.", Messages.FileAccessDenied);
    }

    [Fact]
    public void FileReadFailed_Always_ReturnsSpecText()
    {
        Assert.Equal("Could not read the file: general error.", Messages.FileReadFailed);
    }

    [Theory]
    [InlineData("0 minutes", "Today practice time: 0 minutes")]
    [InlineData("35 minutes", "Today practice time: 35 minutes")]
    public void TodayTime_Time_ReturnsSpecText(string time, string expected)
    {
        Assert.Equal(expected, Messages.TodayTime(time));
    }

    [Theory]
    [InlineData("0 minutes", "Week practice time: 0 minutes")]
    [InlineData("2 hours, 10 minutes", "Week practice time: 2 hours, 10 minutes")]
    public void WeekTime_Time_ReturnsSpecText(string time, string expected)
    {
        Assert.Equal(expected, Messages.WeekTime(time));
    }

    [Fact]
    public void StatisticsTitle_Always_ReturnsSpecText()
    {
        Assert.Equal("STATISTICS", Messages.StatisticsTitle);
    }

    [Fact]
    public void NoPractice_Always_ReturnsSpecText()
    {
        Assert.Equal("No practice yet.", Messages.NoPractice);
    }

    [Fact]
    public void Earlier_Always_ReturnsSpecText()
    {
        Assert.Equal("Earlier", Messages.Earlier);
    }

    [Fact]
    public void StatisticsReturn_Always_ReturnsSpecText()
    {
        Assert.Equal("Press Esc or Enter to return to the menu.", Messages.StatisticsReturn);
    }

    [Theory]
    [InlineData(
        "French/food.txt",
        "Invalid file structure on line 3. Each line must be: original<Tab>translation.",
        "French/food.txt: Invalid file structure on line 3. Each line must be: original<Tab>translation.")]
    [InlineData("Archive/été.txt", "The file is empty.", "Archive/été.txt: The file is empty.")]
    public void SyncFileError_PathAndMessage_ReturnsSpecText(string path, string message, string expected)
    {
        Assert.Equal(expected, Messages.SyncFileError(path, message));
    }
}
