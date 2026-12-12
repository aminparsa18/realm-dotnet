namespace Benchmarks.Maui;

public static class MauiProgram
{
    public static string[] Args { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the folder results are written to. On Android that is the app's external files folder, which <c>adb pull</c> can read
    /// even from a release build (the internal folder is only reachable for debuggable apps).
    /// </summary>
    public static string ResultsRoot
    {
        get
        {
#if ANDROID
            var root = Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath ?? FileSystem.AppDataDirectory;
#elif IOS
            var root = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
#else
            var root = FileSystem.AppDataDirectory;
#endif
            return Path.Combine(root, "benchmarks");
        }
    }

    public static MauiApp CreateMauiApp(params string[] args)
    {
        Args = args;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        return builder.Build();
    }
}
