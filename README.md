<picture>
    <source srcset="./media/logo-dark.svg" media="(prefers-color-scheme: dark)" alt="realm">
    <img src="./media/logo.svg" alt="realm">
</picture>

# Realm for .NET MAUI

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
|iOS|Simulator only (device builds not yet included)|
|Windows|Not yet: no native build|

See [Platform and Framework Compatibility](Guides/compatibility.md) for details.

## Getting Started

The library is not published to NuGet yet. Do not install the `Realm` package
from nuget.org: that is the original upstream SDK.

See [Install the .NET SDK](Guides/install.md) to reference the library from
source, then the [Quick Start](Guides/quick-start.md).

## Documentation

- [User guides](Guides/README.md)
- API reference: generate it with DocFX as described in [Docs/Readme.md](Docs/Readme.md).

## Building from Source

Prerequisites:

* .NET 10 SDK or later with the MAUI workload (the test and example apps target .NET 11).
* For Android: the Android NDK.
* For iOS: Xcode and CMake.

Steps:

1. Clone with submodules: `git clone --recurse-submodules <repo-url>`.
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
