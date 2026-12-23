namespace VocabDrill;

internal sealed class SmartMenuScreen(MenuServices services, MenuChrome chrome, SmartDatabase database, Config config, Action<PracticeRequest> practice)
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
            case SmartMenuSelection.Vocabulary vocabulary:
                Practice(vocabulary.Id);
                break;
            case SmartMenuSelection.Statistics:
                ShowStatistics();
                break;
            case SmartMenuSelection.Message message:
                Terminal.WriteLine(message.Text);
                break;
        }
    }

    protected override PracticeLog PracticeLog(IReadOnlyList<StatisticsRecord> records) =>
        SmartStatistics.Log(database, records);

    protected override IEnumerable<MenuLine> Draw(int page)
    {
        var errors = ContentSync.Run(database, Services.AppFolder, () => FileIdentity.NewId(Services.Random));
        _menu = SmartMenuBuilder.Build(database);
        return SmartMenuLayout.Render(
            _menu,
            page,
            config.SuccessRateForSuccess,
            PracticeTotals(LoadStatistics()),
            [.. Chrome.MenuMessages(), .. errors.Select(error => Messages.SyncFileError(error.Path, error.Message))]);
    }

    private void Practice(long vocabularyId)
    {
        var content = SmartPractice.Content(database, vocabularyId);
        if (content.Items.Count == 0)
        {
            Terminal.WriteLine(Messages.NoWords);
            return;
        }

        if (AskPracticeSetup(config.WordRepetitionsAmount) is not { } setup)
        {
            return;
        }

        practice(SmartPractice.Request(database, Services.TimeProvider, vocabularyId, content, setup));
        Redraw(0);
    }
}
