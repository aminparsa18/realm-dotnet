using System;
using System.IO;
using System.Threading;
using Realms;
using Realms.Exceptions;

namespace PerformanceTests
{
    /// <summary>
    /// Where the benchmarks keep their database files. Everything lives in one folder per process, which is
    /// removed again when the process ends, so a crashed or aborted run does not leave data behind for long.
    /// </summary>
    public static class BenchmarkEnvironment
    {
        private static int _counter;

        static BenchmarkEnvironment()
        {
            // The files go next to each other in the app's temp (cache) folder. On Android and iOS that is the same
            // flash partition as the app's data, so Realm and SQLite pay the same fsync cost.
            var basePath = Environment.GetEnvironmentVariable("CI") == null ? Path.GetTempPath() : Path.Combine(Directory.GetCurrentDirectory(), "tmp");
            Root = Path.Combine(basePath, $"rt-{Environment.ProcessId}");
            Directory.CreateDirectory(Root);
            InteropConfig.SetDefaultStorageFolder(Root);

            AppDomain.CurrentDomain.ProcessExit += (_, _) => TryDeleteFolder(Root);
        }

        /// <summary>Gets the folder that holds every database file of this process.</summary>
        public static string Root { get; }

        /// <summary>Returns a unique, not yet existing file path in <see cref="Root"/>.</summary>
        public static string NewPath(string prefix, string extension)
            => Path.Combine(Root, $"{prefix}-{Interlocked.Increment(ref _counter)}.{extension}");

        /// <summary>Deletes a file, ignoring files that are not there. Retries briefly because native handles may still be closing.</summary>
        public static void DeleteFile(string path)
        {
            for (var i = 0; i < 10; i++)
            {
                try
                {
                    File.Delete(path);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(10);
                }
            }
        }

        /// <summary>Deletes a SQLite database together with its journal / WAL side files.</summary>
        public static void DeleteSqlite(string path)
        {
            DeleteFile(path);
            DeleteFile(path + "-wal");
            DeleteFile(path + "-shm");
            DeleteFile(path + "-journal");
        }

        /// <summary>Deletes a Realm file together with its side files.</summary>
        public static void DeleteRealm(RealmConfigurationBase config)
        {
            for (var i = 0; i < 10; i++)
            {
                try
                {
                    Realm.DeleteRealm(config);
                    return;
                }
                catch (Exception e) when (e is IOException or RealmInUseException)
                {
                    Thread.Sleep(10);
                }
            }
        }

        private static void TryDeleteFolder(string path)
        {
            try
            {
                Directory.Delete(path, recursive: true);
            }
            catch (Exception)
            {
                // Best effort only: the temp folder is cleaned by the OS eventually.
            }
        }
    }
}
