using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Benchmarks.Maui.Model;

/// <summary>The job and filters picked in the UI, kept between launches with <see cref="Preferences"/>.</summary>
public sealed class BenchmarkConfig : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string SelectedJob
    {
        get => Preferences.Get(nameof(SelectedJob), "Default job");
        set => Set(value);
    }

    public string? Filters
    {
        get => Preferences.Get(nameof(Filters), string.Empty);
        set => Set(value);
    }

    private void Set(string? value, [CallerMemberName] string propertyName = "")
    {
        Preferences.Set(propertyName, value ?? string.Empty);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
