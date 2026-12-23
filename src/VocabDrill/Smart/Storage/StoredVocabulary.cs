namespace VocabDrill;

internal sealed record StoredVocabulary(long Id, string Path, FileStamp Stamp, bool ReadFailed);
