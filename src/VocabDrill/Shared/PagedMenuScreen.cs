namespace VocabDrill;

internal abstract class PagedMenuScreen(MenuServices services, MenuChrome chrome, string prompt, PracticeLauncher launcher)
{
    protected MenuServices Services { get; } = services;

    protected MenuChrome Chrome { get; } = chrome;

    protected ITerminal Terminal => Services.Terminal;

    protected abstract int PageCount { get; }

    private int Page { get; set; }

    internal void Run()
    {
        Redraw(0);
        var showPrompt = true;
        while (true)
        {
            if (showPrompt)
            {
                Terminal.Write(prompt + " ");
            }

            showPrompt = true;
            switch (InputReader.ReadLine(Terminal, menuPrompt: true, play: null))
            {
                case InputLine.Entered entered:
                    Select(entered.Text);
                    break;
                case InputLine.PreviousPage:
                    showPrompt = SwitchPage(Page - 1);
                    break;
                case InputLine.NextPage:
                    showPrompt = SwitchPage(Page + 1);
                    break;
                case InputLine.Refresh:
                    Redraw(0);
                    break;
                default:
                    if (Chrome.Leave())
                    {
                        return;
                    }

                    Redraw(0);
                    break;
            }
        }
    }

    protected abstract void Select(string input);

    protected abstract PracticeLog PracticeLog(IReadOnlyList<StatisticsRecord> records);

    protected IReadOnlyList<StatisticsRecord> LoadStatistics() =>
        StatisticsModule.Load(Services.AppFolder, Services.TimeProvider);

    protected PracticeTotals PracticeTotals(IReadOnlyList<StatisticsRecord> records) =>
        PracticeLog(records).Totals(Services.TimeProvider.LocalToday());

    protected void ShowStatistics()
    {
        var log = PracticeLog(LoadStatistics());
        StatisticsScreenLoop.Run(Terminal, log.PracticeDays(), log.TotalSeconds);
        Redraw(0);
    }

    protected abstract IEnumerable<MenuLine> Draw(int page);

    protected void Practice(Func<PracticeSetup, PracticeRequest> request)
    {
        if (AskPracticeSetup() is not { } setup)
        {
            return;
        }

        launcher.Run(request(setup));
        Redraw(0);
    }

    protected void Redraw(int page)
    {
        Terminal.Write(ThemeModule.ClearScreenAndScrollback);
        Page = page;
        foreach (var line in Draw(page))
        {
            Chrome.WriteMenuLine(line);
        }
    }

    private PracticeSetup? AskPracticeSetup()
    {
        if (AskRepetitions(launcher.DefaultRepetitions) is { } repetitions && AskShuffle() is { } shuffle)
        {
            return new PracticeSetup(repetitions, shuffle);
        }

        Terminal.Write("\n");
        return null;
    }

    private int? AskRepetitions(int defaultRepetitions)
    {
        while (true)
        {
            Terminal.Write(Messages.RepetitionsPrompt(defaultRepetitions) + " ");
            if (InputReader.ReadLine(Terminal, menuPrompt: false, play: null) is not InputLine.Entered entered)
            {
                return null;
            }

            var repetitions = MenuBuilder.ParseRepetitions(entered.Text, defaultRepetitions);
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

    private bool SwitchPage(int page)
    {
        if (!Paging.IsPage(page, PageCount))
        {
            return false;
        }

        Redraw(page);
        return true;
    }
}
