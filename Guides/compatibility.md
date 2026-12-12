# Platform and Framework Compatibility - .NET SDK
## Target Platforms
The SDK is a .NET MAUI library. The `Plugin.Maui.Realm` package targets `net10.0`, so it
can be used from MAUI apps that target .NET 10 or later.

The managed library runs on top of a native library (`realm-wrappers`), which
must be built for each platform and CPU architecture. The current package
contains these native builds:

|Platform|Status|
| --- | --- |
|Android|Supported on `arm64-v8a` and `x86_64` devices and emulators. The native libraries are built for API level 21 and later and are 16 KB page-size aligned. Other ABIs (`armeabi-v7a`, `x86`) are not included.|
|iOS|`arm64` devices and the simulator. The native library's deployment target is iOS 12.0.|
|Windows|Not available yet: no native build is included. A Windows build of an app that references the package reports warning `PMREALM001`.|
|Mac Catalyst|Not supported.|

Use your MAUI app's own minimum OS versions (`SupportedOSPlatformVersion`) as
long as they are at least the native minimums above.

## Language and Tooling Requirements
- **.NET 10 SDK or later**, with the MAUI workload for the platforms you target.
- **C# 13 or later.** Model properties are
[partial properties](model-data/define-object-model.md#create-an-object-model),
which C# 13 introduced. The source generator reports error RLM100 for older
language versions. Projects targeting .NET 10 use C# 14 by default.
- Models use the source generator style only: `partial` classes that implement
`IRealmObject` or `IEmbeddedObject`. There are no `RealmObject` /
`EmbeddedObject` base classes.

Any IDE that supports .NET MAUI development with the .NET 10 SDK works, for
example Visual Studio 2026, or Visual Studio Code or JetBrains Rider with the
MAUI tooling.

## Android Deployment
The `arm64-v8a` and `x86_64` native libraries are included, and .NET for Android
packages them automatically from the NuGet package. There is no props file to
import, and the package can be referenced from the app project or only from a
class library. Reference `Plugin.Maui.Realm` from every project that declares Realm models,
because the source generator comes with the package. On a device or emulator
with a different ABI (`armeabi-v7a`, `x86`), the first call into Realm throws a
`RealmException` that lists the supported ABIs and the likely causes, with the
original `DllNotFoundException` as its `InnerException`.

To avoid packaging an app for ABIs Realm can't run on, restrict the app in its
project file:

```xml
<PropertyGroup Condition="$(TargetFramework.Contains('-android'))">
  <RuntimeIdentifiers>android-arm64;android-x64</RuntimeIdentifiers>
</PropertyGroup>
```

Only `arm64-v8a` has been verified on a physical device; `x86_64` is packaged
but has not been run in an emulator.

## Trimming and NativeAOT
The `Plugin.Maui.Realm` library is marked trimmable and AOT-compatible (`IsTrimmable`,
`IsAotCompatible`) and builds without trim or AOT warnings. Source-generated
models need no extra configuration: Realm reaches each model's schema and
factory methods through the generated helper class, which is annotated so the
trimmer and the NativeAOT compiler keep it. You don't need `[Preserve]`,
`TrimmerRootAssembly` or linker descriptor files for your models.

|Configuration|Status|
| --- | --- |
|Android, default Release trimming (`TrimMode=partial`)|Verified on device.|
|Android, `TrimMode=full`|Verified on device.|
|Android, NativeAOT (`PublishAot=true`)|Verified on device.|
|iOS (trimming and NativeAOT)|Not verified yet.|
|Windows|Not verified: no native build is included yet.|

A few APIs depend on reflection and are not supported in trimmed or NativeAOT
apps:

- **The C# `dynamic` keyword** on Realm objects and lists (for example
  `dynamic person = obj; person.Name`). The compiler reports trim and AOT
  warnings at those call sites. Use the string-based `DynamicApi` instead
  (`obj.DynamicApi.Get<string>("Name")`), which is trim-safe; it is also what
  [migrations](model-data/change-an-object-model.md) use.
- **Reflection (string-path) data bindings.** Use compiled bindings; see
  [Data Binding](model-data/data-binding.md#data-binding-in-trimmed-and-nativeaot-apps).

## Limitations
The SDK has limits imposed to balance flexibility with performance. The SDK
throws an exception when a realm is opened with a schema that exceeds these
limits:

- Class names can't exceed 57 bytes in length.
- Property names can't exceed 63 bytes in length.

Use `[MapTo]` to give a class or property a shorter internal name (see
[Rename a Class](model-data/define-object-model.md#rename-a-class)).

In addition, for iOS apps, the total size of all open Realm files cannot be
larger than the amount of memory your application is allowed to map in iOS. This
varies per device, and depends on how fragmented the memory space on the device is.
If you need to store more data than is allowed, you can split your data into
multiple Realm files, open a realm only when needed, and close it when it is
no longer needed.
