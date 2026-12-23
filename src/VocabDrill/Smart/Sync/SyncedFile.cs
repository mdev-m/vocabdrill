namespace VocabDrill;

internal sealed record SyncedFile(string Path, string FullPath, string Name, string? Category, bool IsArchived, IdResult Id);
