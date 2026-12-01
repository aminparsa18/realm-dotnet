# Update Data - .NET SDK
To update an object, change its properties inside a
[write transaction](write-transactions.md). Managed objects are live, so the
change is saved when the transaction commits; you do not call `Add()` again.

## Modify an Object
The following example shows how to modify an existing object. In this example,
we are updating the `Name` and `Age` properties of a `Dog` object:

```csharp
var dog = realm.All<Dog>().First();
await realm.WriteAsync(() =>
{
    dog.Name = "Wolfie";
    dog.Age += 1;
});

```

### Upserts
An upsert allows you to create or modify an object without knowing
if it already exists. For more information, see
[Upsert a Realm Object](create.md#upsert-a-realm-object).

## Update a Collection
The following code demonstrates how to update every object in a query result.
It uses this model, where each `Dog` has a list of owners and each `Person`
has an inverse relationship back to the dogs that list them:

```csharp
public partial class Dog : IRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }
    public partial string Name { get; set; }
    public partial int Age { get; set; }
    public partial IList<Person> Owners { get; }
}

public partial class Person : IRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }
    public partial string Name { get; set; }

    [Backlink(nameof(Dog.Owners))]
    public partial IQueryable<Dog> Dogs { get; }
}

```

```csharp
realm.Write(() =>
{
    // Create someone to take care of some dogs.
    var ali = new Person { Id = id, Name = "Ali" };
    realm.Add(ali);
    // Find dogs younger than 2.
    var puppies = realm.All<Dog>().Where(dog => dog.Age < 2);
    // Loop through one by one to update.
    foreach (var puppy in puppies)
    {
        // Add Ali to the list of Owners for each puppy
        puppy.Owners.Add(ali);
    }
});

```

> **NOTE:**
> Because `Person.Dogs` is declared as a `[Backlink]` to `Dog.Owners`,
Ali's `Dogs` collection reflects the change as soon as each puppy's
`Owners` list is updated. You never write to a backlink property directly. See
[Inverse Relationship](../model-data/relationships.md#inverse-relationship).
>
