using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using Microsoft.Data.Sqlite;
using Realms;
using SQLite;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// Opens a Realm, a sqlite-net-pcl database and a Microsoft.Data.Sqlite database, each in its own file, and fills all three with
    /// the same rows. BenchmarkDotNet runs the setup once per benchmark method and parameter, so every method starts on a fresh copy.
    /// SQLite uses <see cref="SqliteProfile.WalFull"/> unless a benchmark opens an extra database with another profile.
    /// </summary>
    public abstract class ComparisonBase
    {
        private readonly List<string> _sqliteFiles = new();

        protected ItemData[] _data = null!;

        protected Realm _realm = null!;

        protected RealmCategory[] _categories = null!;

        protected SQLiteConnection _net = null!;

        protected SqliteConnection _mds = null!;

        [Params(1000, 10_000)]
        public int Rows { get; set; }

        /// <summary>Gets a value indicating whether the setup fills the three databases with <see cref="Rows"/> rows.</summary>
        protected virtual bool SeedOnSetup => true;

        [GlobalSetup]
        public void Setup()
        {
            _data = DataSet.Generate(Rows);

            _realm = Realm.GetInstance(Operations.RealmConfig(BenchmarkEnvironment.NewPath("cmp", "realm")));
            _categories = Operations.EnsureRealmCategories(_realm);

            _net = SqliteSupport.OpenSqliteNet(NewSqlitePath());
            Operations.EnsureSqliteNetCategories(_net);

            _mds = SqliteSupport.OpenMds(NewSqlitePath());
            Operations.EnsureMdsCategories(_mds);

            if (SeedOnSetup)
            {
                Operations.InsertRealm(_realm, _data, _categories);
                Operations.InsertSqliteNet(_net, _data);
                Operations.InsertMds(_mds, _data);
                Checkpoint(_net);
                Checkpoint(_mds);
            }

            OnSetup();
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            OnCleanup();

            var config = _realm.Config;
            _realm.Dispose();
            BenchmarkEnvironment.DeleteRealm(config);

            _net.Dispose();
            _mds.Dispose();
            foreach (var file in _sqliteFiles)
            {
                BenchmarkEnvironment.DeleteSqlite(file);
            }
        }

        protected virtual void OnSetup()
        {
        }

        protected virtual void OnCleanup()
        {
        }

        protected string NewSqlitePath()
        {
            var path = BenchmarkEnvironment.NewPath("cmp", "db");
            _sqliteFiles.Add(path);
            return path;
        }

        /// <summary>Moves everything in the WAL into the main file, so reads start from the steady state an app reaches after auto-checkpointing.</summary>
        protected static void Checkpoint(SQLiteConnection connection) => connection.ExecuteScalar<int>("PRAGMA wal_checkpoint(TRUNCATE)");

        protected static void Checkpoint(SqliteConnection connection) => SqliteSupport.Scalar(connection, "PRAGMA wal_checkpoint(TRUNCATE)");
    }
}
