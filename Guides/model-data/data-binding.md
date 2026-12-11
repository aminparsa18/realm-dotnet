# Data Binding - .NET SDK
In .NET MAUI apps, data binding updates the UI when an underlying object or
collection changes, and updates the object when the user edits a bound control.

Realm objects and collections are live and update
automatically to reflect data changes. Realm objects implement
[INotifyPropertyChanged](https://learn.microsoft.com/en-us/dotnet/api/system.componentmodel.inotifypropertychanged)
and Realm collections implement
[INotifyCollectionChanged](https://learn.microsoft.com/en-us/dotnet/api/system.collections.specialized.inotifycollectionchanged),
so when you bind live collections and objects to your UI, the UI updates
whenever the data changes, including changes made on other threads.

> **NOTE:**
> Notifications are delivered on the thread the realm was opened on. Open the
realm you bind to on the UI thread.
>

## Data Binding Examples
The following code snippets show both the C# and XAML for three typical
data-binding use cases. They all use the following Realm objects:

```csharp
public partial class Employee : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string EmployeeId { get; set; }

    public partial string Name { get; set; }

    public partial IList<Item> Items { get; }

    public Employee()
    {
        Id = ObjectId.GenerateNewId();
    }
}

public partial class Item : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Summary { get; set; }

    public partial bool IsComplete { get; set; }

    public Item()
    {
        Id = ObjectId.GenerateNewId();
    }
}

```

> **NOTE:**
> Because Realm collections are live, you should not call `ToList()` when
binding a collection of Realm objects. Doing so copies the current results
into a plain `List<T>`, which no longer updates when the data changes.
>

### Binding to a Single Realm Object
In the following example, we create a public property of type `Employee`.
Elsewhere in our class, we query our realm for the `Employee` with an
`EmployeeId` of "123":

```csharp
public Employee? Employee123 { get; }
...
Employee123 = realm.All<Employee>()
    .FirstOrDefault(e => e.EmployeeId == "123");

```

In our XAML, we bind the Employee's `Name` property to a `Label` control's
`Text` property:

```xml
<Label Text="{Binding Employee123.Name}" />

```

### Binding to a Realm Collection
There are two types of collections we can bind to. First, we can bind to a
query result. In this code example, we create a public
`IEnumerable<Employee>` property and set it to all of the `Employee` objects
in the realm:

```csharp
public IEnumerable<Employee> Employees { get; }
...
Employees = realm.All<Employee>();

```

In the associated XAML file, we bind a `CollectionView` to `Employees`
to show a list of all employees. In this case, we're listing
each employee's `EmployeeId` value:

```xml
<CollectionView ItemsSource="{Binding Employees}">
    <CollectionView.ItemTemplate>
        <DataTemplate>
            <Label Text="{Binding EmployeeId}" />
        </DataTemplate>
    </CollectionView.ItemTemplate>
</CollectionView>

```

We can also bind to a *collection property* of a Realm object. In this example,
we bind to the incomplete items in the `Items` list of a specific `Employee`.
The `Items` property on the `Employee` class is of type `IList<Item>`.

```csharp
public IEnumerable<Item> IncompleteItems { get; }
...
IncompleteItems = Employee123!.Items
    .AsRealmQueryable()
    .Where(i => !i.IsComplete);

```

> **NOTE:**
> We call `AsRealmQueryable()` because we are filtering the collection;
it turns the list into a live Realm query. If we want to show all of the
items in the `Items` list, we can bind to `Employee123.Items` directly.
>

The XAML implementation is similar to the example above:

```xml
<CollectionView ItemsSource="{Binding IncompleteItems}">
    <CollectionView.ItemTemplate>
        <DataTemplate>
            <Label Text="{Binding Summary}" />
        </DataTemplate>
    </CollectionView.ItemTemplate>
</CollectionView>

```

## Two-Way Binding
Bindings work *in both directions*: if a bound control changes a property of a
managed Realm object, the setter writes to the realm. Every write must happen
inside a [write transaction](../crud/write-transactions.md). What happens when
no transaction is open depends on the kind of binding:

- **Compiled bindings** (`x:DataType` set on the page or template) call the
  property setter directly, so the setter throws unless a transaction is open.
  MAUI catches exceptions thrown by a binding's setter, so the edit is lost
  without any error reaching your code.
- **Reflection bindings** (a string path without `x:DataType`) go through the
  object's `IReflectableType` implementation, and Realm wraps the setter in
  `realm.Write()` when no transaction is open. Each edit is committed
  immediately. The `PropertyChanged` notification for the property being set
  is raised after that write commits, so it never reports the previous value
  while the binding is still pushing the new one. Setting the value several
  times in a row does not loop.

For explicit control, open a transaction for the duration of the edit (and
commit or roll it back when the user saves or cancels), or bind the control to a
ViewModel property and write to the object yourself inside `realm.Write()`.
Prefer this over relying on the automatic write, because compiled bindings are
the ones that work in trimmed and NativeAOT apps.

## Computed Properties
A property that is calculated from persisted properties, such as a full name
built from a first and last name, isn't stored in the realm, so Realm doesn't
know that it changed when one of its inputs does. Tell it by overriding the
generated `OnPropertyChanged` partial method and raising the change for the
computed property with `RaisePropertyChanged`:

```csharp
public partial class Person : IRealmObject
{
    public partial string Name { get; set; }

    public partial string Surname { get; set; }

    // Not persisted: a property with accessor bodies is ignored by Realm.
    public string FullName
    {
        get => $"{Name} {Surname}";
        set
        {
            var parts = value.Split(' ', 2);

            void Apply()
            {
                Name = parts[0];
                Surname = parts.Length > 1 ? parts[1] : string.Empty;
            }

            // A managed object can only be changed inside a write transaction.
            // Open one unless the object is unmanaged or one is already open.
            if (Realm is { IsInTransaction: false } realm)
            {
                realm.Write(Apply);
            }
            else
            {
                Apply();
            }
        }
    }

    partial void OnPropertyChanged(string? propertyName)
    {
        if (propertyName is nameof(Name) or nameof(Surname))
        {
            RaisePropertyChanged(nameof(FullName));
        }
    }
}

```

With this, a `Label` bound to `FullName` updates when either `Name` or
`Surname` changes, including changes made on other threads. The setter above
commits each edit as it happens, like a reflection binding does. If you want
the user to save or cancel an edit, leave the setter without the `Write` and
open the transaction yourself, as described in
[Two-Way Binding](#two-way-binding).

### Ignored Properties
A property marked `[Ignored]` is not stored, and Realm doesn't touch it: it
behaves like any other C# property, so changing it does not raise
`PropertyChanged`. If a control bound to it should update, write the setter
yourself and call `RaisePropertyChanged`, which is available inside the model
class:

```csharp
public partial class Person : IRealmObject
{
    public partial string Name { get; set; }

    private Image? _thumbnail;

    // In-memory only; not stored in the realm.
    [Ignored]
    public Image? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (!ReferenceEquals(_thumbnail, value))
            {
                _thumbnail = value;
                RaisePropertyChanged();
            }
        }
    }
}

```

`RaisePropertyChanged` uses the name of the calling property by default. Call
it from a setter or another method, not from `OnPropertyChanged`, which it
calls itself.

## Data Binding in Trimmed and NativeAOT Apps
Release builds of MAUI apps are trimmed. Use compiled bindings (`x:DataType`)
for Realm objects and collections: they don't use reflection, so trimming
doesn't affect them. Reflection bindings look up properties by name at run
time; MAUI reports trim warnings for them, and members the trimmer removed can't
be bound. See [Trimming and NativeAOT](../compatibility.md#trimming-and-nativeaot).

## Data Binding and MVVM
When building a .NET MAUI app using the
[MVVM](https://learn.microsoft.com/en-us/dotnet/architecture/maui/mvvm)
pattern, ViewModels typically implement
[INotifyPropertyChanged](https://learn.microsoft.com/en-us/dotnet/api/system.componentmodel.inotifypropertychanged)
so that the View updates when ViewModel properties change.

When you bind UI elements to a Realm object, this notification happens
automatically, which greatly simplifies your ViewModel code. You can also bind
a UI element to a live query. For example, if you bind a `CollectionView`
to a query that returns all `Product` objects, the list updates automatically
when a product is added, changed, or removed from the realm. You do not need
to raise any change notifications yourself:

```csharp
// Somewhere in your ViewModel
AllProducts = realm.All<Product>();
```

```xml
<!-- Somewhere in your View -->
<CollectionView ItemsSource="{Binding AllProducts}" />
```

For a complete MAUI example, see the `QuickJournal` app in `examples/QuickJournal`.
