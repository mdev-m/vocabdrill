namespace VocabDrill;

internal static class StatisticsScreenLoop
{
    internal static void Run(ITerminal terminal, IReadOnlyList<DayPractice> days, long totalSeconds)
    {
        var pageCount = StatisticsScreen.PageCount(days, totalSeconds);
        var page = 0;
        Draw(terminal, days, totalSeconds, page);
        while (InputReader.ReadPageKey(terminal) is not InputLine.Escaped and var key)
        {
            var target = key is InputLine.NextPage ? page + 1 : page - 1;
            if (Paging.IsPage(target, pageCount))
            {
                page = target;
                Draw(terminal, days, totalSeconds, page);
            }
        }
    }

    private static void Draw(ITerminal terminal, IReadOnlyList<DayPractice> days, long totalSeconds, int page)
    {
        terminal.Write(ThemeModule.ClearScreen);
        foreach (var line in StatisticsScreen.Render(days, totalSeconds, page))
        {
            terminal.WriteLine(line);
        }
    }
}
