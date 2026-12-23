namespace VocabDrill;

internal static class SmartMenuLayout
{
    internal static int PageCount(SmartMenu menu) => throw new NotImplementedException();

    internal static IReadOnlyList<MenuLine> Render(
        SmartMenu menu,
        int page,
        int successRateForSuccess,
        PracticeTotals totals,
        IReadOnlyList<string> messages) =>
        throw new NotImplementedException();

    internal static string HeaderLine() => throw new NotImplementedException();

    internal static string RowLine(SmartMenuEntry.Vocabulary row) => throw new NotImplementedException();
}
