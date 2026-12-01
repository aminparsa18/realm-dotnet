# Configure & Open a Realm - .NET SDK
A **realm** is a set of related objects that conform to a pre-defined
schema. Realms may contain more than one type of data as long as a
schema exists for each type.

Every realm stores data in a separate realm file that contains a binary
encoding of each object in the realm.

## Realm Files
Realm stores a binary encoded version of every object and type in a
realm in a single `.realm` file. The file is located at the path that
you define in the
`RealmConfiguration`
object when you open the realm, or in the default path if you do not
specify a path.

The default realm file is named `default.realm` and is stored in the folder
returned by `Environment.GetFolderPath(Environment.SpecialFolder.Personal)`:

- **Android:** the app's private files folder (`/data/data/<package>/files`).
- **iOS:** the app's `Documents` folder. Files there are included in iCloud
and device backups.
- **Windows:** the current user's Documents folder.

A relative path passed to `RealmConfiguration` is resolved against the same
folder. To store the file elsewhere (for example, MAUI's
`FileSystem.AppDataDirectory`), pass an absolute path:

```csharp
var config = new RealmConfiguration(
    Path.Combine(FileSystem.AppDataDirectory, "my.realm"));
```

> **TIP:**
> Realm reclaims unused space in the file automatically. If your app needs
stricter control of the file size, see
[Reduce Realm File Size](compact-realm.md).
>

### Auxiliary Realm Files
Realm creates additional files for each realm:

- **realm files**, suffixed with "realm", e.g. default.realm:
contain object data.
- **lock files**, suffixed with "lock", e.g. default.realm.lock:
keep track of which versions of data in a realm are
actively in use. This prevents realm from reclaiming storage space
that is still used by a client application.
- **note files**, suffixed with "note", e.g. default.realm.note:
enable inter-thread and inter-process notifications.
- **management folder**, suffixed with "management", e.g. default.realm.management:
internal state management.

Deleting these files while a realm is open can corrupt data.
For more information about deleting `.realm` or auxiliary files, see
[Delete a Realm](delete-a-realm.md).

## Open a Realm
The following sections describe how to open a realm file for local
use.

### Local Realms
When opening a local realm, pass a
`RealmConfiguration`
object to either `GetInstanceAsync()` or `GetInstance()`. The following example
creates a `RealmConfiguration` object with a local file path, sets the
`IsReadOnly` property to `true`, and then opens a local realm with that
configuration information. A read-only realm must already exist:

```csharp
var config = new RealmConfiguration(Path.Combine(pathToDb, "my.realm"))
{
    IsReadOnly = true,
};

try
{
    var localRealm = Realm.GetInstance(config);
}
catch (RealmFileAccessErrorException ex)
{
    Console.WriteLine($"Error opening the realm file: {ex.Message}");
}

```

Opening a realm with `GetInstance()` runs any pending
[migration](../model-data/change-an-object-model.md) on the calling thread.
`GetInstanceAsync()` runs it on a background thread, so prefer it when opening
a realm on the UI thread may take a while.

### In-Memory Realms
With an
`InMemoryConfiguration`
object, you can create a realm that runs entirely in memory (that is, without
the data written to disk.) The following example shows how to do this:

```csharp
var config = new InMemoryConfiguration("some-identifier");
var realm = Realm.GetInstance(config);

```

In-memory realms might still use disk space if memory is running low, but all
files created by an in-memory realm will be deleted when the realm is
closed. When creating an in-memory realm, the identifier must be unique to all
realms, including both in-memory and persisted realms.

> **IMPORTANT:**
> When an in-memory realm is disposed or garbage-collected, the data is lost.
To keep an in-memory realm "alive" throughout your app's execution, be sure
to hold a reference to realm.
>

## Scoping the Realm
The realm instance implements `IDisposable` to ensure native resources are
freed up. You should dispose of a realm object immediately after use, especially
on background threads. The simplest way to do this is by declaring the realm
object with a `using` statement, or wrapping the code that interacts with a
realm in a `using (...)` statement:

```csharp
var config = new RealmConfiguration(pathToDb);
using (var realm = Realm.GetInstance(config))
{
    var allItems = realm.All<Item>();
}

```

If you require a realm object to be shared outside of a single method, be sure
to manage its state by calling the
`Dispose()` method:

```csharp
realm.Dispose();

```

> **NOTE:**
> Disposing of a realm invalidates all objects and collections obtained from
that instance. In a MAUI app it's common to keep one realm open on the UI
thread for as long as its objects are data-bound, and to dispose of the
short-lived instances you open on background threads.
>

## Class Subsets
By default, all model classes (`IRealmObject` and `IEmbeddedObject`) in loaded
assemblies are stored in a realm. In some
scenarios, you may want to limit the classes that get stored, which you can do
with the
`Schema`
property of the `RealmConfiguration` object. The following code demonstrates
how you specify two classes you want stored in the realm (see also
[Omit Classes from your Realm Schema](../model-data/define-object-model.md#omit-classes-from-your-realm-schema)):

```csharp
var config = new RealmConfiguration()
{
    Schema = new Type[]
    {
        typeof(AClassWorthStoring),
        typeof(AnotherClassWorthStoring)
    }
};

```
