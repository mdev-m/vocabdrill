namespace VocabDrill;

internal sealed class SmartMenuScreen(MenuServices services, MenuChrome chrome, SmartDatabase database, int successRateForSuccess, int sessionWordsAmount, PracticeLauncher launcher)
    : PagedMenuScreen(services, chrome, Messages.SmartMenuPrompt, launcher)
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
                PracticeVocabulary(vocabulary.Id);
                break;
            case SmartMenuSelection.NewPractice:
                PracticeNew();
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
            successRateForSuccess,
            PracticeTotals(LoadStatistics()),
            [.. Chrome.MenuMessages(), .. errors.Select(error => Messages.SyncFileError(error.Path, error.Message))]);
    }

    private void PracticeNew()
    {
        var rows = new SelectionPoolRows(database.Connection);
        var questions = new NewPracticeQuestions(Services, _menu, successRateForSuccess, sessionWordsAmount);
        if (questions.AskTypes(PracticeTypes.Visible(rows.Load())) is not { } types)
        {
            Redraw(0);
            return;
        }

        var criteria = SelectionCriteria.For(types.SingleType);
        questions.ListCriteria(criteria);
        while (true)
        {
            if (questions.AskSelector(criteria) is not { } select
                || questions.AskWords() is not { } words
                || AskPracticeSetup() is not { } setup)
            {
                Redraw(0);
                return;
            }

            var selected = WithRecordings(types.Select(rows.Load(), words, select));
            if (selected.Count > 0)
            {
                RunPractice(SmartPractice.NewPractice(database, Services.TimeProvider, selected, setup, AskSaveCombined));
                return;
            }

            Terminal.WriteLine(Messages.NoWords);
        }
    }

    private bool AskSaveCombined()
    {
        Terminal.Write(Messages.SaveCombined + " ");
        return InputReader.ReadYesNo(Terminal);
    }

    private void PracticeVocabulary(long vocabularyId)
    {
        var stored = SmartPractice.Content(database, vocabularyId);
        var content = stored with { Items = WithRecordings(stored.Items) };
        if (content.Items.Count == 0)
        {
            Terminal.WriteLine(Messages.NoWords);
            return;
        }

        Practice(setup => SmartPractice.Request(database, Services.TimeProvider, vocabularyId, content, setup));
    }

    private IReadOnlyList<PracticeItem> WithRecordings(IReadOnlyList<PracticeItem> items) =>
        [.. items.Select(item => StoredRecording.Resolve(item, Services.AppFolder))];
}
