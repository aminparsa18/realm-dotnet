# Quick Start - .NET SDK
This Quick Start shows the basics of using Realm in a .NET MAUI app: defining a
model, opening a realm, writing and querying data, and reacting to changes.

## Install Realm
Add the SDK to your MAUI app as described in [Install the .NET SDK](install.md).
Then add the following line to the top of your source files:

```csharp
using Realms;
```

## Define Your Object Model
Your application's object model defines the data that you can store within
Realm. A model is a `partial` class that implements `IRealmObject`, and every
persisted property is a `partial` property. The source generator writes the
rest of the implementation.

The following code defines an `Item` model. `Id` is the primary key; it is
assigned in the constructor because partial properties can't have initializers.
`Name` is required (non-nullable) and `Assignee` is optional (nullable):

```csharp
public partial class Item : IRealmObject
{
    [PrimaryKey]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }

    public partial string? Assignee { get; set; }

    public partial bool IsComplete { get; set; }

    public partial int Priority { get; set; }

    public Item()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

```

For more about models, see [Object Models](model-data/define-object-model.md).

## Open a Realm
Open a realm with `Realm.GetInstanceAsync()` (or `Realm.GetInstance()`). Without
a configuration, Realm opens `default.realm` in the app's data folder and
includes every model class in your app:

```csharp
var realm = await Realm.GetInstanceAsync();

```

To choose the file name or location, pass a `RealmConfiguration`:

```csharp
var config = new RealmConfiguration("items.realm");
var realm = await Realm.GetInstanceAsync(config);

```

A realm instance can only be used on the thread that opened it. In a MAUI app,
open it on the UI thread and keep it for as long as its objects are bound to the
UI. For more information, see [Configure & Open a Realm](realm-files/realms.md)
and [Threading](crud/threading.md).

## Create, Update, and Delete Objects
All writes must happen in a [write transaction](crud/write-transactions.md).
`WriteAsync()` runs the code you pass in a transaction and commits it:

```csharp
// Create
var item = new Item { Name = "Do this thing", Assignee = "Aimee" };
await realm.WriteAsync(() =>
{
    realm.Add(item);
});

// Or create the object inside the transaction and get it back
var item2 = await realm.WriteAsync(() =>
{
    return realm.Add(new Item { Name = "Do this thing, too", Assignee = "Satya" });
});

// Update: change properties of a managed object inside a transaction
await realm.WriteAsync(() =>
{
    item.IsComplete = true;
    item.Priority = 5;
});

// Delete one object, or all objects of a type
await realm.WriteAsync(() =>
{
    realm.Remove(item2);
});

await realm.WriteAsync(() =>
{
    realm.RemoveAll<Item>();
});

```

To insert or update an object by its primary key in one call, use
`realm.Add(obj, update: true)`. The following pages cover each of these topics
in more detail:

- [Create](crud/create.md)
- [Update](crud/update.md)
- [Delete](crud/delete.md)

## Find, Filter, and Sort Objects
Query objects with LINQ, or with the string-based Realm Query Language (RQL)
through `Filter()`. Results are live and lazily evaluated.

```csharp
// All Items
var allItems = realm.All<Item>();

// Filter with LINQ...
var openItems = realm.All<Item>().Where(i => !i.IsComplete);

// ...or with RQL
var aimeesItems = realm.All<Item>().Filter("Assignee == $0", "Aimee");

// Sort
var byPriority = realm.All<Item>().OrderByDescending(i => i.Priority);

// Find one object by its primary key
var found = realm.Find<Item>(item.Id);

```

For details on querying, filtering, and sorting, see
[Filter and Sort Data](crud/filter.md).

## Watch for Changes
Realm objects and collections are live: they update automatically, and you can
bind them directly to MAUI controls (see [Data Binding](model-data/data-binding.md)).
To run your own code when data changes, subscribe for notifications:

```csharp
// Notified when any data in the realm changes.
realm.RealmChanged += (sender, eventArgs) =>
{
    // "sender" is the realm that has changed.
};

// Notified with details when the results of a query change.
var token = realm.All<Item>().SubscribeForNotifications((sender, changes) =>
{
    if (changes == null)
    {
        // The first callback, with the initial results.
        return;
    }

    foreach (var i in changes.InsertedIndices)
    {
        Console.WriteLine($"New item: {sender[i].Name}");
    }
});

// Dispose of the token to stop receiving notifications.
token.Dispose();

```

You can also subscribe to changes on individual objects. For more information,
refer to [React to Changes](react-to-changes.md).
