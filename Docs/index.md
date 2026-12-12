---
_layout: landing
---

# Plugin.Maui.Realm

A local object database for .NET MAUI apps, built on [Realm Core](https://github.com/realm/realm-core). Define your data as `partial` C# classes that implement `IRealmObject`, let the source generator do the rest, and query with LINQ. Objects and query results are live and bind directly to MAUI controls.

```sh
dotnet add package Plugin.Maui.Realm
```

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

var realm = await Realm.GetInstanceAsync();
await realm.WriteAsync(() => realm.Add(new Item { Name = "Try Realm" }));
var open = realm.All<Item>().Where(i => !i.IsComplete);
```

Supported platforms: Android (`arm64-v8a`, `x86_64`) and iOS (`arm64` device and simulator). Windows has no native library yet.

## Where to go next

- [Quick start](../Guides/quick-start.md): define a model, open a realm, write and query.
- [Guides](../Guides/README.md): modelling, queries, notifications, encryption and more.
- [API reference](api/index.md): every public type and member.
- [Migrating from the Realm package](../Guides/migrating-from-realm.md): moving an existing app over.
- [Changelog](../CHANGELOG.md)
- [Source and issues on GitHub](https://github.com/aminparsa18/Plugin.Maui.Realm)

This is a community-maintained fork of [realm-dotnet](https://github.com/realm/realm-dotnet). It is not affiliated with or endorsed by MongoDB.
