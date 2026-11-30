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

using System.Text;
using Realms.Tests;

namespace Tests.Maui;

public partial class MainPage : ContentPage
{
    private const int MaxLogLines = 500;

    public MainPage()
    {
        InitializeComponent();

        _ = RunHeadless();
    }

    private void OnRunTestsClicked(object sender, EventArgs e)
    {
        _ = RunTests();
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
        if (!RunTestsButton.IsEnabled)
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
            RunTestsButton.IsEnabled = false;
            BusyIndicator.IsVisible = true;
            ResultsLabel.Text = "Running tests...";
            LogsStack.Children.Clear();

            var arguments = GetRunnerArguments(MauiProgram.Args);
            Console.WriteLine($"[test-runner] xunit args: {string.Join(" ", arguments)}");

            using var writer = new LineWriter(line =>
            {
                CollectSummary(line);
                Dispatcher.Dispatch(() => AppendLogLine(line));
            });
            var exitCode = await Task.Run(() => TestRunner.RunAsync(arguments, writer));

            Console.WriteLine($"[test-runner] exit code: {exitCode}");
            ResultsLabel.Text = exitCode == 0 ? "Test run complete: all passed." : $"Test run complete: failures (exit code {exitCode}).";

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
            RunTestsButton.IsEnabled = true;
            BusyIndicator.IsVisible = false;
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
        LogsStack.Children.Add(new Label { Text = line, FontSize = 12 });
        while (LogsStack.Children.Count > MaxLogLines)
        {
            LogsStack.Children.RemoveAt(0);
        }

        if (ScrollLogsToggle.IsToggled)
        {
            _ = LogsScrollView.ScrollToAsync(0, 999999, false);
        }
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
