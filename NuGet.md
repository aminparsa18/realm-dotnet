# Plugin.Maui.Realm

A local object database for .NET MAUI apps, built on [Realm Core](https://github.com/realm/realm-core).

This is a community-maintained, MAUI-only fork of [realm-dotnet](https://github.com/realm/realm-dotnet),
which MongoDB deprecated in September 2024. It is **local-only**: Atlas Device Sync, the Fody weaver, the
`RealmObject` base classes, the MongoDB.Bson dependency, and support for Xamarin, Unity, UWP and Avalonia
have been removed. It is not affiliated with or endorsed by MongoDB.

## Supported platforms

| Platform | Status |
| --- | --- |
| Android | `arm64-v8a`, `x86_64` |
| iOS | `arm64` device and simulator |
| Windows | Not yet: the package has no native library for it |

The library targets `net10.0` and needs C# 13 or later.

## Features

* **Objects, not tables:** define your data as `partial` C# classes; a source generator implements them.
* **Live data:** objects and query results update automatically and implement `INotifyPropertyChanged` /
  `INotifyCollectionChanged`, so you can bind them directly to MAUI controls.
* **Queries:** LINQ, or the Realm Query Language for aggregates, subqueries and backlinks.
* **Relationships, embedded objects, lists, sets, dictionaries, mixed values, full-text search and geospatial queries.**
* **Encryption, migrations and change notifications.**

## Getting started

Install the package in your MAUI app, and in every project that declares Realm models:

```bash
dotnet add package Plugin.Maui.Realm
```

Define a model with a `partial` class that implements `IRealmObject`. The source generator, which ships in the
package, writes the rest:

```csharp
using Realms;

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
```

Open a realm, write, and query:

```csharp
var realm = await Realm.GetInstanceAsync();

await realm.WriteAsync(() => realm.Add(new Item { Name = "Try Realm" }));

var open = realm.All<Item>().Where(i => !i.IsComplete);
```

The API lives in the `Realms` namespace, as in the original SDK. If you are moving from the `Realm` package,
see [Migrating from the Realm package](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/migrating-from-realm.html).
Do not install both packages in the same project.

## Documentation

* [Documentation site](https://aminparsa18.github.io/Plugin.Maui.Realm/)
* [User guides](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/README.html)
* [API reference](https://aminparsa18.github.io/Plugin.Maui.Realm/api/)
* [Platform and Framework Compatibility](https://aminparsa18.github.io/Plugin.Maui.Realm/guides/compatibility.html)
* [Changelog](https://aminparsa18.github.io/Plugin.Maui.Realm/CHANGELOG.html)

## Getting help

Report bugs and request features on the [issue tracker](https://github.com/aminparsa18/Plugin.Maui.Realm/issues).
Include the package version, a full log, and a project that shows the problem.

## License

Apache License 2.0. Realm is a trademark of MongoDB, Inc.
