using System;
using Microsoft.Data.Sqlite;
using SQLite;

namespace PerformanceTests.Comparison
{
    /// <summary>The journal and sync settings a SQLite database is opened with. They are always set explicitly and read back.</summary>
    public enum SqliteProfile
    {
        /// <summary>
        /// WAL journal, synchronous=FULL, and on Apple platforms fullfsync=ON: every commit is flushed to the flash. The closest match to
        /// Realm's durability (Realm calls F_FULLFSYNC on Apple), and the profile used unless a benchmark says otherwise.
        /// </summary>
        WalFull,

        /// <summary>
        /// WAL journal, synchronous=FULL, but SQLite's default plain fsync(). On Apple platforms fsync() can return before the data
        /// reaches the flash, so commits are much cheaper and less durable than <see cref="WalFull"/>. Same as WalFull elsewhere.
        /// </summary>
        WalFullPlainFsync,

        /// <summary>WAL journal, synchronous=NORMAL: commits are not flushed individually, a power loss can lose the last commits (not corrupt the file).</summary>
        WalNormal,

        /// <summary>Rollback journal (DELETE), synchronous=FULL: what you get from sqlite-net-pcl without any configuration.</summary>
        DeleteFull,
    }

    /// <summary>Opens SQLite databases through sqlite-net-pcl and Microsoft.Data.Sqlite on the same native SQLite (SQLitePCLRaw.bundle_green).</summary>
    public static class SqliteSupport
    {
        public const string CreateTables = """
            CREATE TABLE IF NOT EXISTS "Category" ("Id" INTEGER NOT NULL PRIMARY KEY, "Name" TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS "Item" (
                "Id" INTEGER NOT NULL PRIMARY KEY,
                "Title" TEXT NOT NULL,
                "Body" TEXT NOT NULL,
                "Priority" INTEGER NOT NULL,
                "IsDone" INTEGER NOT NULL,
                "CreatedAt" INTEGER NOT NULL,
                "CategoryId" INTEGER NOT NULL REFERENCES "Category" ("Id"));
            """;

        static SqliteSupport()
        {
            SQLitePCL.Batteries_V2.Init();
        }

        public static string Describe(SqliteProfile profile) => profile switch
        {
            SqliteProfile.WalFull => "journal_mode=WAL, synchronous=FULL, fullfsync=ON on Apple",
            SqliteProfile.WalFullPlainFsync => "journal_mode=WAL, synchronous=FULL, plain fsync",
            SqliteProfile.WalNormal => "journal_mode=WAL, synchronous=NORMAL",
            _ => "journal_mode=DELETE, synchronous=FULL",
        };

        /// <summary>Opens a sqlite-net-pcl connection with default flags (create, read/write, full mutex) and the given profile.</summary>
        public static SQLiteConnection OpenSqliteNet(string path, SqliteProfile profile = SqliteProfile.WalFull)
        {
            var connection = new SQLiteConnection(path);
            var (journal, sync) = Pragmas(profile);

            var actualJournal = connection.ExecuteScalar<string>($"PRAGMA journal_mode={journal}");
            connection.Execute($"PRAGMA synchronous={sync}");
            var fullFsync = UsesFullFsync(profile);
            connection.Execute($"PRAGMA fullfsync={(fullFsync ? 1 : 0)}");
            connection.Execute($"PRAGMA checkpoint_fullfsync={(fullFsync ? 1 : 0)}");
            var actualSync = connection.ExecuteScalar<int>("PRAGMA synchronous");
            Verify(profile, actualJournal, actualSync, connection.ExecuteScalar<int>("PRAGMA fullfsync"));

            foreach (var statement in CreateTables.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                connection.Execute(statement);
            }

            return connection;
        }

        /// <summary>Opens a Microsoft.Data.Sqlite connection (pooling off, so Close really closes the file) with the given profile.</summary>
        public static SqliteConnection OpenMds(string path, SqliteProfile profile = SqliteProfile.WalFull, bool createTables = true)
        {
            var connection = new SqliteConnection($"Data Source={path};Pooling=False");
            connection.Open();
            var (journal, sync) = Pragmas(profile);

            var actualJournal = Scalar(connection, $"PRAGMA journal_mode={journal}");
            Execute(connection, $"PRAGMA synchronous={sync}");
            var fullFsync = UsesFullFsync(profile);
            Execute(connection, $"PRAGMA fullfsync={(fullFsync ? 1 : 0)}");
            Execute(connection, $"PRAGMA checkpoint_fullfsync={(fullFsync ? 1 : 0)}");
            var actualSync = Convert.ToInt32(Scalar(connection, "PRAGMA synchronous"));
            Verify(profile, actualJournal?.ToString(), actualSync, Convert.ToInt32(Scalar(connection, "PRAGMA fullfsync")));

            if (createTables)
            {
                Execute(connection, CreateTables);
            }

            return connection;
        }

        public static void Execute(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        public static object? Scalar(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }

        private static (string Journal, string Sync) Pragmas(SqliteProfile profile) => profile switch
        {
            SqliteProfile.WalFull => ("WAL", "FULL"),
            SqliteProfile.WalNormal => ("WAL", "NORMAL"),
            SqliteProfile.DeleteFull => ("DELETE", "FULL"),
            _ => ("WAL", "FULL"),
        };

        /// <summary>Only the profiles that promise full durability flush with F_FULLFSYNC, and only Apple platforms have such a thing.</summary>
        private static bool UsesFullFsync(SqliteProfile profile)
            => profile is SqliteProfile.WalFull or SqliteProfile.DeleteFull && (OperatingSystem.IsIOS() || OperatingSystem.IsMacOS() || OperatingSystem.IsMacCatalyst());

        /// <summary>Returns the version of the SQLite library that is loaded.</summary>
        public static string Version()
        {
            using var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            return Scalar(connection, "SELECT sqlite_version()")?.ToString() ?? "unknown";
        }

        private static void Verify(SqliteProfile profile, string? journal, int sync, int fullFsync)
        {
            var (expectedJournal, expectedSync) = Pragmas(profile);
            var expectedSyncValue = expectedSync == "FULL" ? 2 : 1;
            if (!string.Equals(journal, expectedJournal, StringComparison.OrdinalIgnoreCase) || sync != expectedSyncValue || (fullFsync == 1) != UsesFullFsync(profile))
            {
                throw new InvalidOperationException($"SQLite did not apply the profile {profile}: journal_mode={journal}, synchronous={sync}, fullfsync={fullFsync}.");
            }
        }
    }
}
