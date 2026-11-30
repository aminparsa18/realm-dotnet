using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Runner.Common;
using Xunit.Runner.InProc.SystemConsole;
using Xunit.Sdk;
using Xunit.v3;
using DiscoveryComplete = Xunit.Runner.Common.DiscoveryComplete;
using DiscoveryStarting = Xunit.Runner.Common.DiscoveryStarting;

// The tests share process-wide state (RealmConfiguration.DefaultConfiguration, RealmLogger.Default, ...), so nothing
// may run in parallel.
[assembly: Parallelization(Mode = ParallelMode.None)]

// Realm.Tests is a library hosted by Tests.Maui, so xunit.v3.core's build targets (which inject these registrations
// into executable test projects) don't apply. Copied from xunit.v3.core's _content/DefaultRunnerReporters.cs.
// Result writers (-xml, -junit, ...) are not registered: xUnit's command line parser only reads those from
// Assembly.GetEntryAssembly(), which isn't this assembly in a MAUI app.
[assembly: RegisterRunnerReporter(typeof(DefaultRunnerReporter))]
[assembly: RegisterRunnerReporter(typeof(JsonReporter))]
[assembly: RegisterRunnerReporter(typeof(QuietReporter))]
[assembly: RegisterRunnerReporter(typeof(SilentReporter))]
[assembly: RegisterRunnerReporter(typeof(VerboseReporter))]

