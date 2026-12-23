using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class DatabaseSchema
{
    private const string InitialSchema = """
        CREATE TABLE Category (
            Id INTEGER PRIMARY KEY,
            Name TEXT NOT NULL,
            IsCombined INTEGER NOT NULL,
            IsCollapsed INTEGER NOT NULL
        );
        CREATE TABLE Vocabulary (
            Id INTEGER PRIMARY KEY,
            FileId TEXT NOT NULL,
            Name TEXT NOT NULL,
            CategoryId INTEGER REFERENCES Category (Id),
            Notes TEXT NOT NULL,
            IsCombined INTEGER NOT NULL,
            IsArchived INTEGER NOT NULL,
            IsMissing INTEGER NOT NULL,
            Path TEXT NOT NULL,
            Size INTEGER NOT NULL,
            Modified INTEGER NOT NULL,
            ReadFailed INTEGER NOT NULL
        );
        CREATE UNIQUE INDEX VocabularyFileId ON Vocabulary (FileId) WHERE FileId <> '';
        CREATE TABLE Exercise (
            Id INTEGER PRIMARY KEY,
            VocabularyId INTEGER NOT NULL REFERENCES Vocabulary (Id),
            Position INTEGER NOT NULL,
            Original TEXT NOT NULL,
            Translation TEXT NOT NULL,
            Tip TEXT NOT NULL,
            Recording TEXT NOT NULL,
            SpokenSide TEXT NOT NULL,
            ExerciseType TEXT NOT NULL,
            Metadata TEXT NOT NULL,
            IsRemoved INTEGER NOT NULL
        );
        CREATE INDEX ExerciseVocabularyId ON Exercise (VocabularyId);
        CREATE TABLE CombinedExercise (
            VocabularyId INTEGER NOT NULL REFERENCES Vocabulary (Id),
            ExerciseId INTEGER NOT NULL REFERENCES Exercise (Id),
            Position INTEGER NOT NULL,
            PRIMARY KEY (VocabularyId, Position)
        );
        CREATE TABLE ExerciseDay (
            ExerciseId INTEGER NOT NULL REFERENCES Exercise (Id),
            Date TEXT NOT NULL,
            Correct INTEGER NOT NULL,
            Wrong INTEGER NOT NULL,
            PRIMARY KEY (ExerciseId, Date)
        );
        CREATE TABLE Session (
            Id INTEGER PRIMARY KEY,
            SavedAt TEXT NOT NULL,
            PracticeSeconds INTEGER NOT NULL,
            ExerciseType TEXT NOT NULL,
            VocabularyId INTEGER REFERENCES Vocabulary (Id)
        );
        """;

    internal static IReadOnlyList<string> Migrations { get; } = [InitialSchema];

    internal static MigrationResult Migrate(SqliteConnection connection, IReadOnlyList<string> migrations)
    {
        var version = UserVersion(connection);
        if (version < 0)
        {
            return MigrationResult.Failed;
        }

        if (version > migrations.Count)
        {
            return MigrationResult.NewerSchema;
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            for (var index = version; index < migrations.Count; index++)
            {
                Execute(connection, transaction, migrations[index]);
                Execute(connection, transaction, $"PRAGMA user_version = {(index + 1).ToString(CultureInfo.InvariantCulture)}");
            }

            transaction.Commit();
            return MigrationResult.Migrated;
        }
        catch (SqliteException)
        {
            transaction.Rollback();
            return MigrationResult.Failed;
        }
    }

    private static int UserVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
