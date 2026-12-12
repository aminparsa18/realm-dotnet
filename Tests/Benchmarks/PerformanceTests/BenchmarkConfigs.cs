using System;
using System.Globalization;
using System.Linq;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using Perfolizer.Horology;
using Perfolizer.Metrology;

namespace PerformanceTests
{
    /// <summary>The job presets the benchmarks can run with.</summary>
    public enum BenchmarkJobKind
    {
        /// <summary>3 warm-up iterations, 10 measured iterations of at least 500 ms each. Use this for published numbers.</summary>
        Default,

        /// <summary>BenchmarkDotNet's short run (3 warm-up, 3 measured iterations). Fast, noisy.</summary>
        ShortRun,

        /// <summary>One invocation per benchmark. Only checks that everything runs.</summary>
        Dry,
    }

    /// <summary>Builds the BenchmarkDotNet configuration shared by the console runner and the MAUI host.</summary>
    public static class BenchmarkConfigs
    {
        /// <summary>
        /// Creates the configuration. Benchmarks run in-process because a phone cannot spawn a child .NET process per benchmark.
        /// </summary>
        public static IConfig Create(BenchmarkJobKind jobKind = BenchmarkJobKind.Default, string? artifactsPath = null)
        {
            var defaultConfig = DefaultConfig.Instance;

            var job = jobKind switch
            {
                BenchmarkJobKind.ShortRun => Job.ShortRun,
                BenchmarkJobKind.Dry => Job.Dry,
                _ => Job.Default.WithWarmupCount(3).WithIterationCount(10),
            };

            // The raw numbers (ns, bytes) go to CSV, the human readable table to markdown. There is no JSON exporter: it runs `dotnet --version`, which iOS does not allow.
            var rawStyle = new SummaryStyle(CultureInfo.InvariantCulture, printUnitsInHeader: true, sizeUnit: SizeUnit.B, timeUnit: TimeUnit.Nanosecond, printUnitsInContent: false);

            var config = new ManualConfig()
                .AddColumnProvider(defaultConfig.GetColumnProviders().ToArray())
                .AddColumn(StatisticColumn.Median)
                .AddLogger(defaultConfig.GetLoggers().ToArray())
                .AddAnalyser(defaultConfig.GetAnalysers().ToArray())
                .AddValidator(defaultConfig.GetValidators().ToArray())
                .WithUnionRule(defaultConfig.UnionRule)
                .WithSummaryStyle(defaultConfig.SummaryStyle)
                .AddDiagnoser(MemoryDiagnoser.Default)
                .WithOrderer(new DefaultOrderer(SummaryOrderPolicy.Declared, MethodOrderPolicy.Declared))
                .AddExporter(MarkdownExporter.GitHub, new CsvExporter(CsvSeparator.Comma, rawStyle))
                .AddJob(job.WithToolchain(new InProcessEmitToolchain(TimeSpan.FromHours(2), logOutput: true)));

            if (!string.IsNullOrEmpty(artifactsPath))
            {
                config = config.WithArtifactsPath(artifactsPath);
            }

            return config;
        }
    }
}
