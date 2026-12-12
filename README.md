<picture>
    <source srcset="./media/logo-dark.svg" media="(prefers-color-scheme: dark)" alt="realm">
    <img src="./media/logo.svg" alt="realm">
</picture>

# Plugin.Maui.Realm

[![NuGet](https://img.shields.io/nuget/v/Plugin.Maui.Realm.svg)](https://www.nuget.org/packages/Plugin.Maui.Realm)

A local object database for .NET MAUI apps, built on [Realm Core](https://github.com/realm/realm-core).

This is a community-maintained fork of [realm-dotnet](https://github.com/realm/realm-dotnet),
which MongoDB deprecated in September 2024. It is reshaped as a **local-only,
MAUI-only** library: Atlas Device Sync, the Fody weaver, the `RealmObject` base
classes, the MongoDB.Bson dependency, and support for Xamarin, Unity, UWP and
Avalonia have been removed. It is not affiliated with or endorsed by MongoDB.

## Features

* **Objects, not tables:** define your data as `partial` C# classes; a source
  generator implements them. No ORM or mapping layer.
* **Live data:** objects and query results update automatically and implement
  `INotifyPropertyChanged` / `INotifyCollectionChanged`, so you can bind them
  directly to MAUI controls.
* **Queries:** use LINQ, or the Realm Query Language for aggregates, subqueries,
  and backlinks.
* **Relationships, embedded objects, lists, sets, dictionaries, mixed values,
  full-text search, and geospatial queries.**
* **Encryption, migrations, and change notifications.**

```csharp
public partial class Item : IRealmObject
{
    [PrimaryKey]
    public partial ObjectId Id { get; set; }
    public partial string Name { get; set; }
    public partial bool IsComplete { get; set; }

    public Item()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

var realm = await Realm.GetInstanceAsync();
await realm.WriteAsync(() => realm.Add(new Item { Name = "Try Realm" }));
var open = realm.All<Item>().Where(i => !i.IsComplete);
```

## Platform Support

The library targets `net10.0` and requires C# 13 or later.

|Platform|Status|
| --- | --- |
|Android|`arm64-v8a`, `x86_64`|
|iOS|`arm64` device and simulator|
|Windows|Not yet: no native build. A Windows build of an app that references the package reports warning `PMREALM001`.|
|Mac Catalyst|Not supported|

See [Platform and Framework Compatibility](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/compatibility.html) for details.

## Getting Started

Install the package in your MAUI app project, and in every project that declares Realm models:

```bash
dotnet add package Plugin.Maui.Realm
```

The package includes the source generator and the native library for each supported platform.
The API lives in the `Realms` namespace, as in the original SDK:

```csharp
using Realms;
```

Then follow the [Quick Start](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/quick-start.html). Coming from the original `Realm` package?
Read [Migrating from the Realm package](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/migrating-from-realm.html) first. Do not install both
packages in the same project.

## Documentation

Full documentation: **[https://aminparsa18.github.io/Plugin.Maui.Realm/](https://aminparsa18.github.io/Plugin.Maui.Realm/)**

- [User guides](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/README.html)
- [API reference](https://aminparsa18.github.io/Plugin.Maui.Realm/api/)
- [Changelog](https://aminparsa18.github.io/Plugin.Maui.Realm/CHANGELOG.html)

To build the site yourself, see [Docs/Readme.md](Docs/Readme.md).

## Building from Source

Prerequisites:

* .NET 10 SDK or later with the MAUI workload (the test and example apps target .NET 11).
* For Android: the Android NDK.
* For iOS: Xcode and CMake.

Steps:

1. Clone with submodules: `git clone --recurse-submodules https://github.com/aminparsa18/Plugin.Maui.Realm.git`.
1. Build the Android native libraries as described in [`wrappers/README.md`](wrappers/README.md):
   `./wrappers/build-android.sh --ARCH=arm64-v8a --configuration=Release` and
   `./wrappers/build-android.sh --ARCH=x86_64 --configuration=Release`.
1. Build the library: `dotnet build Realm/Realm/Realm.csproj`.

### Running the Tests

- Source generator tests run without native code:
  `dotnet test --project Tests/SourceGenerators/Realm.SourceGenerator.Tests`.
- The main test suite (`Tests/Realm.Tests`) needs the native library, so it runs on a
  device through the `Tests/Tests.Maui` app. On Android:

  ```bash
  dotnet build Tests/Tests.Maui/Tests.Maui.csproj -f net11.0-android -c Release -t:Install
  adb shell am instrument -w io.realm.mauitests/.TestRunner
  ```

  Results are printed when the run ends; per-test output goes to logcat under the `DOTNET` tag.

## Examples

* [QuickJournal](examples/QuickJournal): a small journaling MAUI app that uses Realm with MVVM and data binding.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

This fork, Realm .NET, and [Realm Core](https://github.com/realm/realm-core) are published
under the [Apache License 2.0](LICENSE). Realm is a trademark of MongoDB, Inc.
