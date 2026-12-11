# React to Changes - .NET SDK
All Realm objects are **live objects**, which means they
automatically update whenever they're modified. Realm emits a
notification event whenever any property
changes.

Realm's notification system allows you to watch for and react to changes in your
data, independent of the writes that caused the changes. To observe changes, you
create a notification handler for a realm, a
managed collection, or a Realm object
that you want to watch. You can then add your specific app logic related to the
change.

> **NOTE:**
> To show live data in MAUI controls, you often don't need to handle
notifications yourself: bind the objects and collections directly. See
[Data Binding](model-data/data-binding.md).
>

Realm emits three kinds of notifications:

- Realm notifications whenever a specific realm commits a write transaction.
- Collection notifications whenever a managed collection changes,
  such as inserts, updates, and deletes of objects in the collection.
- Object notifications whenever a specific Realm object changes.

> **NOTE:**
> Notifications are delivered when the realm refreshes. On the UI thread (or any
thread with a `SynchronizationContext`), this happens automatically. On a
background thread, call `Realm.Refresh()` to advance the realm and deliver
pending notifications. In a MAUI app, subscribe on the UI thread. See
[Refreshing Realms](crud/threading.md#refreshing-realms).
>

> **IMPORTANT:**
> Don't let exceptions escape a notification handler (`RealmChanged`,
`PropertyChanged`, `CollectionChanged`, or a `SubscribeForNotifications` /
`SubscribeForKeyNotifications` callback); catch and handle them inside the
handler. If one does escape, Realm still delivers the rest of that
notification (other callbacks, collections, objects and properties; as with any
.NET event, handlers added to the same event after the throwing one are
skipped), then rethrows the exception, with its original stack trace, on the thread's
`SynchronizationContext` (or the thread pool if there is none). It surfaces as an
ordinary unhandled exception, which by default ends the app. It is not thrown to
the code that caused the notification, such as `Realm.Refresh()` or `Write()`.
>

## Register a Realm Change Listener
You can register a notification handler on an entire realm.
Realm invokes the notification handler whenever any write
transaction on that realm is committed.

The handler receives no specific information about the change. This is useful
when you want to know that there has been a change but do not need to know
specifically what change has occurred.

For example, you could refresh a "last updated" indicator whenever anything in
the realm changes:

```csharp
private void OnRealmChanged(Realm sender, EventArgs eventArgs)
{
    // "sender" is the realm that has changed.
    // ... update UI ...
}

realm.RealmChanged += OnRealmChanged;

```

## Watch for Collection Changes
You can watch for changes on a query result and on a collection property of an
object.

