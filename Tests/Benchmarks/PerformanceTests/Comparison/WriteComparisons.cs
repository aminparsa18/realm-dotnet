using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using SQLite;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// Insert <see cref="ComparisonBase.Rows"/> rows into empty tables in one transaction. The time includes creating the
    /// objects (a Realm object or a sqlite-net POCO per row; Microsoft.Data.Sqlite binds the values directly).
    /// </summary>
    [InvocationCount(1)]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class BulkInsertComparison : ComparisonBase
    {
        protected override bool SeedOnSetup => false;

        [IterationSetup(Target = nameof(PluginMauiRealm))]
        public void ClearRealm() => _realm.Write(() => _realm.RemoveAll<RealmItem>());

        [IterationSetup(Target = nameof(SqliteNetPcl))]
        public void ClearSqliteNet() => _net.Execute("DELETE FROM Item");

        [IterationSetup(Target = nameof(MicrosoftDataSqlite))]
        public void ClearMds() => SqliteSupport.Execute(_mds, "DELETE FROM Item");

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm")]
        public void PluginMauiRealm() => Operations.InsertRealm(_realm, _data, _categories);

        [Benchmark(Description = "sqlite-net-pcl")]
        public void SqliteNetPcl() => Operations.InsertSqliteNet(_net, _data);

        [Benchmark(Description = "Microsoft.Data.Sqlite")]
        public void MicrosoftDataSqlite() => Operations.InsertMds(_mds, _data);
    }

    /// <summary>
    /// Insert one row and commit. Every commit has to reach the disk, so this measures flash sync
    /// latency more than anything else. SQLite is run with four settings to show how much that depends on the journal mode and on
    /// whether the flush really reaches the flash (on Apple platforms plain fsync does not, F_FULLFSYNC does, and Realm uses F_FULLFSYNC).
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class SingleInsertComparison : ComparisonBase
    {
        private const int FirstNewId = 1_000_000;

        private SQLiteConnection _netDeleteJournal = null!;
        private SQLiteConnection _netWalNormal = null!;
        private SQLiteConnection _netPlainFsync = null!;
        private int _counter;

        protected override void OnSetup()
        {
            _netDeleteJournal = SqliteSupport.OpenSqliteNet(NewSqlitePath(), SqliteProfile.DeleteFull);
            Operations.EnsureSqliteNetCategories(_netDeleteJournal);
            Operations.InsertSqliteNet(_netDeleteJournal, _data);

            _netWalNormal = SqliteSupport.OpenSqliteNet(NewSqlitePath(), SqliteProfile.WalNormal);
            Operations.EnsureSqliteNetCategories(_netWalNormal);
            Operations.InsertSqliteNet(_netWalNormal, _data);

            _netPlainFsync = SqliteSupport.OpenSqliteNet(NewSqlitePath(), SqliteProfile.WalFullPlainFsync);
            Operations.EnsureSqliteNetCategories(_netPlainFsync);
            Operations.InsertSqliteNet(_netPlainFsync, _data);
        }

        protected override void OnCleanup()
        {
            _netDeleteJournal.Dispose();
            _netWalNormal.Dispose();
            _netPlainFsync.Dispose();
        }

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm")]
        public void PluginMauiRealm()
        {
            var item = Next();
            _realm.Write(() => _realm.Add(Operations.NewRealmItem(item, _categories)));
        }

        [Benchmark(Description = "sqlite-net-pcl (WAL, synchronous=FULL, fullfsync on Apple)")]
        public void SqliteNetPcl() => _net.Insert(Operations.NewSqliteItem(Next()));

        [Benchmark(Description = "Microsoft.Data.Sqlite (WAL, synchronous=FULL, fullfsync on Apple)")]
        public void MicrosoftDataSqlite() => Operations.InsertOneMds(_mds, Next());

        [Benchmark(Description = "sqlite-net-pcl (WAL, synchronous=FULL, plain fsync: SQLite's default on Apple, not flushed to flash)")]
        public void SqliteNetPcl_PlainFsync() => _netPlainFsync.Insert(Operations.NewSqliteItem(Next()));

        [Benchmark(Description = "sqlite-net-pcl (default: DELETE journal, synchronous=FULL)")]
        public void SqliteNetPcl_DeleteJournal() => _netDeleteJournal.Insert(Operations.NewSqliteItem(Next()));

        [Benchmark(Description = "sqlite-net-pcl (WAL, synchronous=NORMAL, less durable)")]
        public void SqliteNetPcl_WalNormal() => _netWalNormal.Insert(Operations.NewSqliteItem(Next()));

        private ItemData Next()
        {
            var index = _counter++;
            return _data[index % _data.Length] with { Id = FirstNewId + index };
        }
    }

    /// <summary>
    /// Change one field of one row and commit. "By key" starts from the primary key (Realm needs a Find first, SQL does not);
    /// "held object" starts from an object the app already has (Realm sets the property; sqlite-net-pcl <c>Update</c> rewrites all columns).
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
    public class UpdateComparison : ComparisonBase
    {
        private const int IdPoolSize = 1024;

        private int[] _ids = null!;
        private int _counter;
        private RealmItem _heldRealm = null!;
        private SqliteItem _heldNet = null!;

        protected override void OnSetup()
        {
            _ids = Operations.RandomIds(Rows, IdPoolSize);
            _heldRealm = _realm.Find<RealmItem>(Rows / 2)!;
            _heldNet = _net.Get<SqliteItem>(Rows / 2);
        }

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Find + set property")]
        [BenchmarkCategory("By key")]
        public void PluginMauiRealm_ByKey()
        {
            var value = ++_counter;
            var item = _realm.Find<RealmItem>(_ids[_counter % IdPoolSize])!;
            _realm.Write(() => item.Priority = value);
        }

        [Benchmark(Description = "sqlite-net-pcl: UPDATE ... SET Priority")]
        [BenchmarkCategory("By key")]
        public void SqliteNetPcl_ByKey() => _net.Execute("UPDATE Item SET Priority = ? WHERE Id = ?", ++_counter, _ids[_counter % IdPoolSize]);

        [Benchmark(Description = "Microsoft.Data.Sqlite: UPDATE ... SET Priority")]
        [BenchmarkCategory("By key")]
        public void MicrosoftDataSqlite_ByKey() => Operations.ExecuteMds(_mds, "UPDATE Item SET Priority = $p WHERE Id = $id", ("$p", ++_counter), ("$id", _ids[_counter % IdPoolSize]));

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: set property of held object")]
        [BenchmarkCategory("Held object")]
        public void PluginMauiRealm_Held()
        {
            var value = ++_counter;
            _realm.Write(() => _heldRealm.Priority = value);
        }

        [Benchmark(Description = "sqlite-net-pcl: Update(object), all columns")]
        [BenchmarkCategory("Held object")]
        public void SqliteNetPcl_Held()
        {
            _heldNet.Priority = ++_counter;
            _net.Update(_heldNet);
        }
    }

    /// <summary>Delete one row by primary key and commit. The row is inserted before each measurement, outside the timed region.</summary>
    [InvocationCount(1)]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class DeleteOneComparison : ComparisonBase
    {
        private ItemData _extra;

        protected override void OnSetup()
        {
            _extra = _data[0] with { Id = Rows + 1 };
        }

        [IterationSetup(Target = nameof(PluginMauiRealm))]
        public void AddRealm() => _realm.Write(() => _realm.Add(Operations.NewRealmItem(_extra, _categories)));

        [IterationSetup(Target = nameof(SqliteNetPcl))]
        public void AddSqliteNet() => _net.Insert(Operations.NewSqliteItem(_extra));

        [IterationSetup(Target = nameof(MicrosoftDataSqlite))]
        public void AddMds() => Operations.InsertOneMds(_mds, _extra);

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Find + Remove")]
        public void PluginMauiRealm()
        {
            var item = _realm.Find<RealmItem>(_extra.Id)!;
            _realm.Write(() => _realm.Remove(item));
        }

        [Benchmark(Description = "sqlite-net-pcl: Delete by key")]
        public void SqliteNetPcl() => _net.Delete<SqliteItem>(_extra.Id);

        [Benchmark(Description = "Microsoft.Data.Sqlite: DELETE by key")]
        public void MicrosoftDataSqlite() => Operations.ExecuteMds(_mds, "DELETE FROM Item WHERE Id = $id", ("$id", _extra.Id));
    }

    /// <summary>
    /// Delete every row with <c>Priority == 5</c> (about 10% of the rows) in one transaction. The deleted rows are inserted
    /// again before each measurement, outside the timed region.
    /// </summary>
    [InvocationCount(1)]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class DeleteManyComparison : ComparisonBase
    {
        private const int PriorityToDelete = 5;

        private ItemData[] _deleted = null!;

        protected override void OnSetup()
        {
            _deleted = _data.Where(d => d.Priority == PriorityToDelete).ToArray();
        }

        [IterationSetup(Target = nameof(PluginMauiRealm))]
        public void RestoreRealm()
        {
            if (_realm.All<RealmItem>().Count() < Rows)
            {
                Operations.InsertRealm(_realm, _deleted, _categories);
            }
        }

        [IterationSetup(Target = nameof(SqliteNetPcl))]
        public void RestoreSqliteNet()
        {
            if (_net.Table<SqliteItem>().Count() < Rows)
            {
                Operations.InsertSqliteNet(_net, _deleted);
            }
        }

        [IterationSetup(Target = nameof(MicrosoftDataSqlite))]
        public void RestoreMds()
        {
            if (Operations.ScalarMds(_mds, "SELECT COUNT(*) FROM Item") < Rows)
            {
                Operations.InsertMds(_mds, _deleted);
            }
        }

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: RemoveRange(query)")]
        public void PluginMauiRealm() => _realm.Write(() => _realm.RemoveRange(_realm.All<RealmItem>().Where(i => i.Priority == PriorityToDelete)));

        [Benchmark(Description = "sqlite-net-pcl: DELETE ... WHERE")]
        public void SqliteNetPcl() => _net.Execute("DELETE FROM Item WHERE Priority = ?", PriorityToDelete);

        [Benchmark(Description = "Microsoft.Data.Sqlite: DELETE ... WHERE")]
        public void MicrosoftDataSqlite() => Operations.ExecuteMds(_mds, "DELETE FROM Item WHERE Priority = $p", ("$p", PriorityToDelete));
    }
}
