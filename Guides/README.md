# User Guides for Realm SDK for .NET MAUI
Use this SDK to store data locally in .NET MAUI apps for Android and iOS. Realm
is an object database: you define your data as C# classes and work with live
objects instead of tables and rows.

These docs provide short, example-driven explanations of how to work with the
SDK.

> **TIP:** See the [Quick Start](quick-start.md) to integrate
> Realm into your app and get started.
>

## Get Started
- [Install the .NET SDK](install.md): add the NuGet package, or reference the source.
- [Migrating from the Realm package](migrating-from-realm.md): moving an existing app from the original `Realm` package.
- [Quick Start](quick-start.md): define a model, open a realm, and read and write data.
- [Platform and Framework Compatibility](compatibility.md): supported platforms, .NET and C# versions.

## Define Your Data
Define models as `partial` C# classes with `partial` properties; the source
generator does the rest.

- [Model Data](model-data.md): object models, data types, relationships,
  migrations, and data binding.

## Configure & Open a Database
Choose where the database file lives, encrypt it, ship it with initial data, and
keep its size in check.

- [Work with Realm Files](realm-files.md)

## Read and Write Data
Create, read, update, and delete objects, and build queries with LINQ or the
Realm Query Language (RQL).

- [CRUD](crud.md): write transactions, create, read, filter and sort, update,
  delete, and threading.
- [Realm Query Language](realm-query-language.md): the full RQL reference.
- [LINQ Support](linq-support.md): the supported LINQ operators and predicates.

## React to Changes
Live objects mean that your data is always up to date. Bind objects and
collections to your UI, or register listeners to run your own logic.

- [React to Changes](react-to-changes.md)
- [Data Binding](model-data/data-binding.md)

## Diagnose Problems
- [Logging](logging.md)
- [Troubleshooting](troubleshooting.md)

## Recommended Reading
### .NET API Reference
The API reference is at
[aminparsa18.github.io/Plugin.Maui.Realm/api](https://aminparsa18.github.io/Plugin.Maui.Realm/api/).
To build it yourself, see [Docs/Readme.md](https://github.com/aminparsa18/Plugin.Maui.Realm/blob/main/Docs/Readme.md).

### Example Project
[QuickJournal](https://github.com/aminparsa18/Plugin.Maui.Realm/tree/main/examples/QuickJournal) is a small MAUI journaling app that uses
the SDK with data binding and MVVM.
