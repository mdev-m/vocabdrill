namespace VocabDrill.Tests;

public sealed class CombinedNamesTests
{
    [Theory]
    [InlineData(new[] { "Fruits", "Rooms", "Days" }, new[] { 10, 5, 3 }, "Fruits and Rooms Combined 1")]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 17, 3 }, "Rooms Combined 1")]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 15, 5 }, "Rooms Combined 1")]
    [InlineData(new[] { "Days", "Fruits", "Rooms" }, new[] { 4, 4, 2 }, "Days and Fruits Combined 1")]
    [InlineData(
        new[] { "Animals", "Colors", "Days", "Family", "Fruits", "Months", "Numbers", "Rooms", "Seasons", "Weather" },
        new[] { 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 },
        "Combined 1")]
    public void Name_SavedExercisesBySource_ReturnsNameOfExamples(string[] names, int[] counts, string expected)
    {
        var name = CombinedNames.Name(Sources(names, counts), []);

        Assert.Equal(expected, name);
    }

    [Fact]
    public void Name_ExistingRoomsCombined1And3_ReturnsRoomsCombined4()
    {
        var name = CombinedNames.Name(Sources(["Rooms", "Fruits"], [17, 3]), ["Rooms Combined 1", "Rooms Combined 3"]);

        Assert.Equal("Rooms Combined 4", name);
    }

    [Theory]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 3, 1 }, "Rooms Combined 1")]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 30, 10 }, "Rooms Combined 1")]
    [InlineData(new[] { "Rooms" }, new[] { 1 }, "Rooms Combined 1")]
    public void Name_LargestShareExactlyOrAbove75Percent_ReturnsOneSource(string[] names, int[] counts, string expected)
    {
        var name = CombinedNames.Name(Sources(names, counts), []);

        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 74, 26 }, "Rooms and Fruits Combined 1")]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 299, 101 }, "Rooms and Fruits Combined 1")]
    [InlineData(new[] { "Rooms", "Fruits" }, new[] { 2, 1 }, "Rooms and Fruits Combined 1")]
    public void Name_LargestShareJustBelow75Percent_ReturnsTwoSources(string[] names, int[] counts, string expected)
    {
        var name = CombinedNames.Name(Sources(names, counts), []);

        Assert.Equal(expected, name);
    }

    [Fact]
    public void Name_LargestShareExactly25Percent_ReturnsTwoSources()
    {
        var name = CombinedNames.Name(Sources(["Rooms", "Days", "Seasons", "Fruits"], [1, 1, 1, 1]), []);

        Assert.Equal("Days and Fruits Combined 1", name);
    }

    [Fact]
    public void Name_LargestShareJustBelow25Percent_ReturnsCombinedOnly()
    {
        var name = CombinedNames.Name(Sources(["Rooms", "Days", "Seasons", "Fruits", "Colors"], [24, 19, 19, 19, 19]), []);

        Assert.Equal("Combined 1", name);
    }

    [Fact]
    public void Name_SmallerShareGivenFirst_OrdersSourcesByShareDescending()
    {
        var name = CombinedNames.Name(Sources(["Apples", "Rooms"], [3, 5]), []);

        Assert.Equal("Rooms and Apples Combined 1", name);
    }

    [Fact]
    public void Name_SecondPlaceTied_TakesTiedSourceFirstByName()
    {
        var name = CombinedNames.Name(Sources(["Fruits", "Rooms", "Days"], [10, 5, 5]), []);

        Assert.Equal("Fruits and Days Combined 1", name);
    }

    [Fact]
    public void Name_EqualSharesDifferingInCase_OrdersByNameIgnoringCase()
    {
        var name = CombinedNames.Name(Sources(["Days", "apples"], [5, 5]), []);

        Assert.Equal("apples and Days Combined 1", name);
    }

    [Fact]
    public void Name_EqualSharesWithNamesEqualIgnoringCase_OrdersByOrdinal()
    {
        var name = CombinedNames.Name(Sources(["rooms", "Rooms"], [5, 5]), []);

        Assert.Equal("Rooms and rooms Combined 1", name);
    }

    [Fact]
    public void Name_ExistingNumbersWithGap_ReturnsOneMoreThanLargest()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["Rooms Combined 3", "Rooms Combined 1"]);

        Assert.Equal("Rooms Combined 4", name);
    }

    [Fact]
    public void Name_ExistingNumberAboveNine_ReturnsOneMoreThanLargestNumerically()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["Rooms Combined 9", "Rooms Combined 10"]);

        Assert.Equal("Rooms Combined 11", name);
    }

    [Fact]
    public void Name_ExistingNameOfTwoSourcesWithSameFirstSource_IsIgnored()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["Rooms and Days Combined 2"]);

        Assert.Equal("Rooms Combined 1", name);
    }

    [Fact]
    public void Name_ExistingCombinedOnlyName_IsIgnoredForOneSourceName()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["Combined 2"]);

        Assert.Equal("Rooms Combined 1", name);
    }

    [Fact]
    public void Name_ExistingOneSourceName_IsIgnoredForCombinedOnlyName()
    {
        var name = CombinedNames.Name(
            Sources(["Rooms", "Days", "Seasons", "Fruits", "Colors"], [1, 1, 1, 1, 1]),
            ["Rooms Combined 5"]);

        Assert.Equal("Combined 1", name);
    }

    [Fact]
    public void Name_ExistingCombinedOnlyName_ReturnsNextCombinedOnlyNumber()
    {
        var name = CombinedNames.Name(
            Sources(["Rooms", "Days", "Seasons", "Fruits", "Colors"], [1, 1, 1, 1, 1]),
            ["Combined 2"]);

        Assert.Equal("Combined 3", name);
    }

    [Fact]
    public void Name_ExistingTwoSourceName_ReturnsNextNumberForSameSources()
    {
        var name = CombinedNames.Name(Sources(["Rooms", "Days"], [2, 1]), ["Rooms and Days Combined 2"]);

        Assert.Equal("Rooms and Days Combined 3", name);
    }

    [Fact]
    public void Name_ExistingTwoSourceNameInOtherOrder_IsIgnored()
    {
        var name = CombinedNames.Name(Sources(["Rooms", "Days"], [2, 1]), ["Days and Rooms Combined 2"]);

        Assert.Equal("Rooms and Days Combined 1", name);
    }

    [Fact]
    public void Name_ExistingNameWithoutNumber_IsIgnored()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["Rooms Combined", "Rooms Combined x"]);

        Assert.Equal("Rooms Combined 1", name);
    }

    [Fact]
    public void Name_ExistingNameDifferingInCase_CountsAsSameName()
    {
        var name = CombinedNames.Name(Sources(["Rooms"], [4]), ["rooms combined 2"]);

        Assert.Equal("Rooms Combined 3", name);
    }

    [Fact]
    public void Name_ExistingNameInDecomposedForm_CountsAsSameName()
    {
        var name = CombinedNames.Name(Sources(["Été"], [4]), ["E\u0301te\u0301 Combined 2"]);

        Assert.Equal("Été Combined 3", name);
    }

    [Fact]
    public void Name_SourceNameWithAccent_KeepsItsSpelling()
    {
        var name = CombinedNames.Name(Sources(["Saisons", "Été"], [2, 1]), []);

        Assert.Equal("Saisons and Été Combined 1", name);
    }

    private static List<CombinedSource> Sources(string[] names, int[] counts) =>
        names.Zip(counts, (name, count) => new CombinedSource(name, count)).ToList();
}
