namespace VocabDrill;

internal sealed class FileMenuScreen(MenuServices services, MenuChrome chrome, Config config, Action<FilePractice> practice)
    : PagedMenuScreen(services, chrome, Messages.MenuPrompt)
{
    private IReadOnlyList<MenuRow> _rows = [];

    protected override int PageCount => MenuLayout.PageCount(_rows.Count);

    protected override IEnumerable<MenuLine> Draw(int page)
    {
        var statistics = LoadStatistics();
        var files = MenuBuilder.Scan(Services.AppFolder);
        _rows = MenuBuilder.BuildRows(files, statistics, () => FileIdentity.NewId(Services.Random));
        return MenuLayout.Render(
            _rows,
            page,
            config.FileCompletionsForSuccess,
            PracticeTotals(statistics),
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

    protected override PracticeLog PracticeLog(IReadOnlyList<StatisticsRecord> records) =>
        StatisticsModule.Log(records);

    private void OpenFile(MenuRow row)
    {
        var result = FileReader.Read(row.File.Path);
        if (result is not ReadResult.Exercises exercises)
        {
            Terminal.WriteLine(Messages.ReadFailure(result));
            return;
        }

        if (AskPracticeSetup(config.WordRepetitionsAmount) is not { } setup)
        {
            return;
        }

        practice(new FilePractice(row, exercises, setup));
        Redraw(0);
    }
}