namespace Realms.Tests
{
    /// <summary>
    /// Runs this assembly's tests in-process, with xUnit v3's command line (<c>-class</c>, <c>-method</c>, <c>-filter</c>,
    /// <c>-reporter</c>, <c>-noColor</c>, ...).
    /// </summary>
    /// <remarks>
    /// <para>
    /// On Android (and iOS) assemblies are loaded from the app bundle, so <see cref="Assembly.Location"/> is empty. xUnit's
    /// console runner (<c>ConsoleRunner</c>, <c>ProjectAssemblyRunner</c>, <c>InProcessFrontController</c>) identifies the
    /// test assembly by that path, so this runner drives xUnit's framework directly instead: the test assembly gets a
    /// logical path (see <see cref="InMemoryTestFramework"/>, the approach DeviceRunners' xUnit v3 runner takes), and
    /// discovery and execution go through the framework's discoverer and executor. Otherwise it mirrors
    /// <c>ConsoleRunner.EntryPoint</c> and <c>ProjectAssemblyRunner.Run</c> (xunit.v3.runner.inproc.console 4.0.3), so the
    /// reporters print what they print for a console run.
    /// </para>
    /// <para>
    /// Not supported: <c>-list</c>, <c>-pause</c>, <c>-wait</c>, <c>-automated</c>, <c>-id</c>/<c>-run</c>, and result files.
    /// </para>
    /// </remarks>
    public static class TestRunner
    {
        /// <summary>
        /// Runs the tests selected by <paramref name="args"/> and writes the runner's report to <paramref name="output"/>.
        /// </summary>
        /// <param name="args">xUnit v3 console runner arguments.</param>
        /// <param name="output">Receives the runner's output (summary, failures, and per-test lines with <c>-reporter verbose</c>).</param>
        /// <param name="cancellationToken">Cancels the run.</param>
        /// <returns>0 when every test passed, 1 when a test failed, 2 for help, 3 for invalid arguments, 4 for other errors.</returns>
        public static async Task<int> RunAsync(string[] args, TextWriter output, CancellationToken cancellationToken = default)
        {
            var testAssembly = typeof(TestRunner).Assembly;
            var consoleHelper = new ConsoleHelper(TextReader.Null, output);

            try
            {
                var runnerReporters = RegisteredRunnerConfig.GetRunnerReporters(testAssembly, out var warnings);
                var commandLine = new InMemoryAssemblyCommandLine(consoleHelper, testAssembly, args, runnerReporters);

                if (commandLine.HelpRequested)
                {
                    consoleHelper.WriteLine(ProjectAssemblyRunner.Banner);
                    commandLine.PrintUsage();
                    return 2;
                }

                var projectAssembly = commandLine.Parse();
                warnings.AddRange(commandLine.ParseWarnings);

                var project = projectAssembly.Project;
                if (project.Configuration.List is not null)
                {
                    throw new ArgumentException("-list is not supported by the in-app runner");
                }

                if (projectAssembly.TestCaseIDsToRun.Count > 0 || projectAssembly.TestCasesToRun.Count > 0)
                {
                    throw new ArgumentException("-id and -run are not supported by the in-app runner");
                }

                var useAnsiColor = project.Configuration.UseAnsiColorOrDefault;
                if (useAnsiColor)
                {
                    consoleHelper.UseAnsiColor();
                }

                var noColor = project.Configuration.NoColorOrDefault;
                var logger = new ConsoleRunnerLogger(!noColor, useAnsiColor, consoleHelper, waitForAcknowledgment: false);
                var diagnosticMessageSink = ConsoleDiagnosticMessageSink.TryCreate(
                    consoleHelper,
                    noColor,
                    projectAssembly.Configuration.DiagnosticMessagesOrDefault,
                    projectAssembly.Configuration.InternalDiagnosticMessagesOrDefault,
                    assemblyDisplayName: testAssembly.GetName().Name!);

                var pipelineStartup = await ProjectAssemblyRunner.InvokePipelineStartup(testAssembly, diagnosticMessageSink);
                try
                {
                    var reporter = project.RunnerReporter;
                    var messageHandler = await reporter.CreateMessageHandler(logger, diagnosticMessageSink);
                    try
                    {
                        foreach (var warning in warnings)
                        {
                            logger.LogWarning(warning);
                        }

                        if (!reporter.ForceNoLogo && !project.Configuration.NoLogoOrDefault)
                        {
                            consoleHelper.WriteLine(ProjectAssemblyRunner.Banner);
                        }

                        using var cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        var summaries = await RunProjectAssembly(testAssembly, projectAssembly, messageHandler, diagnosticMessageSink, logger, pipelineStartup, cancellationTokenSource);

                        return project.Configuration.IgnoreFailures == true || summaries == 0 ? 0 : 1;
                    }
                    finally
                    {
                        await messageHandler.DisposeAsync();
                    }
                }
                finally
                {
                    if (pipelineStartup is not null)
                    {
                        await pipelineStartup.StopAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                consoleHelper.WriteLine("error: " + ex);
                return ex is ArgumentException ? 3 : 4;
            }
        }

        /// <summary>
        /// The equivalent of <c>ProjectAssemblyRunner.Run</c> + <c>InProcessFrontController.FindAndRun</c>, without the
        /// front controller (which reads <see cref="Assembly.Location"/>).
        /// </summary>
        /// <returns>The number of failed tests plus errors (1 when the run itself failed).</returns>
        private static async Task<int> RunProjectAssembly(
            Assembly testAssembly,
            XunitProjectAssembly projectAssembly,
            IMessageSink messageSink,
            IMessageSink? diagnosticMessageSink,
            IRunnerLogger logger,
            ITestPipelineStartup? pipelineStartup,
            CancellationTokenSource cancellationTokenSource)
        {
            var clockTime = Stopwatch.StartNew();
            var summaries = new TestExecutionSummaries();
            var runFailed = false;

            try
            {
                var configuration = projectAssembly.Configuration;
                var discoveryOptions = TestFrameworkOptions.ForDiscovery(configuration);
                var executionOptions = TestFrameworkOptions.ForExecution(configuration);

                TestContext.SetForInitialization(diagnosticMessageSink, configuration.DiagnosticMessagesOrDefault, configuration.InternalDiagnosticMessagesOrDefault);

                await using var disposalTracker = new DisposalTracker();
                var testFramework = new InMemoryTestFramework(InMemoryTestFramework.GetLogicalAssemblyPath(testAssembly));
                disposalTracker.Add(testFramework);

                if (pipelineStartup is not null)
                {
                    testFramework.SetTestPipelineStartup(pipelineStartup);
                }

                var sinkOptions = new ExecutionSinkOptions
                {
                    CancelThunk = () => cancellationTokenSource.IsCancellationRequested,
                    DiagnosticMessageSink = diagnosticMessageSink,
                    FailSkips = configuration.FailSkipsOrDefault,
                    FailWarn = configuration.FailTestsWithWarningsOrDefault,
                    LongRunningTestTime = TimeSpan.FromSeconds(configuration.LongRunningTestSecondsOrDefault),
                };

                using var resultsSink = new ExecutionSink(projectAssembly, discoveryOptions, executionOptions, AppDomainOption.NotAvailable, shadowCopy: false, messageSink, sinkOptions, NullSourceInformationProvider.Instance);

                var assemblyName = testAssembly.GetName().Name!;
                var testAssemblyUniqueID = UniqueIDGenerator.ForAssembly(InMemoryTestFramework.GetLogicalAssemblyPath(testAssembly), projectAssembly.ConfigFileName);

                // Discovery, with the messages InProcessFrontController.Find would send around it.
                var testCases = new List<ITestCase>();
                var testCasesToRun = new List<ITestCase>();
                resultsSink.OnMessage(new DiscoveryStarting
                {
                    AssemblyName = assemblyName,
                    AssemblyPath = InMemoryTestFramework.GetLogicalAssemblyPath(testAssembly),
                    AssemblyUniqueID = testAssemblyUniqueID,
                    ConfigFilePath = projectAssembly.ConfigFileName,
                    StartTime = DateTimeOffset.UtcNow,
                });

                try
                {
                    var discoverer = testFramework.GetDiscoverer(testAssembly);
                    await discoverer.Find(
                        testCase =>
                        {
                            testCases.Add(testCase);
                            if (configuration.Filters.Filter(assemblyName, testCase))
                            {
                                testCasesToRun.Add(testCase);
                            }

                            return new(true);
                        },
                        discoveryOptions,
                        null,
                        cancellationTokenSource.Token);
                }
                finally
                {
                    resultsSink.OnMessage(new DiscoveryComplete
                    {
                        AssemblyUniqueID = testAssemblyUniqueID,
                        FinishTime = DateTimeOffset.UtcNow,
                        TestCasesToRun = testCasesToRun.Count,
                    });
                }

                try
                {
                    var executor = testFramework.GetExecutor(testAssembly);
                    await executor.RunTestCases(testCasesToRun, resultsSink, executionOptions, cancellationTokenSource.Token);
                }
                finally
                {
                    foreach (var testCase in testCases)
                    {
                        if (testCase is IAsyncDisposable asyncDisposable)
                        {
                            await asyncDisposable.DisposeAsync();
                        }
                        else if (testCase is IDisposable disposable)
                        {
                            disposable.Dispose();
                        }
                    }
                }

                summaries.Add(testAssemblyUniqueID, resultsSink.ExecutionSummary);
            }
            catch (Exception ex)
            {
                runFailed = true;
                for (var e = ex; e is not null; e = e.InnerException)
                {
                    logger.LogMessage("{0}: {1}", e.GetType().FullName, e.Message);
                    if (e.StackTrace is not null)
                    {
                        logger.LogMessage(e.StackTrace);
                    }
                }
            }

            clockTime.Stop();
            summaries.ElapsedClockTime = clockTime.Elapsed;
            messageSink.OnMessage(summaries);

            if (runFailed)
            {
                return 1;
            }

            var failures = 0;
            foreach (var summary in summaries.SummariesByAssemblyUniqueID)
            {
                failures += summary.Summary.Failed + summary.Summary.Errors;
            }

            return failures;
        }

        /// <summary>
        /// xUnit's in-process command line parser, accepting a test assembly with no file on disk.
        /// </summary>
        private sealed class InMemoryAssemblyCommandLine : CommandLine
        {
            private readonly string _assemblyPath;

            public InMemoryAssemblyCommandLine(ConsoleHelper consoleHelper, Assembly assembly, string[] args, IReadOnlyList<IRunnerReporter> runnerReporters)
                : base(consoleHelper, assembly, args, runnerReporters)
            {
                // Only used as the assembly's name in reports and to look for an (absent) xunit.runner.json next to it.
                _assemblyPath = string.IsNullOrEmpty(assembly.Location)
                    ? Path.Combine(AppContext.BaseDirectory, InMemoryTestFramework.GetLogicalAssemblyPath(assembly))
                    : assembly.Location;
            }

            protected override bool FileExists(string? path) => string.IsNullOrEmpty(path) || base.FileExists(path);

            protected override string? GetFullPath(string? fileName) => fileName == string.Empty ? _assemblyPath : base.GetFullPath(fileName);
        }
    }

    /// <summary>
    /// xUnit's test framework, with the test assembly identified by a logical path when <see cref="Assembly.Location"/> is
    /// empty (assemblies loaded from an app bundle). <c>XunitTestAssembly</c> otherwise uses <see cref="Assembly.Location"/>
    /// for <c>AssemblyPath</c> and the assembly's unique ID. The <c>assemblyPath</c> constructor parameter was added in
    /// xUnit 4.0 for this (https://github.com/xunit/xunit/issues/3577).
    /// </summary>
    internal sealed class InMemoryTestFramework : XunitTestFramework
    {
        private readonly string _assemblyPath;

        public InMemoryTestFramework(string assemblyPath)
        {
            _assemblyPath = assemblyPath;
        }

        public static string GetLogicalAssemblyPath(Assembly assembly) =>
            string.IsNullOrEmpty(assembly.Location) ? assembly.GetName().Name + ".dll" : assembly.Location;

        protected override ITestFrameworkDiscoverer CreateDiscoverer(Assembly assembly) =>
            new XunitTestFrameworkDiscoverer(new XunitTestAssembly(assembly, configFilePath: null, assemblyPath: _assemblyPath));

        protected override ITestFrameworkExecutor CreateExecutor(Assembly assembly) =>
            new XunitTestFrameworkExecutor(new XunitTestAssembly(assembly, configFilePath: null, assemblyPath: _assemblyPath));
    }
}
