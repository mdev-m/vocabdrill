namespace VocabDrill;

internal sealed class PracticeRunner(ITerminal terminal, IAudioPlayer audio, TimeProvider timeProvider, Random random, Config config, PracticeColors colors, Action<string>? speak)
{
    private PracticeModule? _practice;

    internal void Run(PracticeRequest request)
    {
        Action? Sound(Exercise exercise) => new ExerciseSound(File.Exists, audio, speak, request.SpokenSide(exercise)).For(exercise);
        var options = new PracticeOptions(config.AutoPlay, config.PlayAtStart, config.DisplayVocabularyOnStart, config.AutoTips, request.Setup.Shuffle);
        var practice = new PracticeModule(terminal, request.Exercises, request.Notes, request.Setup.Repetitions, random, timeProvider, colors, Sound, options, request.Callbacks);
        Volatile.Write(ref _practice, practice);
        practice.Run();
        Volatile.Write(ref _practice, null);
    }

    internal void Interrupt() => Volatile.Read(ref _practice)?.Interrupt();
}
