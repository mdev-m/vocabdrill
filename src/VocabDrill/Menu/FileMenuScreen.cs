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
        StatisticsScreenLoop.Run(
            Terminal,
            StatisticsModule.PracticeDays(records),
            StatisticsModule.Totals(records, Services.TimeProvider.LocalToday()).TotalSeconds);
        Redraw(0);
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
