namespace VocabDrill.Tests.Support;

internal sealed class MacOSFactAttribute : FactAttribute
{
    public MacOSFactAttribute()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip = "Setting a file creation time is supported only on macOS.";
        }
    }
}
