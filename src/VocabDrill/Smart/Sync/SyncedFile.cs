namespace VocabDrill;

internal sealed record SyncedFile(string Path, string Name, string? Category, bool IsArchived, IdResult Id);
