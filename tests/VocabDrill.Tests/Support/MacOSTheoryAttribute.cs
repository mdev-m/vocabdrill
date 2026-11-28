namespace VocabDrill.Tests.Support;

internal sealed class MacOSTheoryAttribute : TheoryAttribute
{
    public MacOSTheoryAttribute()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip = "Setting a file creation time is supported only on macOS.";
        }
    }
}
