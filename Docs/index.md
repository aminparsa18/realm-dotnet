Plugin.Maui.Realm
=================

Plugin.Maui.Realm is a local object database for .NET MAUI apps, built on Realm Core. You define your data as `partial` C# classes that implement `IRealmObject`; a source generator writes the rest, and you query with LINQ.

The main types you will use are:

- [Realm](xref:Realms.Realm)
- [IRealmObject](xref:Realms.IRealmObject)
- [IEmbeddedObject](xref:Realms.IEmbeddedObject)
- [Transaction](xref:Realms.Transaction)

Helper types you may use are:

- [RealmConfiguration](xref:Realms.RealmConfiguration)

Querying and Sorting are provided on a [Realm](xref:Realms.Realm) using standard LINQ syntax including `Where` and `OrderBy`.
To see what is supported, refer to the [LINQ Support](linqsupport.md) page.

Documentation
-------------
The user guides are in the [Guides folder](https://github.com/aminparsa18/Plugin.Maui.Realm/tree/main/Guides) of the repository. The API reference is the one you are reading.

Source
------
Source is available [on Github](https://github.com/aminparsa18/Plugin.Maui.Realm).

Instructions on how to build from source are included in that repository's `README.md`.

Problem reports and Feature requests
------
The [github issue tracker](https://github.com/aminparsa18/Plugin.Maui.Realm/issues) can be used to report problems or make feature requests.
