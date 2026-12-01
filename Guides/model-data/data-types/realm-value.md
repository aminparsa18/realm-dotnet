# RealmValue - .NET SDK
The `RealmValue` data type is a mixed data type, and can represent any
other valid Realm data type except an embedded object or a set. You can declare
collection properties (lists, sets, and dictionaries) of type `RealmValue`, and a
`RealmValue` can itself hold a list or dictionary of `RealmValue`:

```csharp
// CS0029 - Cannot implicitly convert type; the elements must be RealmValue:
RealmValue myList = new List<Inventory>();

// These are valid uses of RealmValue:
RealmValue rvList = new List<RealmValue> { 1, "two" };
RealmValue rvDict = new Dictionary<string, RealmValue> { ["a"] = 1 };

```

> **NOTE:**
> You cannot create a nullable `RealmValue`. However, if you want a
`RealmValue` property to contain a null value, you can
use the special `RealmValue.Null` property.
>

## Create a RealmValue Property
The following code demonstrates creating a `RealmValue` property in a class
that implements `IRealmObject` and then setting and getting the value of
that property:

```csharp
public partial class MyRealmValueObject : IRealmObject
{
    [PrimaryKey]
    [MapTo("_id")]
    public partial Guid Id { get; set; }

    public partial RealmValue MyValue { get; set; }

    // A nullable RealmValue property is *not supported*
    // public partial RealmValue? NullableRealmValueNotAllowed { get; set; }

    private void TestRealmValue()
    {
        var obj = new MyRealmValueObject();

        // set the value to null:
        obj.MyValue = RealmValue.Null;

        // or an int...
        obj.MyValue = 1;

        // or a string...
        obj.MyValue = "abc";

        // Use RealmValueType to check the type:
        if (obj.MyValue.Type == RealmValueType.String)
        {
            var myString = obj.MyValue.AsString();
        }
    }
}

```

## Collections as Mixed
A `RealmValue` can hold collections
(a list or dictionary, but *not* a set) of `RealmValue` elements. You can use
mixed collections to model unstructured or variable data. For more information,
refer to [Define Unstructured Data](../define-object-model.md#define-unstructured-data).

- You can nest mixed collections up to 100 levels.
- You can query mixed collection properties and
register a listener for changes,
as you would a normal collection.
- You can find and update individual mixed collection elements.
- You *cannot* store sets or embedded objects in mixed collections.

To use mixed collections, define the `RealmValue` type property in your data model.
Then, set the property as a list or dictionary:

```csharp
realm.Write(() =>
{
    obj.MyValue = new Dictionary<string, RealmValue>
    {
        ["name"] = "Rex",
        ["tags"] = new List<RealmValue> { "friendly", 3 },
    };
});

if (obj.MyValue.Type == RealmValueType.Dictionary)
{
    var tags = obj.MyValue.AsDictionary()["tags"].AsList();
}

```
