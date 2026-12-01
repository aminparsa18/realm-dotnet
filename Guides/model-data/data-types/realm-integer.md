# RealmInteger - .NET SDK
## Overview
Realm offers
`RealmInteger` as a
special integer type you can use as a logical counter. `RealmInteger<T>`
exposes `Increment()` and `Decrement()` methods that express the intent of a
counter and update the stored value in place. The type
argument `<T>` can be of type `byte`, `short`, `int`, or `long`. The
following example shows how to use a `RealmInteger` property that maps to
an `int`:

```csharp
public partial class MyRealmClass : IRealmObject
{
    [PrimaryKey]
    public partial int _id { get; set; }
    public partial RealmInteger<int> Counter { get; set; }
}

```

## Implementing a Counter
With a plain `int` you would implement a counter by reading a value,
incrementing it, and setting it (`myObject.Counter += 1`). Inside a write
transaction this is already safe: only one write transaction runs at a time,
and it always starts from the latest version of the data, so two increments on
different threads cannot overwrite each other.

`RealmInteger` lets you write the same thing as an explicit increment. Call
`Increment()` and `Decrement()` on a managed object inside a write transaction.
To reset the counter, set it to `0`, just as you would an `int`:

```csharp
var myObject = realm.Find<MyRealmClass>(id);
// myObject.Counter == 0

realm.Write(() =>
{
    // Increment the value of the RealmInteger
    myObject.Counter.Increment(); // 1
    myObject.Counter.Increment(5); // 6

    // Decrement the value of the RealmInteger
    // Note the use of Increment with a negative number
    myObject.Counter.Decrement(); // 5
    myObject.Counter.Increment(-3); // 2

    // Reset the RealmInteger
    myObject.Counter = 0;

    // RealmInteger<T> is implicitly convertible to T:
    int bar = myObject.Counter;
});

```

`Increment()` and `Decrement()` throw a `NotSupportedException` on an object
that has not been added to a realm yet.

A `RealmInteger` is stored as a regular integer, so no schema
migration is required when changing a property type from `T` to
`RealmInteger<T>`.
