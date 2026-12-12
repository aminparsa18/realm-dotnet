////////////////////////////////////////////////////////////////////////////
//
// Copyright 2021 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using BenchmarkDotNet.Analysers;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Filters;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using Benchmarks.Maui.Model;
using PerformanceTests;
using PerformanceTests.Comparison;

namespace Benchmarks.Maui.ViewModel;

/// <summary>
/// Runs the benchmarks from the UI, or without UI when the app is started with <c>--headless</c>. Headless arguments:
/// <c>--job default|short|dry</c>, <c>--artifacts &lt;folder&gt;</c> or <c>--run &lt;name&gt;</c> (a folder name inside the results folder, so that several launches
/// can add to one run), <c>--thermal-wait</c> (wait up to 10 minutes for the device to cool down before starting), <c>--filter &lt;glob&gt; [&lt;glob&gt; ...]</c> (last, like BenchmarkDotNet's <c>-f</c>)
/// and <c>--cold-start prepare|realm|realm-encrypted|sqlite-net|mds</c> to measure first use in a fresh process instead.
/// </summary>
public class MainPageViewModel : BaseViewModel
{
    private const string DryRunJob = "Dry run";
    private const string ShortJob = "Short job";
    private const string DefaultJob = "Default job";

    private readonly string[] _args;

    private bool _isRunning;
    private string? _resultsLocation;

    public ObservableCollection<BenchmarkResult> BenchmarkResults { get; } = new();

    public IList<string> JobTypes { get; } = new[] { DefaultJob, ShortJob, DryRunJob };

    public BenchmarkConfig Config { get; } = new();

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public ICommand RunBenchmarksCommand { get; }

    public string? ResultsLocation
    {
        get => _resultsLocation;
        private set => SetProperty(ref _resultsLocation, value);
    }

    public MainPageViewModel(string[] args)
    {
        _args = args;
        RunBenchmarksCommand = new Command(async () => await RunBenchmarks());
    }

    public override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_args.Contains("--headless"))
        {
            return;
        }

        // A long run must not be interrupted by the screen locking.
#if IOS
        UIKit.UIApplication.SharedApplication.IdleTimerDisabled = true;
#elif ANDROID
        Platform.CurrentActivity?.Window?.AddFlags(Android.Views.WindowManagerFlags.KeepScreenOn);
