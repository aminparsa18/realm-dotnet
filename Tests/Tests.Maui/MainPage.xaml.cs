////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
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
using System.Text;
using System.Text.RegularExpressions;
using Realms.Tests;

namespace Tests.Maui;

public partial class MainPage : ContentPage
{
    private const int MaxLogLines = 10000;

    // "  Realms.Tests.Foo.Bar [FINISHED] Time: 0.003s" (xUnit's verbose reporter)
    private static readonly Regex TestLine = new(@"^\s*(?<name>.+?)\s+\[(?<state>STARTING|FINISHED|FAIL|SKIP|PASS)\](?:\s*Time:\s*(?<time>\S+))?\s*$", RegexOptions.Compiled);

    private readonly List<LogEntry> _allEntries = new();
    private CancellationTokenSource? _cts;
    private string _filter = "All";
    private int _passed, _failed, _skipped;
    private LogEntry? _pending;
    private string? _pendingName;
    private Stopwatch _stopwatch = new();
    private IDispatcherTimer? _timer;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = this;
        UpdateFilterButtons();

        _ = RunHeadless();
    }

    public ObservableCollection<LogEntry> Entries { get; } = new();

    private void OnRunTestsClicked(object sender, EventArgs e)
    {
        _ = RunTests();
    }

    private void OnStopTestsClicked(object sender, EventArgs e)
    {
        StopTestsButton.IsEnabled = false;
        ResultsLabel.Text = "Stopping after the current test...";
        _cts?.Cancel();
    }

    private void OnFilterClicked(object? sender, EventArgs e)
    {
        _filter = (string)((Button)sender!).CommandParameter;
        UpdateFilterButtons();
        Entries.Clear();
        foreach (var entry in _allEntries.Where(Matches))
        {
            Entries.Add(entry);
        }
    }

    private bool Matches(LogEntry entry) => _filter switch
    {
        "Failed" => entry.Kind == LogKind.Failed,
        "Skipped" => entry.Kind == LogKind.Skipped,
        "Passed" => entry.Kind == LogKind.Passed,
        _ => true,
    };

    private void UpdateFilterButtons()
    {
        var primary = (Color)Application.Current!.Resources["PrimaryColor"];
        foreach (var (button, name) in new[] { (FilterAllButton, "All"), (FilterFailedButton, "Failed"), (FilterSkippedButton, "Skipped"), (FilterPassedButton, "Passed") })
        {
            var selected = name == _filter;
            button.BackgroundColor = selected ? primary : Colors.Transparent;
            button.TextColor = selected ? Colors.White : primary;
            button.BorderColor = primary;
            button.BorderWidth = 1;
        }
    }

    private void ResetResults()
    {
        _allEntries.Clear();
        Entries.Clear();
        _passed = _failed = _skipped = 0;
        _pending = null;
        _pendingName = null;
        UpdateCounters();
    }

    private void UpdateCounters()
    {
        PassedCountLabel.Text = _passed.ToString();
        FailedCountLabel.Text = _failed.ToString();
        SkippedCountLabel.Text = _skipped.ToString();
        ElapsedLabel.Text = _stopwatch.Elapsed.TotalMinutes >= 1
            ? $"{(int)_stopwatch.Elapsed.TotalMinutes}m {_stopwatch.Elapsed.Seconds}s"
            : $"{_stopwatch.Elapsed.Seconds}s";
    }

    private async Task RunHeadless()
    {
        if (!TestHelpers.IsHeadlessRun(MauiProgram.Args))
        {
            return;
        }

        var (exitCode, summary) = await RunTests();

#if ANDROID
        // Finishing through the instrumentation gives `am instrument` the result; Environment.Exit crashed in RenderThread.
        if (Platforms.Android.TestRunnerInstrumentation.Current is { } instrumentation)
        {
            instrumentation.FinishRun(exitCode, summary);
            return;
        }
#endif

        Environment.Exit(exitCode);
    }

    /// <summary>
    /// Runs the tests and returns the runner's exit code (-1 if the runner itself failed, or a run was already
    /// in progress) and the summary lines it printed.
    /// </summary>
    private async Task<(int ExitCode, string Summary)> RunTests()
    {
        if (_cts != null)
        {
            return (-1, "A test run is already in progress.");
        }

        var summary = new StringBuilder();
        var inSummary = false;
        void CollectSummary(string line)
        {
            lock (summary)
            {
                inSummary |= line.Contains("=== TEST EXECUTION SUMMARY ===", StringComparison.Ordinal);
                if (inSummary)
                {
                    summary.AppendLine(line);
                }
            }
        }

        try
        {
            _cts = new CancellationTokenSource();
            RunTestsButton.IsEnabled = false;
            StopTestsButton.IsEnabled = true;
            BusyIndicator.IsVisible = true;
            ResultsLabel.Text = "Running tests...";
            ResetResults();
            _stopwatch = Stopwatch.StartNew();
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (_, _) => UpdateCounters();
            _timer.Start();

            var arguments = GetRunnerArguments(MauiProgram.Args);
            Console.WriteLine($"[test-runner] xunit args: {string.Join(" ", arguments)}");

            // A headless run reports through the console only. Posting a UI update per test line floods the main
            // thread and iOS's watchdog kills the app (0x8BADF00D) after a few thousand tests.
            var headless = TestHelpers.IsHeadlessRun(MauiProgram.Args);
            using var writer = new LineWriter(line =>
            {
                CollectSummary(line);
                if (!headless)
                {
                    Dispatcher.Dispatch(() => AppendLogLine(line));
                }
            });
            var exitCode = await Task.Run(() => TestRunner.RunAsync(arguments, writer, _cts.Token));

            Console.WriteLine($"[test-runner] exit code: {exitCode}");
            var cancelled = _cts.IsCancellationRequested;
            ResultsLabel.Text = cancelled ? "Test run stopped."
                : exitCode == 0 ? "✓ Test run complete: all passed."
                : $"✗ Test run complete: failures (exit code {exitCode}).";
            ResultsLabel.TextColor = cancelled ? Color.FromArgb("#B06000") : exitCode == 0 ? Color.FromArgb("#1E8E3E") : Color.FromArgb("#D93025");

            lock (summary)
            {
                return (exitCode, summary.ToString());
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"[test-runner] runner failed: {e}");
            ResultsLabel.Text = $"Test runner failed: {e.Message}";
            return (-1, $"Test runner failed: {e}");
        }
        finally
        {
            _timer?.Stop();
            _stopwatch.Stop();
            FlushPending();
            UpdateCounters();
            _cts?.Dispose();
            _cts = null;
            RunTestsButton.IsEnabled = true;
            StopTestsButton.IsEnabled = false;
            BusyIndicator.IsVisible = false;
            CurrentTestLabel.IsVisible = false;
        }
    }

    /// <summary>
    /// Translates the app's arguments into xUnit v3 console runner arguments (e.g. -class, -method, -filter).
    /// </summary>
    private static string[] GetRunnerArguments(string[] args)
    {
        const string resultPrefix = "--result=";

        var result = args.Where(a => a != "--headless" && !a.StartsWith(resultPrefix, StringComparison.Ordinal)).ToList();

        // Result files aren't supported by the in-app runner (see Realms.Tests.TestRunner); results go to the console.
        if (args.Any(a => a.StartsWith(resultPrefix, StringComparison.Ordinal)))
        {
            Console.WriteLine($"[test-runner] ignoring {resultPrefix}: result files are not supported, see the console output");
        }

        // One line per test, so a native crash in the middle of a run can be attributed to a test.
        if (!result.Contains("-reporter"))
        {
            result.AddRange(new[] { "-reporter", "verbose" });
        }

        // Console output goes to logcat, which doesn't render ANSI colors.
        result.Add("-noColor");

        return result.ToArray();
    }

    private void AppendLogLine(string line)
    {
        var match = TestLine.Match(line);
        if (!match.Success)
        {
            // Message and stack trace lines of a failure/skip belong to it; anything else is general runner output.
            if (_pending != null)
            {
                _pending.Detail = _pending.Detail.Length == 0 ? line.Trim() : _pending.Detail + "\n" + line.TrimEnd();
            }
            else if (!string.IsNullOrWhiteSpace(line))
            {
                AddEntry(new LogEntry(LogKind.Info, line.Trim()));
            }

            return;
        }

        var name = match.Groups["name"].Value;
        var time = match.Groups["time"].Value;
        switch (match.Groups["state"].Value)
        {
            case "STARTING":
                FlushPending();
                CurrentTestLabel.Text = "Running: " + name;
                CurrentTestLabel.IsVisible = true;
                break;
            case "FAIL":
                FlushPending();
                _pending = new LogEntry(LogKind.Failed, name);
                _pendingName = name;
                break;
            case "SKIP":
                FlushPending();
                _pending = new LogEntry(LogKind.Skipped, name);
                _pendingName = name;
                break;
            case "FINISHED":
            case "PASS":
                if (_pending != null && _pendingName == name)
                {
                    _pending.Time = time;
                    FlushPending();
                }
                else
                {
                    FlushPending();
                    AddEntry(new LogEntry(LogKind.Passed, name, time));
                }

                break;
        }
    }

    private void FlushPending()
    {
        if (_pending is { } entry)
        {
            _pending = null;
            _pendingName = null;
            AddEntry(entry);
        }
    }

    private void AddEntry(LogEntry entry)
    {
        switch (entry.Kind)
        {
            case LogKind.Passed: _passed++; break;
            case LogKind.Failed: _failed++; break;
            case LogKind.Skipped: _skipped++; break;
        }

        _allEntries.Add(entry);
        if (Matches(entry))
        {
            Entries.Add(entry);
            if (Entries.Count > MaxLogLines)
            {
                Entries.RemoveAt(0);
            }

            if (ScrollLogsToggle.IsToggled)
            {
                LogsView.ScrollTo(Entries.Count - 1, position: ScrollToPosition.End, animate: false);
            }
        }

        if (_allEntries.Count > MaxLogLines)
        {
            _allEntries.RemoveAt(0);
        }

        UpdateCounters();
    }

    /// <summary>
    /// Forwards the runner's output line by line to the console (logcat on Android) and to <c>onLine</c>.
    /// </summary>
    private sealed class LineWriter : TextWriter
    {
        private readonly Action<string> _onLine;
        private readonly StringBuilder _buffer = new();

        public LineWriter(Action<string> onLine)
        {
            _onLine = onLine;
        }

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            lock (_buffer)
            {
                if (value == '\n')
                {
                    FlushLine();
                }
                else if (value != '\r')
                {
                    _buffer.Append(value);
                }
            }
        }

        public override void Write(string? value)
        {
            if (value == null)
            {
                return;
            }

            lock (_buffer)
            {
                foreach (var c in value)
                {
                    Write(c);
                }
            }
        }

        public override void WriteLine(string? value)
        {
            lock (_buffer)
            {
                Write(value);
                FlushLine();
            }
        }

        protected override void Dispose(bool disposing)
        {
            lock (_buffer)
            {
                if (_buffer.Length > 0)
                {
                    FlushLine();
                }
            }

            base.Dispose(disposing);
        }

        private void FlushLine()
        {
            var line = _buffer.ToString();
            _buffer.Clear();
            Console.WriteLine(line);
            _onLine(line);
        }
    }
}
