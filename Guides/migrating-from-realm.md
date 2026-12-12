# Migrating from the Realm Package - .NET SDK
`Plugin.Maui.Realm` is a fork of the original `Realm` package (realm-dotnet
20.1.0) that is reshaped for .NET MAUI. The namespace is still `Realms` and the
`Realm` class is unchanged, so most call sites keep compiling. The differences
below are the ones that need work in an existing app.

The fork builds on Realm Core 20.1.2, the Core of `Realm` 20.1.0. Back up your
Realm files before you open them with it for the first time.

## Swap the Package
Remove `Realm` and add `Plugin.Maui.Realm` in every project that references it.
Both packages define the same types in the same namespace, so a project must
reference only one of them, directly or through another package.

```bash
dotnet remove package Realm
dotnet add package Plugin.Maui.Realm
```

## Models
Models use the source generator style only. There are no `RealmObject` or
`EmbeddedObject` base classes and no Fody weaver, so remove `FodyWeavers.xml`
and any reference to `Realm.Fody`.

```csharp
// Before
public class Item : RealmObject
{
    [PrimaryKey]
    public ObjectId Id { get; set; }
    public string Name { get; set; }
}

// After
public partial class Item : IRealmObject
{
    [PrimaryKey]
    public partial ObjectId Id { get; set; }
    public partial string Name { get; set; }
}
```

- Declare the class `partial` and implement `IRealmObject` (or `IEmbeddedObject`
  for embedded objects).
- Declare every persisted property as a `partial` property. Partial properties
  cannot have initializers, so assign defaults in a constructor. The build
  reports the problem with an `RLM` error code; see
  [Troubleshooting](troubleshooting.md).
- Partial properties need C# 13 or later, which is the default for .NET 10.

## Types
- `ObjectId` is `Realms.ObjectId`. The package no longer depends on
  `MongoDB.Bson`, so remove `using MongoDB.Bson;`. The 12-byte layout is
  unchanged.
- Decimal properties are `decimal`. `Decimal128` is gone.
- Realm objects are not BSON-serializable. Use System.Text.Json to serialize
  them.

## Removed Features
- Atlas Device Sync and everything else related to App Services. The original
  `Realm` package removed these in 20.0.
- Target frameworks other than `net10.0`, and the platforms Xamarin, Unity,
  UWP, Avalonia, tvOS and Mac Catalyst.
- Windows has no native library in the package yet. See
  [Platform and Framework Compatibility](compatibility.md).

## Queries
LINQ support is the original one with fixes. See
[LINQ support](../Docs/linqsupport.md) for the operators that are supported and
the few that are not.
