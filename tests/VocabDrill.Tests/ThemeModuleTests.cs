namespace VocabDrill.Tests;

public sealed class ThemeModuleTests
{
    [Theory]
    [InlineData("truecolor")]
    [InlineData("24bit")]
    public void IsTrueColor_SpecValue_ReturnsTrue(string colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm);

        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("TrueColor")]
    [InlineData("256color")]
    [InlineData(" truecolor")]
    public void IsTrueColor_OtherValue_ReturnsFalse(string? colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm);

        Assert.False(result);
    }

    [Theory]
    [InlineData("#000000", 16)]
    [InlineData("#FFFFFF", 231)]
    [InlineData("#FF0000", 196)]
    [InlineData("#5F87AF", 67)]
    public void Nearest256_ExactCubeColor_ReturnsCubeIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#080808", 232)]
    [InlineData("#EEEEEE", 255)]
    [InlineData("#808080", 244)]
    public void Nearest256_ExactGray_ReturnsGrayIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#5f87af", 67)]
    [InlineData("#ebdbb2", 187)]
    [InlineData("#1e1e1e", 234)]
    public void Nearest256_LowerCaseHex_ReturnsSameIndexAsUpperCase(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#040404", 16)]
    [InlineData("#0D0D0D", 232)]
    [InlineData("#EBDBB2", 187)]
    public void Nearest256_TieBetweenEntries_ReturnsLowestIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#1E1E1E", 234)]
    [InlineData("#FFFFFF", 231)]
    [InlineData("#4EC94E", 77)]
    [InlineData("#F14C4C", 203)]
    [InlineData("#107C10", 28)]
    [InlineData("#C50F1F", 160)]
    [InlineData("#012456", 17)]
    [InlineData("#3BD16F", 77)]
    [InlineData("#FF6B6B", 203)]
    [InlineData("#002B36", 234)]
    [InlineData("#93A1A1", 247)]
    [InlineData("#859900", 100)]
    [InlineData("#DC322F", 166)]
    [InlineData("#2E3440", 237)]
    [InlineData("#ECEFF4", 255)]
    [InlineData("#A3BE8C", 144)]
    [InlineData("#BF616A", 131)]
    [InlineData("#282828", 235)]
    [InlineData("#B8BB26", 142)]
    [InlineData("#FB4934", 203)]
    [InlineData("#282A36", 236)]
    [InlineData("#F8F8F2", 255)]
    [InlineData("#50FA7B", 84)]
    [InlineData("#FF5555", 203)]
    [InlineData("#272822", 235)]
    [InlineData("#A6E22E", 148)]
    [InlineData("#F92672", 197)]
    public void Nearest256_BuiltInThemeColor_ReturnsNearestIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#F14C4C", "\u001b[38;2;241;76;76m")]
    [InlineData("#f14c4c", "\u001b[38;2;241;76;76m")]
    [InlineData("#000000", "\u001b[38;2;0;0;0m")]
    public void Foreground_TrueColor_ReturnsRgbSequence(string color, string expected)
    {
        var result = ThemeModule.Foreground(color, trueColor: true);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#1E1E1E", "\u001b[48;2;30;30;30m")]
    [InlineData("#1e1e1e", "\u001b[48;2;30;30;30m")]
    [InlineData("#012456", "\u001b[48;2;1;36;86m")]
    public void Background_TrueColor_ReturnsRgbSequence(string color, string expected)
    {
        var result = ThemeModule.Background(color, trueColor: true);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FFFFFF", "\u001b[38;5;231m")]
    [InlineData("#F14C4C", "\u001b[38;5;203m")]
    [InlineData("#ebdbb2", "\u001b[38;5;187m")]
    public void Foreground_256Colors_ReturnsPaletteSequence(string color, string expected)
    {
        var result = ThemeModule.Foreground(color, trueColor: false);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FFFFFF", "\u001b[48;5;231m")]
    [InlineData("#1E1E1E", "\u001b[48;5;234m")]
    [InlineData("#012456", "\u001b[48;5;17m")]
    public void Background_256Colors_ReturnsPaletteSequence(string color, string expected)
    {
        var result = ThemeModule.Background(color, trueColor: false);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Reset_ReturnsResetSequence()
    {
        var result = ThemeModule.Reset;

        Assert.Equal("\u001b[0m", result);
    }
}
