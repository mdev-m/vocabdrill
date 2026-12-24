namespace VocabDrill;

internal sealed class SmartMenuScreen(MenuServices services, MenuChrome chrome, SmartDatabase database, int successRateForSuccess, int sessionWordsAmount, PracticeLauncher launcher)
    : PagedMenuScreen(services, chrome, Messages.SmartMenuPrompt, launcher)
{
    private readonly SmartMenuRows _rows = new(database.Connection);

    private SmartMenu _menu = new([]);

    private delegate IReadOnlyList<PracticeItem> Selector(IReadOnlyList<SelectionCandidate> pool, int words);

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
        Terminal.WriteLine(string.Empty);
        for (var index = 0; index < Messages.Criteria.Count; index++)
        {
            Terminal.WriteLine(Messages.Criterion(index + 1, Messages.Criteria[index]));
        }

        Terminal.WriteLine(string.Empty);
        while (true)
        {
            if (AskSelector() is not { } select
                || AskWords() is not { } words
                || AskPracticeSetup() is not { } setup)
            {
                Redraw(0);
                return;
            }

            var selected = WithRecordings(select(new SelectionPoolRows(database.Connection).Load(SmartPractice.ExerciseType), words));
            if (selected.Count > 0)
            {
                RunPractice(SmartPractice.NewPractice(database, Services.TimeProvider, selected, setup, AskSaveCombined));
                return;
            }

            Terminal.WriteLine(Messages.NoWords);
        }
    }

    private Selector? AskSelector() => AskCriterion() switch
    {
        null => null,
        SelectionCriterion.ChosenVocabularies => AskChosenVocabularies() is { } vocabularyIds
            ? (pool, words) => ExerciseSelector.SelectFromVocabularies(pool, vocabularyIds, words, Services.Random)
            : null,
        { } criterion => AskCategories() switch
        {
            CategoryChoice.All => (pool, words) => ExerciseSelector.Select(pool, criterion, words, successRateForSuccess, Services.Random),
            CategoryChoice.Chosen chosen => (pool, words) =>
                ExerciseSelector.SelectFromCategories(pool, chosen.CategoryIds, criterion, words, successRateForSuccess, Services.Random),
            _ => null,
        },
    };

    private SelectionCriterion? AskCriterion() =>
        (SelectionCriterion?)Ask<int?>(
            Messages.CriterionPrompt,
            input => MenuInput.ParseNumberOrDefault(input, (int)SelectionCriterion.Recommended, Messages.Criteria.Count),
            Messages.InvalidCriterion);

    private IReadOnlyList<long>? AskChosenVocabularies() =>
        Ask(Messages.VocabulariesPrompt, input => ChosenVocabularies.Parse(input, _menu), Messages.InvalidVocabularies);

    private CategoryChoice? AskCategories() =>
        Ask(Messages.CategoriesPrompt, input => ChosenCategories.Parse(input, _menu), Messages.InvalidCategories);

    private int? AskWords() =>
        Ask<int?>(
            Messages.WordsPrompt(sessionWordsAmount),
            input => MenuInput.ParseNumberOrDefault(input, sessionWordsAmount, ConfigurationModule.MaximumSessionWordsAmount),
            Messages.InvalidWords);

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
