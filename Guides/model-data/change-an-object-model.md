# Change an Object Model - .NET SDK
## Overview
A **migration** transforms an existing realm and its objects from its
current Realm Schema version to a newer one.
Application data models typically change over time to accommodate new
requirements and features. Migrations give you the flexibility to
automatically update the data already stored on a device when a user
upgrades your app to a newer version.

Consider the following example, in which we have a Realm object
called "Person":

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FullName { get; set; }
    public partial int Age { get; set; }
}

```

Suppose we now want to split up the `FullName` property into two separate
properties, `FirstName` and `LastName`:

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FirstName { get; set; }
    public partial string LastName { get; set; }
    public partial int Age { get; set; }
}

```

At this point, there is a mismatch between the model and any saved data, and
a `RealmMigrationNeededException` is thrown when you try to open the realm
without bumping the schema version.

## Schema Version
The **schema version** identifies the state of a Realm Schema at some point in time. Realm tracks the schema
version of each realm and uses it to map the objects in each realm
to the correct schema.

Schema versions are integers (`SchemaVersion`, a `ulong`) that you set
in the realm configuration when you open a realm. If the app does not
specify a version number when it opens a realm, the realm defaults to
version `0`.

> **IMPORTANT:**
> Migrations must update a realm to a
higher schema version. Realm throws an exception if the app
opens a realm with a schema version that is lower than
the realm's current version, or if the specified schema version is the
same as the realm's current version but the object schemas differ.
>

## Migrate a Schema
The following examples demonstrate how to add, delete, and modify
properties in a schema. First, make the required schema change. Then,
create a corresponding migration function to move data from the original schema
to the updated schema.

> **NOTE:**
> Assume that each schema change in this example occurs after
an application has used each version for some amount of time. New
schema version numbers only apply once you open the realm
with an updated schema and explicitly specify the new version
number, so in order to get to version 3, you would first need to
open the app with versions 1 and 2.
>

A realm using schema version `1` has a `Person` object type:

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FirstName { get; set; }
    public partial int Age { get; set; }
}

```

## Add a Property
Schema version `2` adds a `LastName` property to the
original Person schema:

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FirstName { get; set; }
    public partial string LastName { get; set; }
    public partial int Age { get; set; }
}

```

## Delete a Property
Schema version `3` uses a combined
`FullName` property instead of the separate `FirstName` and
`LastName` property in the original Person schema:

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FullName { get; set; }
    public partial int Age { get; set; }
}

```

## Modify a Property Type or Rename a Property
Schema version `4` replaces the `Age` property with a `Birthday`
property of type `DateTimeOffset`:

```csharp
public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string FullName { get; set; }
    public partial DateTimeOffset Birthday { get; set; }
}

```

## Migration Functions
> **TIP:**
> When developing or debugging your application, you may prefer to delete
the realm instead of migrating it. Use the
`ShouldDeleteIfMigrationNeeded`
flag to delete the database automatically when a schema mismatch would
require a migration.
>
> Never release an app to production with this flag set to `true`.
>

Adding and removing properties is handled automatically once you raise the
schema version; you only need a migration callback when existing data has to be
transformed. In the callback, `migration.OldRealm` is a dynamic view of the data
before the migration (use the string-based `DynamicApi`, because the old
properties no longer exist on your C# class) and `migration.NewRealm` uses
your current model classes.

To migrate the realm to conform to the updated `Person` schema,
set the realm's schema version to
`4` and define a migration function to set the value of
`FullName` based on the existing `FirstName` and `LastName`
properties and the value of `Birthday` based on `Age`:

```csharp
var config = new RealmConfiguration
{
    SchemaVersion = 4,
    MigrationCallback = (migration, oldSchemaVersion) =>
    {
        // Adding LastName (1 -> 2) and removing properties happen
        // automatically; the callback only moves data.
        foreach (var newPerson in migration.NewRealm.All<Person>())
        {
            // Find the same object in the old realm by its primary key.
            var oldPerson = migration.OldRealm.DynamicApi.Find("Person", newPerson.Id)!;

            // Version 1 or 2 -> 3: replace FirstName (and LastName) with FullName.
            // LastName doesn't exist in version 1.
            if (oldSchemaVersion < 3)
            {
                var firstName = oldPerson.DynamicApi.Get<string>("FirstName");
                newPerson.FullName = oldSchemaVersion < 2
                    ? firstName
                    : $"{firstName} {oldPerson.DynamicApi.Get<string>("LastName")}";
            }

            // Version 3 -> 4: replace Age with Birthday.
            if (oldSchemaVersion < 4)
            {
                var birthYear = DateTimeOffset.UtcNow.Year - oldPerson.DynamicApi.Get<int>("Age");
                newPerson.Birthday = new DateTimeOffset(birthYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
            }
        }
    }
};

var realm = Realm.GetInstance(config);

```

To rename a property without losing its data, use `RenameProperty` instead of
copying values:

```csharp
MigrationCallback = (migration, oldSchemaVersion) =>
{
    if (oldSchemaVersion < 5)
    {
        // Keeps the stored values; the C# class now has Nickname instead of Alias.
        migration.RenameProperty(nameof(Person), "Alias", nameof(Person.Nickname));
    }
};

```

## Convert Linked Objects to Embedded Objects
You can change a class from `IRealmObject` to `IEmbeddedObject` without writing
a migration function. Raise the schema version and Realm converts the existing
data when it opens the realm:

```csharp
// Before (schema version 0): Address is a regular object that Person links to.
public partial class Address : IRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }

    public partial string? Street { get; set; }
}

// After (schema version 1): Address is embedded in its parent.
public partial class Address : IEmbeddedObject
{
    public partial string? Street { get; set; }
}

var config = new RealmConfiguration
{
    SchemaVersion = 1,
};

```

An embedded object belongs to exactly one parent and cannot exist without one,
so the conversion enforces that for data that was linked more freely:

- **An object linked from more than one place is copied.** Each parent gets its
  own copy, and later changes to one copy don't affect the others. The total
  number of objects can therefore grow.
- **An object that nothing links to is deleted.** To keep one, link it from a
  parent before you ship the upgrade.
- **The primary key must go.** Embedded objects cannot have a primary key, so
  remove `[PrimaryKey]` from the class.

The `Migration_ToEmbedded_DuplicatesObjects` and
`Migration_ToEmbedded_DeletesOrphans` tests in `MigrationTests` show both cases
with no migration callback. Back up the realm file before shipping a
conversion on data you can't regenerate, because the deletion of orphans cannot
be undone.
