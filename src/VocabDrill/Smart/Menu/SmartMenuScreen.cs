namespace VocabDrill;

internal sealed class SmartMenuScreen(MenuServices services, MenuChrome chrome, SmartDatabase database, int successRateForSuccess)
    : PagedMenuScreen(services, chrome, Messages.SmartMenuPrompt)
{
    private readonly SmartMenuRows _rows = new(database.Connection);

    private SmartMenu _menu = new([]);

    protected override int PageCount => SmartMenuLayout.PageCount(_menu);

    protected override void Select(string input)
    {
        switch (SmartMenuInput.Resolve(_menu, input))
        {
            case SmartMenuSelection.ToggleCategory toggle:
                _rows.ToggleCollapsed(toggle.CategoryId);
                Redraw(0);
                break;
            case SmartMenuSelection.ArchiveCombined archive:
                _rows.Archive(archive.VocabularyId);
                Redraw(0);
                break;
            case SmartMenuSelection.Statistics:
                ShowStatistics();
                break;
            case SmartMenuSelection.Message message:
                Terminal.WriteLine(message.Text);
                break;
        }
    }

    private void ShowStatistics()
    {
        var records = StatisticsModule.Load(Services.AppFolder, Services.TimeProvider);
        StatisticsScreenLoop.Run(
            Terminal,
            SmartStatistics.PracticeDays(database, records),
            SmartStatistics.Totals(database, records, Services.TimeProvider.LocalToday()).TotalSeconds);
        Redraw(0);
    }

    protected override IEnumerable<MenuLine> Draw(int page)
    {
        var errors = ContentSync.Run(database, Services.AppFolder, () => FileIdentity.NewId(Services.Random));
        _menu = SmartMenuBuilder.Build(database);
        var totals = SmartStatistics.Totals(
            database,
            StatisticsModule.Load(Services.AppFolder, Services.TimeProvider),
            Services.TimeProvider.LocalToday());
        return SmartMenuLayout.Render(
            _menu,
            page,
            successRateForSuccess,
            totals,
            [.. Chrome.MenuMessages(), .. errors.Select(error => Messages.SyncFileError(error.Path, error.Message))]);
    }
}
