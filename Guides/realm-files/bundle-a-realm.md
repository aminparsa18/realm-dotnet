# Bundle Realm Files - .NET SDK
You might want to seed your app with some initial data that will be available
to users on the first launch. To do this, you:

1. Create a realm file that contains only the data you want to ship.
2. Add that file to your MAUI app as a raw asset.
3. On first launch, copy the asset to the app's data folder and open it.

## Create a Realm File for Bundling
1. In a project with the same data models as your production app (for example,
a debug-only page or command in the app itself), open an existing realm with the
data you wish to bundle, or create a new one and add the data.
2. Use the `WriteCopy()` method to make a compacted copy of the realm to a new
location and/or name. The destination file must not already exist:

```csharp
// Open the realm that holds the seed data
using var realm = Realm.GetInstance("seed.realm");

// Create a RealmConfiguration for the *copy*
var bundledConfig = new RealmConfiguration("bundled.realm");

// Make sure the file doesn't already exist
Realm.DeleteRealm(bundledConfig);

// Copy the realm
realm.WriteCopy(bundledConfig);

// Want to know where the copy is?
var locationOfCopy = bundledConfig.DatabasePath;

```

3. Copy `bundled.realm` off the device or emulator. On Android, for a debug
build: `adb exec-out run-as <package> cat files/bundled.realm > bundled.realm`.
You can also share the file from the app.

> **NOTE:**
> Non-encrypted realm files are cross-platform compatible, so the same file
works on Android, iOS, and Windows. The models in the seeding project must match
the app's models, including the schema version.
>

## Bundle a Realm File in Your MAUI App
Copy `bundled.realm` into your app project's `Resources/Raw` folder. Files in
that folder are included as `MauiAsset` items by the default MAUI project
template, so no extra project configuration is needed.

## Open a Realm from a Bundled Realm File
On startup, copy the asset to the realm's location if no realm file exists yet
(typically only on the first launch), and then open the realm:

```csharp
var config = new RealmConfiguration(
    Path.Combine(FileSystem.AppDataDirectory, "app.realm"));

// Extract and copy the realm on first launch
if (!File.Exists(config.DatabasePath))
{
    await using var bundledDbStream = await FileSystem.OpenAppPackageFileAsync("bundled.realm");
    await using var databaseFile = File.Create(config.DatabasePath);
    await bundledDbStream.CopyToAsync(databaseFile);
}

// Open the Realm:
var realm = await Realm.GetInstanceAsync(config);

```