There are two ways to be notified about changes to a collection: register a
notification handler on the collection with `SubscribeForNotifications`, or
handle the
[CollectionChanged](https://learn.microsoft.com/en-us/dotnet/api/system.collections.specialized.inotifycollectionchanged.collectionchanged)
event.

The collection can be a query result (like `realm.All<Person>()`) or a
collection property on a Realm object (like `dog.Owners`, where `Owners` is an
`IList<Person>`). Sets and dictionaries support `SubscribeForNotifications` too.

The handler receives a description of changes made to the collection since the
last notification. Unlike realm-wide notifications, collection notifications
contain detailed information about the change and provide the information you need
to manage a list or other view that represents the collection in the UI.

Realm emits an initial notification when a subscription is added. After the
initial notification, Realm delivers notifications asynchronously whenever a
write transaction adds, modifies, or removes objects in the collection.

### Notification ChangeSets
The notification contains a `ChangeSet` with these properties:

- `DeletedIndices` is an `int[]` that contains the indices of the
  objects that were deleted.
- `InsertedIndices` is an `int[]` that contains the indices of the
  objects that were inserted.
- `ModifiedIndices` is an `int[]` that contains the *old* indices of
  the objects that were modified. These indices indicate the position
  of the modified objects in the original collection before any
  deletions or insertions occurred.
- `NewModifiedIndices` is an `int[]` that represents the same entries
  as the `ModifiedIndices` property, but the indices represent the new
  locations in the collection after all changes have been accounted
  for.
- `Moves` is an array of `ChangeSet.Move` structs that contain the
  previous (`From`) and new (`To`) index of each object moved within the
  collection.
- `IsCleared` is `true` when the collection has been cleared, for example
  by calling `Clear()` on a list.

> **IMPORTANT:**
> In collection notification handlers, always apply changes
> in the following order:
>
> 1. deletions
> 2. insertions
> 3. modifications
>
> Handling insertions before deletions may result in unexpected behavior.
>

> **NOTE:**
> Notifications are delivered after a change has been committed, so the deleted
objects are already gone. `DeletedIndices` are positions in the collection as it
was *before* the change; they don't give you access to the deleted objects, and
Realm doesn't provide an "about to be deleted" callback or a view of the
previous version. The `CollectionChanged` event behaves the same way: a
`Remove` action reports the position of the removed items, but its `OldItems`
are placeholders, not usable objects. If you need data from an object after it
is deleted (for example to update a view model), keep your own copy of that
data, such as the primary key or the values you display, and use the deleted
indices to find the matching entries.
>

### Get Notified of All Collection Changes
To subscribe to collection notifications, call the `SubscribeForNotifications`
method. It returns a subscription token; dispose of it to stop receiving
notifications. Keep a reference to the token for as long as you want
notifications. The token keeps the collection alive, so holding the token is
enough.

```csharp
// Watch for collection notifications.
var subscriptionToken = realm.All<Dog>()
    .SubscribeForNotifications((sender, changes) =>
    {
        if (changes == null)
        {
            // This is the case when the notification is called
            // for the first time. "sender" holds the initial results.
            return;
        }

        // Handle individual changes
        foreach (var i in changes.DeletedIndices)
        {
            // ... handle deletions ...
        }

        foreach (var i in changes.InsertedIndices)
        {
            // ... handle insertions ...
        }

        foreach (var i in changes.NewModifiedIndices)
        {
            // ... handle modifications ...
        }

        if (changes.IsCleared)
        {
            // A special case if the collection has been cleared.
        }
    });

```

### Limit Notifications
By default, a collection notification fires for changes to the collection and
to the properties of its objects, including up to four levels of nested objects.
To narrow this, pass a `KeyPathsCollection` to `SubscribeForNotifications`:

```csharp
var query = realm.All<Person>();
KeyPathsCollection kpc;

// Use one of these equivalent declarations to
// specify the properties you want to monitor for changes:

kpc = KeyPathsCollection.Of("Email", "Name");
kpc = new List<KeyPath> { "Email", "Name" };
kpc = KeyPathsCollection.Of<Person>(p => p.Email, p => p.Name);

// To get all notifications for top-level properties
// and 4 nested levels of properties (the default),
// use the `Full` static value:

kpc = KeyPathsCollection.Full;

// To receive notifications for changes to the
// collection only and none of the properties,
// use the `Shallow` static value:

kpc = KeyPathsCollection.Shallow;

var token = query.SubscribeForNotifications(notificationCallback, kpc);

```

### Unregister a Collection Listener
To unregister a `SubscribeForNotifications` handler, call `Dispose` on the token:

```csharp
var token = realm.All<Dog>()
    .SubscribeForNotifications((sender, changes) =>
    {
        // etc.
    });

// When you no longer want to receive notifications:
token.Dispose();

```

### Handle the CollectionChanged Event
Every Realm collection implements `INotifyCollectionChanged`, which allows you
to use a collection directly in data-binding scenarios. Because collections implement
`INotifyCollectionChanged`, another approach to monitoring collection changes
is to handle the `CollectionChanged` event and check its
[NotifyCollectionChangedAction](https://learn.microsoft.com/en-us/dotnet/api/system.collections.specialized.notifycollectionchangedaction).

> **IMPORTANT:**
> The `CollectionChanged` event handler does not provide the same level of
> detail about changes as `SubscribeForNotifications` does.
>

Each call to `realm.All<T>()` or `AsRealmCollection()` on a new query returns a
new collection instance, and the handler is attached to that instance. Store the
collection in a field so that you can unsubscribe from the same instance later.

> **IMPORTANT:**
> Attaching a handler does not keep the collection alive. If nothing else
references the collection, the garbage collector can collect it, and the handler
silently stops being called. Don't write
`realm.All<Dog>().AsRealmCollection().CollectionChanged += handler` without
keeping the collection in a field. A collection that is bound to the UI is kept
alive by its binding.
>

```csharp
private IRealmCollection<Dog> _dogs = null!;
private IRealmCollection<Person> _gracieOwners = null!;

private void Subscribe()
{
    // Subscribe to a query
    _dogs = realm.All<Dog>().AsRealmCollection();
    _dogs.CollectionChanged += HandleCollectionChanged;

    // Subscribe to a collection property
    _gracieOwners = gracie.Owners.AsRealmCollection();
    _gracieOwners.CollectionChanged += HandleCollectionChanged;
}

private void HandleCollectionChanged(object? sender,
    NotifyCollectionChangedEventArgs e)
{
    // Use e.Action to get the
    // NotifyCollectionChangedAction type.
    if (e.Action == NotifyCollectionChangedAction.Add)
    {
        // etc.
    }
}

```

### When the Owning Object Is Deleted
A list, set or dictionary property belongs to its parent object. If you delete
the parent while you are watching the collection, the collection becomes
invalid. You get one final notification: `CollectionChanged` is raised with
`NotifyCollectionChangedAction.Reset`, and the sender's `IsValid` is `false`.
Stop using the collection after that, and unsubscribe from the event or dispose
the notification token.

```csharp
var friends = person.Friends.AsRealmCollection();

void OnFriendsChanged(object? sender, NotifyCollectionChangedEventArgs e)
{
    if (sender is IRealmCollection<Person> { IsValid: false })
    {
        // The owning Person was deleted: this is the last notification.
        friends.CollectionChanged -= OnFriendsChanged;
        return;
    }

    // etc.
}

friends.CollectionChanged += OnFriendsChanged;

```

A `SubscribeForNotifications` callback is also called one last time with an
invalid sender in this case, so check `sender.IsValid` there too.

## Register an Object Change Listener
Realm objects implement `INotifyPropertyChanged`. Handle `PropertyChanged` to be
notified when any of an object's properties change. The event arguments contain
the name of the changed property, so you can read the new value.

> **NOTE:**
> The same lifetime rule applies as for collections: attaching a handler does
not keep the object alive. Keep a reference to the object for as long as you
want the notifications, or they stop when it is garbage collected.
>

```csharp
var artist = realm.All<Person>()
    .First(p => p.Name == "Elvis Presley");

void OnArtistChanged(object? sender, PropertyChangedEventArgs eventArgs)
{
    if (eventArgs.PropertyName == nameof(Person.Name))
    {
        Debug.WriteLine($"Name is now {artist.Name}");
    }
}

artist.PropertyChanged += OnArtistChanged;

realm.Write(() =>
{
    artist.Name = "Elvis Costello";
});

```

## Unregister a Change Listener
When you no longer want to receive notifications, remove the handler from the
same realm, collection instance, or object you added it to:

```csharp
// Realm listener
realm.RealmChanged -= OnRealmChanged;

// Collection listeners (the stored instances from above)
_dogs.CollectionChanged -= HandleCollectionChanged;
_gracieOwners.CollectionChanged -= HandleCollectionChanged;

// Object listener
artist.PropertyChanged -= OnArtistChanged;

```

## Change Notification Limits
Changes in nested objects deeper than four levels down do not trigger
change notifications.

If you have a data structure where you need to listen for changes five
levels down or deeper, workarounds include:

- Refactor the schema to reduce nesting.
- Add something like "pull-to-refresh" to enable users to manually refresh data.
