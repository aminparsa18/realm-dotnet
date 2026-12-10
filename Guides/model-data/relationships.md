# Relationships - .NET SDK
Realm allows you to define explicit relationships between the types of
objects in a realm. A relationship is an object property that references
another Realm object rather than one of the primitive data types. You
define relationships by setting the property type to another Realm class.

> **IMPORTANT:**
> Realm model classes implement the `IRealmObject` or `IEmbeddedObject`
interface and must be declared `partial`. The source generator writes the
rest of the implementation.
>

Relationships are direct references to other objects in a realm, which
means that you don't need bridge tables or explicit joins to define a
relationship like you would in a relational database. Instead, you can
access related objects by reading and writing to the property that
defines the relationship. Realm reads related objects
lazily when you access them, so following a relationship is about as fast
as reading a regular property.

## Define a Relationship Property
There are three primary types of relationships between objects:

- [To-One Relationship](#to-one-relationship)
- [To-Many Relationship](#to-many-relationship)
- [Inverse Relationship](#inverse-relationship)

### To-One Relationship
A **to-one** relationship means that an object is related in a specific
way to no more than one other object. You define a to-one relationship
for an object type in its object schema by
specifying a property where the type is the related Realm object type.

> **EXAMPLE:**
> An application could use the following object schemas to indicate
that a Person may or may not own a single Dog by including it in its
`Dog` property. To-one relationship properties must be nullable:
>
> ```csharp
> public partial class Person : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial DateTimeOffset Birthdate { get; set; }
>     public partial Dog? Dog { get; set; }
> }
>
> public partial class Dog : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial int Age { get; set; }
>     public partial string Breed { get; set; }
>
>     public Dog()
>     {
>         Breed = String.Empty;
>     }
> }
>
> ```
>

To query a direct relationship, you can use LINQ syntax.
See the following example for how to query a one-to-one relationship:

```csharp
var fidosPerson = realm.All<Person>().FirstOrDefault(p => p.Dog == dog);

// You can also query by a property of the related object:
var puppyOwners = realm.All<Person>().Where(p => p.Dog!.Age < 2);

```

### To-Many Relationship
A **to-many** relationship means that an object is related in a specific
way to multiple objects. You define a to-many relationship for an object
type by specifying a property where the type is an `IList<T>` of the related
Realm object type. Define the `IList<T>` with only a getter. You do not need
to initialize it in the constructor, as Realm will generate a collection
instance the first time the property is accessed:

```csharp
// To add items to the IList<T>:
var person = new Person();
person.Dogs.Add(new Dog
{
    Name = "Caleb",
    Age = 7,
    Breed = "mutt"
});

```

> **EXAMPLE:**
> An application could use the following object schemas to indicate
that a Person may own multiple Dogs by including them in its `Dogs`
property:
>
> ```csharp
> public partial class Person : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial DateTimeOffset Birthdate { get; set; }
>     public partial IList<Dog> Dogs { get; }
> }
>
> public partial class Dog : IRealmObject
> {
>     [PrimaryKey]
>     [MapTo("_id")]
>     public partial ObjectId Id { get; set; }
>     public partial string Name { get; set; }
>     public partial int Age { get; set; }
>     public partial string Breed { get; set; }
>
>     public Dog()
>     {
>         Breed = String.Empty;
>     }
> }
>
> ```
>
> To see the to-many relationship of Person to Dog, you query for the
Person and get that person's Dogs:
>
> ```csharp
> var katie = realm.All<Person>()
>     .FirstOrDefault(p => p.Name == "Katie");
>
> var katiesDogs = katie?.Dogs;
>
> ```
>

### Inverse Relationship
An **inverse relationship** links an object back to any other objects that refer
to it in a defined to-one or to-many relationship. Relationship definitions are
unidirectional, so you must explicitly define a property in the object's model
as an inverse relationship.

For example, the to-many relationship "a User has many Items" does not
automatically create the inverse relationship "an Item belongs to one User". If you
don't specify the inverse relationship in the object model, you need to
run a separate query to look up the user that is assigned to a given item.

To define the inverse relationship, define a getter-only `IQueryable<T>` property
in your object model, where `T` is the source type of the relationship, and
then annotate this property with a
`[Backlink(sourceProperty)]`
attribute, where "sourceProperty" is the name of the property on the other
side of the relationship. The following example shows how to do this with the
"User has many Items" scenario:

```csharp
public partial class User : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }

    [Backlink(nameof(Item.Assignee))]
    public partial IQueryable<Item> Items { get; }

    public User()
    {
        Id = ObjectId.GenerateNewId();
    }
}

public partial class Item : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Text { get; set; }

    public partial User? Assignee { get; set; }

    public Item()
    {
        Id = ObjectId.GenerateNewId();
    }
}

```

In this example, note that:

- The Item object's `Assignee` property is a User object.
- The User object's `Items` property inverts the relationship and
refers to all Item objects that contain this specific User in their
`Assignee` property.

This, then, allows us to query the Item collection to get all Items assigned to
a specific User.

To filter on the objects in an inverse relationship (or in a to-many list),
use RQL, because LINQ queries can't look inside a collection property. The
following example shows how you could find all Users who have Items
that contain the word "oscillator":

```csharp
var oscillatorAssignees = realm.All<User>()
    .Filter("Items.Text CONTAINS 'oscillator'").ToList();

foreach (User u in oscillatorAssignees)
{
    Console.WriteLine(u.Name);
}

```

#### Many-to-Many Relationship
A **many-to-many** relationship is a to-many relationship whose targets can
be shared: a User has many ShoppingLists, and a ShoppingList can belong to
many Users. Model it as a to-many collection on one side and a `[Backlink]`
on the other:

```csharp
public partial class User : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }

    public partial IList<ShoppingList> ShoppingLists { get; }

    public User()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

public partial class ShoppingList : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }

    [Backlink(nameof(User.ShoppingLists))]
    public partial IQueryable<User> Owners { get; }

    public ShoppingList()
    {
        Id = ObjectId.GenerateNewId();
        Name = string.Empty;
    }
}

```

Adding the same ShoppingList to several users' `ShoppingLists` makes all of
them appear in its `Owners`. Removing it from a user's list, or deleting the
user, removes that user from `Owners`. Deleting the ShoppingList removes it
from every user's list:

```csharp
realm.Write(() =>
{
    var groceries = realm.Add(new ShoppingList { Name = "Groceries" });
    var ann = realm.Add(new User { Name = "Ann" });
    var bob = realm.Add(new User { Name = "Bob" });

    ann.ShoppingLists.Add(groceries);
    bob.ShoppingLists.Add(groceries);
});

var groceries = realm.All<ShoppingList>().First(l => l.Name == "Groceries");
var ownerCount = groceries.Owners.Count();                    // 2
var annCount = groceries.Owners.Count(u => u.Name == "Ann");  // 1

```

The backlink is a live query, so you can compose it with LINQ operators such as
`Where`, `Count` and `OrderBy`, and subscribe to it with
`SubscribeForNotifications`. As above, LINQ can't look inside collection
properties, so to filter ShoppingLists by their owners use RQL, which treats
the backlink like any other to-many property:

```csharp
var annsLists = realm.All<ShoppingList>().Filter("Owners.Name == 'Ann'");
var sharedLists = realm.All<ShoppingList>().Filter("Owners.@count > 1");

```

The source property can be a to-one link, an `IList<T>` (as above), an
`ISet<T>` or an `IDictionary<string, T?>`. With a dictionary, each user who
has the ShoppingList as a value appears in the backlink, whatever its key:

```csharp
public partial class User : IRealmObject
{
    // ...
    public partial IDictionary<string, ShoppingList?> ListsByCategory { get; }
}

public partial class ShoppingList : IRealmObject
{
    // ...
    [Backlink(nameof(User.ListsByCategory))]
    public partial IQueryable<User> CategorizedBy { get; }
}

```

Removing the key, or setting its value to `null`, removes the user from
`CategorizedBy`. Deleting the ShoppingList keeps its keys in every user's
dictionary, with `null` values.

## Summary
- A **relationship** is an object property that allows an object to
reference other objects of the same or another object type.
- To-one properties must be nullable; to-many properties are getter-only
`IList<T>` (or `ISet<T>` / `IDictionary<string, T?>`); inverse relationships
are getter-only `IQueryable<T>` with `[Backlink]`.
- Relationships are direct references. You can access related objects
directly through a relationship property without writing any type of join.
- Realm supports to-one, to-many, and inverse relationships.
