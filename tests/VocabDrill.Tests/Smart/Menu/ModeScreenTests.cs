namespace VocabDrill.Tests;

public sealed class ModeScreenTests
{
    [Fact]
    public void Render_NoMessages_ReturnsWelcomeThenModes()
    {
        var lines = ModeScreen.Render([]);

        Assert.Equal(["WELCOME TO VOCABDRILL!", "", "1. Simple", "2. Smart", ""], lines);
    }

    [Fact]
    public void Render_Messages_ShowsThemAboveWelcomeInOrder()
    {
        var lines = ModeScreen.Render(
            ["Theme file Ocean.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        Assert.Equal(
            [
                "Theme file Ocean.json is invalid. Using Dark.",
                "Please widen the window to at least 80 columns.",
                "WELCOME TO VOCABDRILL!",
                "",
                "1. Simple",
                "2. Smart",
                "",
            ],
            lines);
    }

    [Theory]
    [InlineData("1")]
    [InlineData(" 1")]
    [InlineData("1  ")]
    public void Parse_TrimmedOne_ReturnsSimple(string input)
    {
        var mode = ModeScreen.Parse(input);

        Assert.Equal(AppMode.Simple, mode);
    }

    [Theory]
    [InlineData("2")]
    [InlineData(" 2 ")]
    public void Parse_TrimmedTwo_ReturnsSmart(string input)
    {
        var mode = ModeScreen.Parse(input);

        Assert.Equal(AppMode.Smart, mode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("3")]
    [InlineData("12")]
    [InlineData("01")]
    [InlineData("1 2")]
    [InlineData("Simple")]
    [InlineData("été")]
    public void Parse_OtherInput_ReturnsNull(string input)
    {
        var mode = ModeScreen.Parse(input);

        Assert.Null(mode);
    }
}
