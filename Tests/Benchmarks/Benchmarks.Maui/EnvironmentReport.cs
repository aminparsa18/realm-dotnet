using System.Runtime.InteropServices;
using System.Text;
using PerformanceTests.Comparison;

namespace Benchmarks.Maui;

/// <summary>Describes the device and its state, written before and after a run so that throttling or a low battery shows up next to the numbers.</summary>
public static class EnvironmentReport
{
    public static string Create()
    {
        var text = new StringBuilder();
        text.AppendLine(FormattableString.Invariant($"time_utc: {DateTimeOffset.UtcNow:O}"));
        text.AppendLine($"device: {DeviceInfo.Manufacturer} {DeviceInfo.Model} ({DeviceInfo.DeviceType})");
        text.AppendLine($"os: {DeviceInfo.Platform} {DeviceInfo.VersionString}");
        text.AppendLine($"runtime: {RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture}, {Environment.ProcessorCount} cores");
        text.AppendLine($"plugin_maui_realm_assembly: {typeof(Realms.Realm).Assembly.GetName().Version}");
        text.AppendLine($"sqlite_version: {SqliteSupport.Version()}");
        text.AppendLine($"battery: {Battery.Default.ChargeLevel:P0}, state {Battery.Default.State}, energy saver {Battery.Default.EnergySaverStatus}");
        text.AppendLine($"thermal_state: {ThermalState()}");
        return text.ToString();
    }

    /// <summary>Gets a value indicating whether the device is not thermally throttled (iOS: Nominal; Android: none or light).</summary>
    public static bool IsCool()
    {
#if IOS
        return Foundation.NSProcessInfo.ProcessInfo.ThermalState == Foundation.NSProcessInfoThermalState.Nominal;
#elif ANDROID
        return !OperatingSystem.IsAndroidVersionAtLeast(29)
            || Android.App.Application.Context.GetSystemService(Android.Content.Context.PowerService) is not Android.OS.PowerManager power
            || (int)power.CurrentThermalStatus <= 1;
#else
        return true;
#endif
    }

    public static string ThermalState()
    {
#if IOS
        var info = Foundation.NSProcessInfo.ProcessInfo;
        return $"{info.ThermalState} (low power mode: {info.LowPowerModeEnabled})";
#elif ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(29)
            && Android.App.Application.Context.GetSystemService(Android.Content.Context.PowerService) is Android.OS.PowerManager power)
        {
            return $"{power.CurrentThermalStatus} (power save mode: {power.IsPowerSaveMode})";
        }

        return "unknown";
#else
        return "unknown";
#endif
    }
}
