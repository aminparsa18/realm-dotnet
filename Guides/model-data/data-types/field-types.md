# Field Types - .NET SDK
## Overview
The .NET SDK supports two categories of data types:

- .NET types
- Realm-specific types

## .NET Types
Realm supports the following .NET data types and their
nullable counterparts:

- `bool`
- `byte`
- `short`
- `int`
- `long`
- `char`
- `float`
- `double`
- `decimal`
- `string`
- `byte[]`
- `DateTimeOffset` (note: Realm converts `DateTimeOffset` values to UTC before storing in the database and does not store the timezone information. See [Issue #1835](https://github.com/realm/realm-dotnet/issues/1835) for more information.)
- `Guid`

`DateTime` is not supported; use `DateTimeOffset` instead. The source
generator reports an error for `DateTime` properties.

> **NOTE:**
> The `byte`, `char`, `short`, `int`, and `long` types are all stored
as 64-bit integer values within Realm.
>

### Using Decimal Values
Use the .NET `decimal` type for decimal properties. Realm stores decimals as
128-bit IEEE 754 decimal values, which can represent every .NET `decimal`
value, so no precision or range is lost when you write and read a `decimal`.

```csharp
public partial class MyClassWithDecimals : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial decimal VeryPreciseNumber { get; set; }

    // Nullable decimals are supported, too
    public partial decimal? MaybeDecimal { get; set; }

    public MyClassWithDecimals()
    {
        Id = ObjectId.GenerateNewId();
    }
}

```

```csharp
realm.Write(() =>
{
    myInstance.VeryPreciseNumber = 1.234567890123456789M;
});

```

### Using Enums
Realm doesn't persist properties of an enum type directly. Persist the
underlying integer instead, and expose the enum through a property that is not
persisted. A property is only persisted when it is declared `partial`, so the
enum property below is a plain computed property:

```csharp
public enum Status
{
    Unknown = 0,
    Active = 1,
    Archived = 2,
}

public partial class Project : IRealmObject
{
    // Persisted: Realm stores the integer value.
    public partial int StatusRaw { get; set; }

    // Not persisted: converts the stored integer.
    public Status Status
    {
        get => (Status)StatusRaw;
        set => StatusRaw = (int)value;
    }

    // Raise PropertyChanged for the enum when the stored value changes,
    // so that bindings to Status update.
    partial void OnPropertyChanged(string? propertyName)
    {
        if (propertyName == nameof(StatusRaw))
        {
            RaisePropertyChanged(nameof(Status));
        }
    }
}

```

Query through the persisted property, because the enum property isn't stored:

```csharp
var active = (int)Status.Active;
var activeProjects = realm.All<Project>().Where(p => p.StatusRaw == active);
var archived = realm.All<Project>().Filter("StatusRaw == $0", (int)Status.Archived);

```

> **IMPORTANT:**
> The file stores the numbers, not the names. Give every enum member an
explicit value and never renumber or reuse the value of an existing member:
existing data would silently change meaning. Adding new members with new values
needs no migration. If you do have to change what stored values mean, update
`StatusRaw` in a [migration](../change-an-object-model.md).
>

## Realm-Specific Types
### ObjectId
`Realms.ObjectId` is a 12-byte unique identifier with the same layout as a
BSON ObjectId: a 4-byte timestamp followed by random and counter bytes. Create
a new value with `ObjectId.GenerateNewId()`, or parse one from its 24-character
hex string with `ObjectId.Parse()`.

### Guid and ObjectId Properties
`ObjectId` is a 12-byte unique value, while the built-in .NET type `Guid` is a
16-byte universally unique value. Both types are indexable, and either can be
used as a [primary key](../define-object-model.md#primary-key).

### Objects, Collections, and Other Types
A Realm object can also contain:

- Other Realm objects (`IRealmObject`), as
[relationships](../relationships.md)
- [Embedded objects](embedded-objects.md) (`IEmbeddedObject`)
- [Lists](lists.md) (`IList<T>`)
- [Sets](sets.md) (`ISet<T>`)
- [Dictionaries](dictionaries.md) (`IDictionary<string, T>`)
- Backlinks (`IQueryable<T>` with `[Backlink]`), see
[Inverse Relationship](../relationships.md#inverse-relationship)
- [RealmInteger](realm-integer.md)
- [RealmValue](realm-value.md)
