namespace VocabDrill.Tests.Support;

internal static class TestApps
{
    internal static App Create(TemporaryFolder folder, ScriptedTerminal terminal, TimeProvider clock, Random random) =>
        new(folder.Path, terminal, new SayEngine(FakeProcessRunner.Succeeding(AppScreens.Voices), new CurrentSound()), new FakeAudioPlayer(), clock, random, true);
}
