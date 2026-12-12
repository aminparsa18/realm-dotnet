using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Benchmarks.Maui;

// The fixed name lets `adb shell am start -n io.realm.mauibenchmarks/io.realm.mauibenchmarks.MainActivity` find the activity.
[Activity(Name = "io.realm.mauibenchmarks.MainActivity", Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // Runner arguments come in as a single string extra: adb shell am start -n ... --es args "--headless --filter *Bulk*".
        // They are read before the base class creates the MAUI window, which is when the arguments are used.
        var args = Intent?.GetStringExtra("args");
        if (!string.IsNullOrWhiteSpace(args))
        {
            MauiProgram.Args = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        base.OnCreate(savedInstanceState);
    }
}