#endif

        // Without a UI nobody sees an exception, so write it where the host script can find it.
        try
        {
            var coldStartMode = GetValue("--cold-start");
            if (coldStartMode is not null)
            {
                RunColdStart(coldStartMode);
            }
            else
            {
                await RunHeadless();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"BENCHMARKS FAILED: {ex}");
            Directory.CreateDirectory(MauiProgram.ResultsRoot);
            File.WriteAllText(Path.Combine(MauiProgram.ResultsRoot, "failed.txt"), ex.ToString());
        }

        // Thread.Abort is gone in modern .NET, so exit the process directly once results are written.
        Environment.Exit(0);
    }

    private static void RunColdStart(string mode)
    {
        var directory = Path.Combine(MauiProgram.ResultsRoot, "cold-start");
        var json = ColdStart.Run(mode, directory);

        Console.WriteLine($"COLDSTART {json}");
        if (mode != "prepare")
        {
            File.AppendAllText(Path.Combine(directory, "cold-start.jsonl"), json + Environment.NewLine);
        }
    }

    private async Task RunHeadless()
    {
        var jobKind = GetValue("--job")?.ToLowerInvariant() switch
        {
            "short" => BenchmarkJobKind.ShortRun,
            "dry" => BenchmarkJobKind.Dry,
            _ => BenchmarkJobKind.Default,
        };

        string[]? filterPatterns = null;
        var filterIndex = Array.FindIndex(_args, a => a is "--filter" or "-f");
        if (filterIndex >= 0)
        {
            // The filter needs to be the last argument
            var patterns = _args[(filterIndex + 1)..];
            filterPatterns = patterns.Contains("*") || patterns.Contains("\"*\"") ? null : patterns;
        }

        var artifacts = GetValue("--artifacts");
        var run = GetValue("--run");
        if (artifacts is null && run is not null)
        {
            artifacts = Path.Combine(MauiProgram.ResultsRoot, run);
        }

        if (_args.Contains("--thermal-wait"))
        {
            await WaitUntilCool(TimeSpan.FromMinutes(10));
        }

        await RunBenchmarks(jobKind, headless: true, join: _args.Contains("--join"), filterPatterns, artifacts);
    }

    private static async Task WaitUntilCool(TimeSpan limit)
    {
        var waited = Stopwatch.StartNew();
        while (!EnvironmentReport.IsCool() && waited.Elapsed < limit)
        {
            Console.WriteLine($"THERMAL WAIT {waited.Elapsed:mm\\:ss}: {EnvironmentReport.ThermalState()}");
            await Task.Delay(TimeSpan.FromSeconds(15));
        }

        Console.WriteLine($"THERMAL WAIT finished after {waited.Elapsed:mm\\:ss}: {EnvironmentReport.ThermalState()}");
    }

    private string? GetValue(string name)
    {
        var index = Array.IndexOf(_args, name);
        return index >= 0 && index + 1 < _args.Length ? _args[index + 1] : null;
    }

    private Task RunBenchmarks() => RunBenchmarks(Config.SelectedJob switch
    {
        DryRunJob => BenchmarkJobKind.Dry,
        ShortJob => BenchmarkJobKind.ShortRun,
        _ => BenchmarkJobKind.Default,
    });

    private async Task RunBenchmarks(BenchmarkJobKind jobKind, bool headless = false, bool join = false, string[]? filterPatterns = null, string? artifactsPath = null)
    {
        artifactsPath ??= Path.Combine(MauiProgram.ResultsRoot, DateTimeOffset.UtcNow.ToString("yyyy-MM-dd-HH-mm-ss"));
        Directory.CreateDirectory(artifactsPath);

        var config = BenchmarkConfigs.Create(jobKind, artifactsPath).WithOption(ConfigOptions.JoinSummary, join);

        if (!headless && !string.IsNullOrWhiteSpace(Config.Filters))
        {
            filterPatterns ??= Config.Filters.Split(';');
        }

        if (filterPatterns?.Length > 0)
        {
            config = config.AddFilter(new GlobFilter(filterPatterns));
        }

        var summaries = Array.Empty<Summary>();

        var launchId = DateTimeOffset.UtcNow.ToString("HHmmss");
        var environmentAtStart = EnvironmentReport.Create();
        File.WriteAllText(Path.Combine(artifactsPath, $"environment-{launchId}-start.txt"), environmentAtStart);
        Console.WriteLine($"ENVIRONMENT AT START{Environment.NewLine}{environmentAtStart}");

        IsRunning = true;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await Task.Run(() => summaries = BenchmarkRunner.Run(typeof(PerformanceTests.Program).Assembly, config));
        }
        finally
        {
            IsRunning = false;
        }

        ResultsLocation = artifactsPath;

        var environmentAtEnd = EnvironmentReport.Create();
        File.WriteAllText(Path.Combine(artifactsPath, $"environment-{launchId}-end.txt"), environmentAtEnd);
        Console.WriteLine($"ENVIRONMENT AT END{Environment.NewLine}{environmentAtEnd}");

        Console.WriteLine($"BENCHMARKS FINISHED in {stopwatch.Elapsed}: {artifactsPath}");
        File.WriteAllText(Path.Combine(artifactsPath, $"done-{launchId}.txt"), $"{summaries.Length} summaries, {stopwatch.Elapsed}");

        if (headless)
        {
            return;
        }

        BenchmarkResults.Clear();

        foreach (var summary in summaries)
        {
            var logger = new AccumulationLogger();

            HtmlExporter.Default.ExportToLog(summary, logger);

            ConclusionHelper.Print(logger,
                summary.BenchmarksCases
                       .SelectMany(benchmark => benchmark.Config.GetCompositeAnalyser().Analyse(summary))
                       .Distinct()
                       .ToList());

            BenchmarkResults.Add(new BenchmarkResult(summary.Title, logger.GetLog()));
        }
    }
}
