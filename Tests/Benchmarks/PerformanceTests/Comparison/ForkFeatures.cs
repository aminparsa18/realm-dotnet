using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Realms;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// LINQ <c>Sum</c>, <c>Average</c>, <c>Min</c> and <c>Max</c>, which this fork adds. Realm reads the value of every matching row and
    /// aggregates them in managed code (one pass, no native aggregate), SQLite computes the aggregate inside the engine.
    /// The SQLite side uses a plain SQL aggregate through sqlite-net-pcl, which is what an app would write.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
    public class AggregateComparison : ComparisonBase
    {
        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where + Sum")]
        [BenchmarkCategory("Sum")]
        public int Sum_Realm() => _realm.All<RealmItem>().Where(i => i.IsDone == false).Sum(i => i.Priority);

        [Benchmark(Description = "sqlite-net-pcl: SELECT SUM")]
        [BenchmarkCategory("Sum")]
        public int Sum_Sqlite() => _net.ExecuteScalar<int>("SELECT SUM(Priority) FROM Item WHERE IsDone = 0");

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where + Average")]
        [BenchmarkCategory("Average")]
        public double Average_Realm() => _realm.All<RealmItem>().Where(i => i.IsDone == false).Average(i => i.Priority);

        [Benchmark(Description = "sqlite-net-pcl: SELECT AVG")]
        [BenchmarkCategory("Average")]
        public double Average_Sqlite() => _net.ExecuteScalar<double>("SELECT AVG(Priority) FROM Item WHERE IsDone = 0");

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Min(DateTimeOffset)")]
        [BenchmarkCategory("Min")]
        public DateTimeOffset Min_Realm() => _realm.All<RealmItem>().Min(i => i.CreatedAt);

        [Benchmark(Description = "sqlite-net-pcl: SELECT MIN")]
        [BenchmarkCategory("Min")]
        public long Min_Sqlite() => _net.ExecuteScalar<long>("SELECT MIN(CreatedAt) FROM Item");

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Max(DateTimeOffset)")]
        [BenchmarkCategory("Max")]
        public DateTimeOffset Max_Realm() => _realm.All<RealmItem>().Max(i => i.CreatedAt);

        [Benchmark(Description = "sqlite-net-pcl: SELECT MAX")]
        [BenchmarkCategory("Max")]
        public long Max_Sqlite() => _net.ExecuteScalar<long>("SELECT MAX(CreatedAt) FROM Item");
    }

    /// <summary>
    /// <c>Take</c> and <c>DistinctBy</c>, which this fork adds. "Newest 20" is OrderByDescending + Take(20) against ORDER BY ... LIMIT 20.
    /// "First per priority" is OrderBy(Id) + DistinctBy(Priority) (10 rows) against a GROUP BY sub-select on the lowest Id of each priority.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
    public class TakeDistinctComparison : ComparisonBase
    {
        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: OrderByDescending + Take(20)")]
        [BenchmarkCategory("Newest 20")]
        public long Take_Realm() => Operations.Touch(_realm.All<RealmItem>().OrderByDescending(i => i.CreatedAt).Take(20).ToList());

        [Benchmark(Description = "sqlite-net-pcl: ORDER BY ... LIMIT 20")]
        [BenchmarkCategory("Newest 20")]
        public long Take_Sqlite() => Operations.Touch(_net.Table<SqliteItem>().OrderByDescending(i => i.CreatedAt).Take(20).ToList());

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: OrderBy(Id) + DistinctBy(Priority)")]
        [BenchmarkCategory("First per priority")]
        public long DistinctBy_Realm() => Operations.Touch(_realm.All<RealmItem>().OrderBy(i => i.Id).DistinctBy(i => i.Priority).ToList());

        [Benchmark(Description = "sqlite-net-pcl: WHERE Id IN (SELECT MIN(Id) ... GROUP BY Priority)")]
        [BenchmarkCategory("First per priority")]
        public long DistinctBy_Sqlite() => Operations.Touch(_net.Query<SqliteItem>("SELECT * FROM Item WHERE Id IN (SELECT MIN(Id) FROM Item GROUP BY Priority) ORDER BY Id"));
    }

    /// <summary>
    /// Realm with and without encryption (AES-256, Mbed TLS on Android). There is no SQLite column: encrypted SQLite needs SQLCipher,
    /// which is a different native library and not part of this comparison. Each case opens its own file with 10,000 rows.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
    public class EncryptionComparison
    {
        private const int Rows = 10_000;
        private const int LookupsPerInvoke = 100;

        private ItemData[] _data = null!;
        private Realm _realm = null!;
        private RealmCategory[] _categories = null!;
        private int[] _ids = null!;
        private int _counter;

        [Params(false, true)]
        public bool Encrypted { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _data = DataSet.Generate(Rows);
            _ids = Operations.RandomIds(Rows, LookupsPerInvoke);
            _realm = Realm.GetInstance(Operations.RealmConfig(BenchmarkEnvironment.NewPath("enc", "realm"), Encrypted));
            _categories = Operations.EnsureRealmCategories(_realm);
            Operations.InsertRealm(_realm, _data, _categories);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            var config = _realm.Config;
            _realm.Dispose();
            BenchmarkEnvironment.DeleteRealm(config);
        }

        [Benchmark(Description = "Write one row and commit")]
        [BenchmarkCategory("Single insert")]
        public void SingleInsert()
        {
            var item = _data[_counter % Rows] with { Id = 1_000_000 + _counter++ };
            _realm.Write(() => _realm.Add(Operations.NewRealmItem(item, _categories)));
        }

        [Benchmark(OperationsPerInvoke = LookupsPerInvoke, Description = "Find by key + read all columns")]
        [BenchmarkCategory("Read by key")]
        public long ReadByKey()
        {
            long sum = 0;
            foreach (var id in _ids)
            {
                sum += Operations.Touch(_realm.Find<RealmItem>(id)!);
            }

            return sum;
        }

        [Benchmark(Description = "Filter + order + read all columns of the result")]
        [BenchmarkCategory("Query")]
        public long Query() => Operations.Touch(_realm.All<RealmItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).ToList());

        [Benchmark(Description = "Load all rows + read all columns")]
        [BenchmarkCategory("Load all")]
        public long LoadAll() => Operations.Touch(_realm.All<RealmItem>().ToList());
    }

    /// <summary>The same encrypted-versus-plain comparison for a bulk insert of 10,000 rows into an empty table in one transaction.</summary>
    [InvocationCount(1)]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class EncryptedBulkInsertComparison
    {
        private const int Rows = 10_000;

        private ItemData[] _data = null!;
        private Realm _realm = null!;
        private RealmCategory[] _categories = null!;

        [Params(false, true)]
        public bool Encrypted { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _data = DataSet.Generate(Rows);
            _realm = Realm.GetInstance(Operations.RealmConfig(BenchmarkEnvironment.NewPath("encbulk", "realm"), Encrypted));
            _categories = Operations.EnsureRealmCategories(_realm);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            var config = _realm.Config;
            _realm.Dispose();
            BenchmarkEnvironment.DeleteRealm(config);
        }

        [IterationSetup]
        public void Clear() => _realm.Write(() => _realm.RemoveAll<RealmItem>());

        [Benchmark(Description = "Insert 10,000 rows in one transaction")]
        public void BulkInsert() => Operations.InsertRealm(_realm, _data, _categories);
    }

    /// <summary>
    /// Open a database that already has data, run the first query, close it. The file is in the OS cache and the native libraries are loaded
    /// (warm-up), so this is the cost of opening one more connection: schema validation, key setup and the first statement. It is not a
    /// process cold start, which is measured separately by the host app.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class OpenComparison
    {
        private ItemData[] _data = null!;
        private RealmConfiguration _realmConfig = null!;
        private RealmConfiguration _encryptedConfig = null!;
        private string _netPath = null!;
        private string _mdsPath = null!;
        private readonly List<string> _files = new();

        [Params(1000, 10_000)]
        public int Rows { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _data = DataSet.Generate(Rows);

            _realmConfig = Operations.RealmConfig(BenchmarkEnvironment.NewPath("open", "realm"));
            _encryptedConfig = Operations.RealmConfig(BenchmarkEnvironment.NewPath("open", "realm"), encrypted: true);
            foreach (var config in new[] { _realmConfig, _encryptedConfig })
            {
                using var realm = Realm.GetInstance(config);
                Operations.InsertRealm(realm, _data, Operations.EnsureRealmCategories(realm));
            }

            _netPath = BenchmarkEnvironment.NewPath("open", "db");
            _mdsPath = BenchmarkEnvironment.NewPath("open", "db");
            _files.Add(_netPath);
            _files.Add(_mdsPath);

            using (var net = SqliteSupport.OpenSqliteNet(_netPath))
            {
                Operations.EnsureSqliteNetCategories(net);
                Operations.InsertSqliteNet(net, _data);
            }

            using (var mds = SqliteSupport.OpenMds(_mdsPath))
            {
                Operations.EnsureMdsCategories(mds);
                Operations.InsertMds(mds, _data);
            }
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            BenchmarkEnvironment.DeleteRealm(_realmConfig);
            BenchmarkEnvironment.DeleteRealm(_encryptedConfig);
            foreach (var file in _files)
            {
                BenchmarkEnvironment.DeleteSqlite(file);
            }
        }

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: open + Find + close")]
        public long PluginMauiRealm()
        {
            using var realm = Realm.GetInstance(_realmConfig);
            return Operations.Touch(realm.Find<RealmItem>(1)!);
        }

        [Benchmark(Description = "Plugin.Maui.Realm (encrypted): open + Find + close")]
        public long PluginMauiRealm_Encrypted()
        {
            using var realm = Realm.GetInstance(_encryptedConfig);
            return Operations.Touch(realm.Find<RealmItem>(1)!);
        }

        [Benchmark(Description = "sqlite-net-pcl: open + PRAGMAs + Find + close")]
        public long SqliteNetPcl()
        {
            using var connection = SqliteSupport.OpenSqliteNet(_netPath);
            return Operations.Touch(connection.Find<SqliteItem>(1));
        }

        [Benchmark(Description = "Microsoft.Data.Sqlite: open + PRAGMAs + SELECT + close")]
        public long MicrosoftDataSqlite()
        {
            using var connection = SqliteSupport.OpenMds(_mdsPath);
            return Operations.Touch(Operations.QueryMds(connection, $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Id = 1")[0]);
        }
    }
}
