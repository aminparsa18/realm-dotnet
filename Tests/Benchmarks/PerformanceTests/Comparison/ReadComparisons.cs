using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Microsoft.Data.Sqlite;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// Look up 100 rows by primary key and read every column of each. Realm loads the columns lazily when a property is read,
    /// SQLite loads the whole row when the query runs, so reading every column keeps the amount of work the same.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class ReadByKeyComparison : ComparisonBase
    {
        private const int LookupsPerInvoke = 100;

        private int[] _ids = null!;

        protected override void OnSetup() => _ids = Operations.RandomIds(Rows, LookupsPerInvoke);

        [Benchmark(Baseline = true, OperationsPerInvoke = LookupsPerInvoke, Description = "Plugin.Maui.Realm: Find")]
        public long PluginMauiRealm()
        {
            long sum = 0;
            foreach (var id in _ids)
            {
                sum += Operations.Touch(_realm.Find<RealmItem>(id)!);
            }

            return sum;
        }

        [Benchmark(OperationsPerInvoke = LookupsPerInvoke, Description = "sqlite-net-pcl: Find")]
        public long SqliteNetPcl()
        {
            long sum = 0;
            foreach (var id in _ids)
            {
                sum += Operations.Touch(_net.Find<SqliteItem>(id));
            }

            return sum;
        }

        [Benchmark(OperationsPerInvoke = LookupsPerInvoke, Description = "Microsoft.Data.Sqlite: SELECT ... WHERE Id")]
        public long MicrosoftDataSqlite()
        {
            long sum = 0;
            using var command = _mds.CreateCommand();
            command.CommandText = $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Id = $id";
            var id = command.Parameters.Add("$id", SqliteType.Integer);
            foreach (var key in _ids)
            {
                id.Value = key;
                using var reader = command.ExecuteReader();
                if (reader.Read())
                {
                    sum += Operations.Touch(Operations.ReadMds(reader));
                }
            }

            return sum;
        }
    }

    /// <summary>
    /// Filter (<c>Priority &gt;= 8 and not done</c>, about 14% of the rows), order by creation time descending, and read every column of the result.
    /// There are no secondary indexes on either side.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class QueryFilterOrderComparison : ComparisonBase
    {
        private const string MdsSql = $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Priority >= 8 AND IsDone = 0 ORDER BY CreatedAt DESC";

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where + OrderByDescending + ToList")]
        public long PluginMauiRealm()
        {
            var items = _realm.All<RealmItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).ToList();
            return Operations.Touch(items);
        }

        [Benchmark(Description = "sqlite-net-pcl: Table.Where + OrderByDescending + ToList")]
        public long SqliteNetPcl()
        {
            var items = _net.Table<SqliteItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).ToList();
            return Operations.Touch(items);
        }

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT ... ORDER BY")]
        public long MicrosoftDataSqlite() => Operations.Touch(Operations.QueryMds(_mds, MdsSql));
    }

    /// <summary>
    /// The same filter and order, but only the first 20 rows (one page of a list). Realm's <c>Take</c> is applied to the live result, SQLite uses LIMIT.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class QueryTopComparison : ComparisonBase
    {
        private const int PageSize = 20;

        private static readonly string MdsSql = $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Priority >= 8 AND IsDone = 0 ORDER BY CreatedAt DESC LIMIT {PageSize}";

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where + OrderByDescending + Take + ToList")]
        public long PluginMauiRealm()
        {
            var items = _realm.All<RealmItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).Take(PageSize).ToList();
            return Operations.Touch(items);
        }

        [Benchmark(Description = "sqlite-net-pcl: Table.Where + OrderByDescending + Take + ToList")]
        public long SqliteNetPcl()
        {
            var items = _net.Table<SqliteItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).Take(PageSize).ToList();
            return Operations.Touch(items);
        }

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT ... ORDER BY ... LIMIT")]
        public long MicrosoftDataSqlite() => Operations.Touch(Operations.QueryMds(_mds, MdsSql));
    }

    /// <summary>Count the rows with <c>Priority == 5</c> (about 10%). Both databases scan the table, there is no index.</summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class CountComparison : ComparisonBase
    {
        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where + Count")]
        public int PluginMauiRealm() => _realm.All<RealmItem>().Where(i => i.Priority == 5).Count();

        [Benchmark(Description = "sqlite-net-pcl: Table.Where + Count")]
        public int SqliteNetPcl() => _net.Table<SqliteItem>().Where(i => i.Priority == 5).Count();

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT COUNT(*)")]
        public long MicrosoftDataSqlite() => Operations.ScalarMds(_mds, "SELECT COUNT(*) FROM Item WHERE Priority = 5");
    }

    /// <summary>
    /// Load every row into a list. "Load" only builds the list (Realm creates lazy objects, SQLite reads and converts every column);
    /// "Load + read" also reads every column of every row, which is what a screen showing the data does.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
    public class EnumerateAllComparison : ComparisonBase
    {
        private const string MdsSql = $"SELECT {Operations.MdsItemColumns} FROM Item";

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: All().ToList()")]
        [BenchmarkCategory("Load")]
        public List<RealmItem> PluginMauiRealm_Load() => _realm.All<RealmItem>().ToList();

        [Benchmark(Description = "sqlite-net-pcl: Table.ToList()")]
        [BenchmarkCategory("Load")]
        public List<SqliteItem> SqliteNetPcl_Load() => _net.Table<SqliteItem>().ToList();

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT + read all rows")]
        [BenchmarkCategory("Load")]
        public List<SqliteItem> MicrosoftDataSqlite_Load() => Operations.QueryMds(_mds, MdsSql);

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: All().ToList() + read all columns")]
        [BenchmarkCategory("Load + read")]
        public long PluginMauiRealm_LoadAndRead() => Operations.Touch(_realm.All<RealmItem>().ToList());

        [Benchmark(Description = "sqlite-net-pcl: Table.ToList() + read all columns")]
        [BenchmarkCategory("Load + read")]
        public long SqliteNetPcl_LoadAndRead() => Operations.Touch(_net.Table<SqliteItem>().ToList());

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT + read all columns")]
        [BenchmarkCategory("Load + read")]
        public long MicrosoftDataSqlite_LoadAndRead() => Operations.Touch(Operations.QueryMds(_mds, MdsSql));
    }

    /// <summary>
    /// Rows of one category with the category's name, newest first, reading every column. Realm follows the link
    /// (<c>item.Category.Name</c>); SQLite joins two tables. The two are different mechanisms for the same result.
    /// </summary>
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByParams)]
    public class RelationComparison : ComparisonBase
    {
        private const string SqlTemplate = "SELECT i.Id, i.Title, i.Body, i.Priority, i.IsDone, i.CreatedAt, i.CategoryId, c.Name AS CategoryName FROM Item i JOIN Category c ON c.Id = i.CategoryId WHERE c.Name = @name ORDER BY i.CreatedAt DESC";

        private static readonly string CategoryName = DataSet.CategoryName(3);

        [Benchmark(Baseline = true, Description = "Plugin.Maui.Realm: Where(Category.Name) + link access")]
        public long PluginMauiRealm()
        {
            long sum = 0;
            foreach (var item in _realm.All<RealmItem>().Where(i => i.Category!.Name == CategoryName).OrderByDescending(i => i.CreatedAt))
            {
                sum += Operations.Touch(item) + item.Category!.Name.Length;
            }

            return sum;
        }

        [Benchmark(Description = "sqlite-net-pcl: Query with JOIN")]
        public long SqliteNetPcl()
        {
            long sum = 0;
            foreach (var item in _net.Query<SqliteItemWithCategory>(SqlTemplate.Replace("@name", "?", StringComparison.Ordinal), CategoryName))
            {
                sum += Operations.Touch(item) + item.CategoryName.Length;
            }

            return sum;
        }

        [Benchmark(Description = "Microsoft.Data.Sqlite: SELECT with JOIN")]
        public long MicrosoftDataSqlite()
        {
            long sum = 0;
            using var command = _mds.CreateCommand();
            command.CommandText = SqlTemplate.Replace("@name", "$name", StringComparison.Ordinal);
            command.Parameters.AddWithValue("$name", CategoryName);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                sum += Operations.Touch(Operations.ReadMds(reader)) + reader.GetString(7).Length;
            }

            return sum;
        }
    }
}
