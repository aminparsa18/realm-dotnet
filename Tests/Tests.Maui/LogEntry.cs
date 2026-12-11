namespace Tests.Maui;

public enum LogKind
{
    Passed,
    Failed,
    Skipped,
    Info,
}

/// <summary>
/// One row of the results list: a finished test, or a line of runner output that isn't tied to a test.
/// </summary>
public sealed class LogEntry
{
    private static readonly Color PassColor = Color.FromArgb("#1E8E3E");
    private static readonly Color FailColor = Color.FromArgb("#D93025");
    private static readonly Color SkipColor = Color.FromArgb("#B06000");
    private static readonly Color InfoColor = Color.FromArgb("#5F6368");

    public LogEntry(LogKind kind, string fullName, string time = "", string detail = "")
    {
        Kind = kind;
        Time = time;
        Detail = detail;

        if (kind == LogKind.Info)
        {
            Title = fullName;
            Subtitle = string.Empty;
        }
        else
        {
            var split = fullName.LastIndexOf('.');
            Title = split < 0 ? fullName : fullName[(split + 1)..];
            Subtitle = split < 0 ? string.Empty : fullName[..split];
        }
    }

    public LogKind Kind { get; }

    public string Title { get; }

    /// <summary>Gets the test's class, with its namespace.</summary>
    public string Subtitle { get; }

    public string Time { get; set; }

    public string Detail { get; set; }

    public bool HasSubtitle => Subtitle.Length > 0;

    public bool HasDetail => Detail.Length > 0;

    public string Icon => Kind switch
    {
        LogKind.Passed => "✓",
        LogKind.Failed => "✗",
        LogKind.Skipped => "⊘",
        _ => "ℹ",
    };

    public Color Color => Kind switch
    {
        LogKind.Passed => PassColor,
        LogKind.Failed => FailColor,
        LogKind.Skipped => SkipColor,
        _ => InfoColor,
    };

    public Color TitleColor => Kind == LogKind.Passed ? Colors.Black : Color;

    public FontAttributes TitleAttributes => Kind is LogKind.Failed or LogKind.Skipped ? FontAttributes.Bold : FontAttributes.None;
}
