namespace VocabDrill;

internal sealed class ExerciseSound(Func<string, bool> fileExists, IAudioPlayer player, Action<string>? speak, SpokenSide spokenSide)
{
    private readonly Func<string, bool> _fileExists = fileExists;
    private readonly IAudioPlayer _player = player;
    private readonly Action<string>? _speak = speak;
    private readonly SpokenSide _spokenSide = spokenSide;

    public Action? For(Exercise exercise)
    {
        if (exercise.Recording.Length > 0 && _fileExists(exercise.Recording))
        {
            return () => _player.Play(exercise.Recording);
        }

        if (_speak is null)
        {
            return null;
        }

        var text = _spokenSide == SpokenSide.Original ? exercise.Original : exercise.Translation;
        return () => _speak(text);
    }
}
