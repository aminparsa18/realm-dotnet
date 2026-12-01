# Object Models & Schemas - .NET SDK
## Object Types & Schemas
Realm applications model data as objects composed of property-value pairs
that each contain one or more primitive data types or other Realm
objects. Realm objects are essentially the same
as regular objects, but they implement
`IRealmObject` or `IEmbeddedObject` and include
additional features like
real-time updating data views and reactive
[change notifications](../react-to-changes.md).

Every Realm object has an *object type* that refers to the object's
class. Objects of the same type share an object schema that defines the properties and relationships of those
objects.

### Schemas
In C#, you define object schemas with class declarations. The source
generator emits a `RealmModuleInitializer` class in each assembly that
contains models, and that class registers the assembly's model classes in the
default schema. When the first realm is opened with the default schema, Realm
collects the models from every loaded assembly. This is the simplest approach
to defining a schema, and is generally the least error-prone. However, this
approach includes all loaded Realm objects, and there may be cases where you
only want to use a subset of classes, or to customize Realm object schemas. To
do this, you can [exclude classes](define-object-model.md#omit-classes-from-your-realm-schema)
or [define a schema manually](manual-schema.md).

> **NOTE:**
> .NET does not load an assembly until you reference a class in it, so if you
define your object models in one assembly and instantiate Realm
in another, be sure to reference a type in the assembly that contains the object
models *before* opening the first realm, or register the types yourself with
`RealmSchema.AddDefaultTypes()`. Otherwise, Realm will not discover
the objects when it builds the default schema.
>

## Working with Realm Objects
The following code block shows an object schema that describes a Dog.
Every Dog object must include a `Name` and a `Breed` (non-nullable
`string`s are required), has an `Age` that defaults to `0`, and a list of
people that represents the dog's `Owners`.

```csharp
public partial class Dog : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }

    public partial int Age { get; set; }
    public partial string Breed { get; set; }
    public partial IList<Person> Owners { get; }

    public Dog()
    {
        Id = ObjectId.GenerateNewId();
    }
}

public partial class Person : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial ObjectId Id { get; set; }

    public partial string Name { get; set; }
    // etc...

    /* To add items to the IList<T>:

    var dog = new Dog();
    var caleb = new Person { Name = "Caleb" };
    dog.Owners.Add(caleb);

    */

    public Person()
    {
        Id = ObjectId.GenerateNewId();
    }
}

```

> **NOTE:**
> To define a collection of objects within an object, use an `IList<T>` with
only a getter. You do not need to initialize it in the constructor, as realm
will generate a collection instance the first time the property is accessed.
>

> **NOTE:**
> The [CRUD section](../crud.md) provides examples of creating, reading,
updating, filtering, and deleting Realm objects.
>
