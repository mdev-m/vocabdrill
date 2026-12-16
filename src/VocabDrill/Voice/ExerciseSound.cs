namespace VocabDrill;

internal sealed class ExerciseSound(Func<string, bool> fileExists, IAudioPlayer player, Action<string>? speak, SpokenSide spokenSide)
{
    public Action? For(Exercise exercise)
    {
        if (exercise.Recording.Length > 0 && fileExists(exercise.Recording))
        {
            return () => player.Play(exercise.Recording);
        }

        if (speak is null)
        {
            return null;
        }

        var text = spokenSide == SpokenSide.Original ? exercise.Original : exercise.Translation;
        return () => speak(text);
    }
}
