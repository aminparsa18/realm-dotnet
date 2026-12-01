# Read Data - .NET SDK
You can read back the data that you have stored in Realm by finding,
filtering, and sorting objects.

## Read from Realm
You read from a realm with LINQ queries.

> **NOTE:**
> The examples on the CRUD pages use the data model of a project
management app that has two Realm object types: `Project`
and `Item`. A `Project` has zero or more `Items`:
>
> ```csharp
> public partial class Item : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial string? Assignee { get; set; }
>     public partial bool IsComplete { get; set; }
>     public partial int Priority { get; set; }
>     public partial int ProgressMinutes { get; set; }
>
>     public Item()
>     {
>         Id = ObjectId.GenerateNewId();
>     }
> }
>
> public partial class Project : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial IList<Item> Items { get; }
>
>     public Project()
>     {
>         Id = ObjectId.GenerateNewId();
>     }
> }
>
> ```
>

## Query All Objects of a Given Type
To read all objects of a certain type in a realm, call `realm.All<T>()`, where `T`
is the Realm object type. You can then use the returned results collection to further
filter and sort the results.

> **EXAMPLE:**
> In order to access all Projects and Items, use
the following syntax:
>
> ```csharp
> var projects = realm.All<Project>();
> var items = realm.All<Item>();
>
> ```
>

## Find a Specific Object by Primary Key
You can find a specific object by its primary key using the
`Find()` method. It returns `null` if no object has that primary key.
The following example finds a single Project:

```csharp
var myProject = realm.Find<Project>(projectId);

```
