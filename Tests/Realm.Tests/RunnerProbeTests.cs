using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Realms.Tests
{
    /// <summary>
    /// Reports the threading environment the test framework gives a test, which decides where Realm posts its
    /// notifications (see SynchronizationContextScheduler). Filter the output on "[runner-probe]".
    /// </summary>
    [Preserve(AllMembers = true)]
    public class RunnerProbeTests
    {
        [Fact]
        public void ReportSynchronizationContext()
        {
            Report("test");
        }

        /// <summary>
        /// Opens, writes to and disposes a Realm (needs the native library), reporting the thread at each step.
        /// </summary>
        [Fact]
        public void ReportRealmLifecycleThreads()
        {
            var config = new RealmConfiguration(Guid.NewGuid().ToString());
            try
            {
                Report("before open");
                using (var realm = Realm.GetInstance(config))
                {
                    Report("after open");
                    realm.Write(() => realm.Add(new IntPropertyObject { Int = 1 }));
                    Report("after write");
                }

                Report("after dispose");
            }
            finally
            {
                Realm.DeleteRealm(config);
            }
        }

        private static void Report(string step)
        {
            var context = SynchronizationContext.Current;
            Console.WriteLine($"[runner-probe] {step}: SynchronizationContext={context?.GetType().FullName ?? "null"} " +
                $"TaskScheduler={TaskScheduler.Current.GetType().FullName} thread={Environment.CurrentManagedThreadId} " +
                $"isThreadPool={Thread.CurrentThread.IsThreadPoolThread}");
        }
    }
}
