using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Realms;

namespace PerformanceTests.Comparison
{
    /// <summary>
    /// Measures what the first use of a database costs in a freshly started process: loading the native library, opening the
    /// file, the first lookup and the first filtered query (which includes translating the query the first time).
    /// BenchmarkDotNet cannot measure this, because it warms the process up first. The host app runs one mode per process start:
    /// <c>prepare</c> creates the database files, then <c>realm</c>, <c>realm-encrypted</c>, <c>sqlite-net</c> or <c>mds</c> measures.
    /// The files are in the OS file cache after the prepare step, so this is a cold process, not a cold disk.
    /// </summary>
    public static class ColdStart
    {
        public const int Rows = 10_000;

        public static readonly string[] Modes = { "realm", "realm-encrypted", "sqlite-net", "mds" };

        /// <summary>Runs one mode and returns a single line of JSON with the timings.</summary>
        public static string Run(string mode, string directory)
        {
            Directory.CreateDirectory(directory);
            var realmPath = Path.Combine(directory, "cold-realm.realm");
            var encryptedPath = Path.Combine(directory, "cold-realm-encrypted.realm");
            var netPath = Path.Combine(directory, "cold-net.db");
            var mdsPath = Path.Combine(directory, "cold-mds.db");

            return mode switch
            {
                "prepare" => Prepare(realmPath, encryptedPath, netPath, mdsPath),
                "realm" => MeasureRealm("Plugin.Maui.Realm", Operations.RealmConfig(realmPath)),
                "realm-encrypted" => MeasureRealm("Plugin.Maui.Realm (encrypted)", Operations.RealmConfig(encryptedPath, encrypted: true)),
                "sqlite-net" => MeasureSqliteNet(netPath),
                "mds" => MeasureMds(mdsPath),
                _ => throw new ArgumentException($"Unknown cold start mode '{mode}'.", nameof(mode)),
            };
        }

        private static string Prepare(string realmPath, string encryptedPath, string netPath, string mdsPath)
        {
            var data = DataSet.Generate(Rows);

            foreach (var path in new[] { realmPath, encryptedPath, netPath, mdsPath })
            {
                BenchmarkEnvironment.DeleteSqlite(path);
                BenchmarkEnvironment.DeleteFile(path + ".lock");
            }

            foreach (var config in new[] { Operations.RealmConfig(realmPath), Operations.RealmConfig(encryptedPath, encrypted: true) })
            {
                using var realm = Realm.GetInstance(config);
                Operations.InsertRealm(realm, data, Operations.EnsureRealmCategories(realm));
            }

            using (var net = SqliteSupport.OpenSqliteNet(netPath))
            {
                Operations.EnsureSqliteNetCategories(net);
                Operations.InsertSqliteNet(net, data);
            }

            using (var mds = SqliteSupport.OpenMds(mdsPath))
            {
                Operations.EnsureMdsCategories(mds);
                Operations.InsertMds(mds, data);
            }

            return Json("prepare", 0, 0, 0, 0);
        }

        private static string MeasureRealm(string engine, RealmConfiguration config)
        {
            var clock = Stopwatch.StartNew();
            using var realm = Realm.GetInstance(config);
            var open = Lap(clock);

            var check = Operations.Touch(realm.Find<RealmItem>(1)!);
            var find = Lap(clock);

            check += Operations.Touch(realm.All<RealmItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).ToList());
            var query = Lap(clock);

            return Json(engine, open, find, query, check);
        }

        private static string MeasureSqliteNet(string path)
        {
            var clock = Stopwatch.StartNew();
            using var connection = SqliteSupport.OpenSqliteNet(path);
            var open = Lap(clock);

            var check = Operations.Touch(connection.Find<SqliteItem>(1));
            var find = Lap(clock);

            check += Operations.Touch(connection.Table<SqliteItem>().Where(i => i.Priority >= 8 && i.IsDone == false).OrderByDescending(i => i.CreatedAt).ToList());
            var query = Lap(clock);

            return Json("sqlite-net-pcl", open, find, query, check);
        }

        private static string MeasureMds(string path)
        {
            var clock = Stopwatch.StartNew();
            using var connection = SqliteSupport.OpenMds(path);
            var open = Lap(clock);

            var check = Operations.Touch(Operations.QueryMds(connection, $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Id = 1")[0]);
            var find = Lap(clock);

            check += Operations.Touch(Operations.QueryMds(connection, $"SELECT {Operations.MdsItemColumns} FROM Item WHERE Priority >= 8 AND IsDone = 0 ORDER BY CreatedAt DESC"));
            var query = Lap(clock);

            return Json("Microsoft.Data.Sqlite", open, find, query, check);
        }

        private static double Lap(Stopwatch clock)
        {
            var elapsed = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            return elapsed;
        }

        private static string Json(string engine, double open, double find, double query, long check)
        {
            var ci = CultureInfo.InvariantCulture;
            return string.Create(ci, $"{{\"engine\":\"{engine}\",\"rows\":{Rows},\"open_ms\":{open:F2},\"first_find_ms\":{find:F2},\"first_query_ms\":{query:F2},\"total_ms\":{open + find + query:F2},\"check\":{check}}}");
        }
    }
}
