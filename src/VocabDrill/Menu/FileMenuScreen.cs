namespace VocabDrill;

internal sealed class FileMenuScreen(MenuServices services, MenuChrome chrome, Config config, Action<FilePractice> practice)
    : PagedMenuScreen(services, chrome, Messages.MenuPrompt)
{
    private IReadOnlyList<MenuRow> _rows = [];

    protected override int PageCount => MenuLayout.PageCount(_rows.Count);

    protected override IEnumerable<MenuLine> Draw(int page)
    {
        var statistics = StatisticsModule.Load(Services.AppFolder, Services.TimeProvider);
        var files = MenuBuilder.Scan(Services.AppFolder);
        _rows = MenuBuilder.BuildRows(files, statistics, () => FileIdentity.NewId(Services.Random));
        return MenuLayout.Render(
            _rows,
            page,
            config.FileCompletionsForSuccess,
            StatisticsModule.Totals(statistics, Services.TimeProvider.LocalToday()),
            Chrome.MenuMessages());
    }

    protected override void Select(string input)
    {
        switch (MenuBuilder.Resolve(_rows, input))
        {
            case MenuSelection.Selected selected:
                OpenFile(selected.Row);
                break;
            case MenuSelection.Statistics:
                ShowStatistics();
                break;
            case MenuSelection.SeveralNamed several:
                Terminal.WriteLine(Messages.DuplicateNames(several.Name, several.Numbers));
                break;
            default:
                Terminal.WriteLine(Messages.FileNotFound);
                break;
        }
    }

    private void ShowStatistics()
    {
        var records = StatisticsModule.Load(Services.AppFolder, Services.TimeProvider);
        var days = StatisticsModule.PracticeDays(records);
        var totalSeconds = StatisticsModule.Totals(records, Services.TimeProvider.LocalToday()).TotalSeconds;
        var pageCount = StatisticsScreen.PageCount(days, totalSeconds);
        var page = 0;
        DrawStatistics(days, totalSeconds, page);
        while (InputReader.ReadPageKey(Terminal) is not InputLine.Escaped and var key)
        {
            var target = key is InputLine.NextPage ? page + 1 : page - 1;
            if (Paging.IsPage(target, pageCount))
            {
                page = target;
                DrawStatistics(days, totalSeconds, page);
            }
        }

        Redraw(0);
    }

    private void DrawStatistics(IReadOnlyList<DayPractice> days, long totalSeconds, int page)
    {
        Terminal.Write(ThemeModule.ClearScreen);
        foreach (var line in StatisticsScreen.Render(days, totalSeconds, page))
        {
            Terminal.WriteLine(line);
        }
    }

    private void OpenFile(MenuRow row)
    {
        var result = FileReader.Read(row.File.Path);
        if (result is not ReadResult.Exercises exercises)
        {
            Terminal.WriteLine(Messages.ReadFailure(result));
            return;
        }

        if (AskRepetitions() is not { } repetitions || AskShuffle() is not { } shuffle)
        {
            Terminal.Write("\n");
            return;
        }

        practice(new FilePractice(row, exercises, repetitions, shuffle));
        Redraw(0);
    }

    private int? AskRepetitions()
    {
        while (true)
        {
            Terminal.Write(Messages.RepetitionsPrompt(config.WordRepetitionsAmount) + " ");
            if (InputReader.ReadLine(Terminal, menuPrompt: false, play: null) is not InputLine.Entered entered)
            {
                return null;
            }

            var repetitions = MenuBuilder.ParseRepetitions(entered.Text, config.WordRepetitionsAmount);
            if (repetitions is not null)
            {
                return repetitions;
            }

            Terminal.WriteLine(Messages.InvalidRepetitions);
        }
    }

    private bool? AskShuffle()
    {
        Terminal.Write(Messages.ShufflePrompt + " ");
        return InputReader.ReadYesNoDefaultYes(Terminal);
    }
}
