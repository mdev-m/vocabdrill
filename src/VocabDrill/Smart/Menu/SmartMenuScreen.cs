namespace VocabDrill;

internal sealed class SmartMenuScreen(
    string appFolder,
    ITerminal terminal,
    TimeProvider timeProvider,
    Random random,
    SmartDatabase database,
    int successRateForSuccess,
    Func<IReadOnlyList<string>> messages,
    Action<MenuLine> writeMenuLine,
    Func<bool> leave)
{
    private SmartMenu _menu = new([]);
    private int _page;

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    internal void Run()
    {
        Redraw(0);
        var prompt = true;
        while (true)
        {
            if (prompt)
            {
                terminal.Write(Messages.SmartMenuPrompt + " ");
            }

            prompt = true;
            switch (InputReader.ReadLine(terminal, menuPrompt: true, play: null))
            {
                case InputLine.Entered entered:
                    SelectVocabulary(entered.Text);
                    break;
                case InputLine.PreviousPage:
                    prompt = SwitchPage(_page - 1);
                    break;
                case InputLine.NextPage:
                    prompt = SwitchPage(_page + 1);
                    break;
                case InputLine.Refresh:
                    Redraw(0);
                    break;
                default:
                    if (leave())
                    {
                        return;
                    }

                    Redraw(0);
                    break;
            }
        }
    }

    private void SelectVocabulary(string input)
    {
        switch (SmartMenuInput.Resolve(_menu, input))
        {
            case SmartMenuSelection.Message message:
                terminal.Write(message.Text + "\n");
                break;
        }
    }

    private bool SwitchPage(int page)
    {
        if (page < 0 || page >= SmartMenuLayout.PageCount(_menu))
        {
            return false;
        }

        Redraw(page);
        return true;
    }

    private void Redraw(int page)
    {
        terminal.Write(ThemeModule.ClearScreenAndScrollback);
        var errors = ContentSync.Run(database, appFolder, () => FileIdentity.NewId(random));
        _menu = SmartMenuBuilder.Build(database);
        _page = page;
        var totals = SmartStatistics.Totals(database, StatisticsModule.Load(appFolder, timeProvider), Today);
        var lines = SmartMenuLayout.Render(
            _menu,
            page,
            successRateForSuccess,
            totals,
            [.. messages(), .. errors.Select(error => Messages.SyncFileError(error.Path, error.Message))]);
        foreach (var line in lines)
        {
            writeMenuLine(line);
        }
    }
}
