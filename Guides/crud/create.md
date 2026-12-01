# Create Data - .NET SDK
## Create a Realm Object
All writes, including creating objects, must happen inside a
[write transaction](write-transactions.md).

The examples on this page use the `Item` model from [Read Data](read.md).

The following code shows two ways to create a new Realm object. In the
first example, we create the object first and then add it to the realm inside
`WriteAsync()`. In the second example, we create the object inside the
`WriteAsync()` block, which returns the managed object so we can keep working
with it.

```csharp
var testItem = new Item
{
    Name = "Do this thing",
    Assignee = "Aimee"
};

await realm.WriteAsync(() =>
{
    realm.Add(testItem);
});

// Or

var testItem2 = await realm.WriteAsync(() =>
{
    return realm.Add(new Item
    {
        Name = "Do this thing, too",
        Assignee = "Satya"
    });
});

```

`Realm.Add()` returns the managed instance. When you pass an unmanaged object,
the same instance becomes managed, so `testItem` above can be used directly
after the write.

## Upsert a Realm Object
An upsert inserts an object, or updates it if an object with the same primary
key already exists. The match is made on the primary key, so the type must
have a `[PrimaryKey]` property for an existing object to be found.

To upsert, call `Add()` with the optional `update` parameter set to `true`.
In this example, we create a new `Item` with a unique `Id`. We then add an
item with the same `Id` but a different `Name`. Because `update` is `true`,
the existing object is updated with the new name.

```csharp
var id = ObjectId.GenerateNewId();

var item1 = new Item
{
    Id = id,
    Name = "Defibrillate the Master Oscillator",
    Assignee = "Aimee"
};

// No Item with this Id exists yet, so item1 is added.
await realm.WriteAsync(() =>
{
    realm.Add(item1, update: true);
});

var item2 = new Item
{
    Id = id,
    Name = "Fluxify the Turbo Encabulator",
    Assignee = "Aimee"
};

// An Item with this Id already exists, so because `update` is true,
// its properties are overwritten with the values from item2.
await realm.WriteAsync(() =>
{
    realm.Add(item2, update: true);
});
// item1 now has a Name of "Fluxify the Turbo Encabulator"
// and no second Item was added.

```

Without `update: true`, adding an object whose primary key already exists
throws a `RealmDuplicatePrimaryKeyValueException`.
