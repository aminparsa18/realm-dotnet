# Manually Define a Schema - .NET SDK
The source generator builds a schema for each model class from its
properties.
However, there may be times that you want to manually define the schema,
and the .NET SDK provides a mechanism for doing so.

> **IMPORTANT:**
> Realm model classes implement the `IRealmObject` or `IEmbeddedObject`
interface and must be declared `partial`. The source generator writes the
rest of the implementation.
>

## Use the Schema Property
You use the
`Schema` property of the `RealmConfiguration` object to control how schemas are defined. The following code example shows three
ways to do this, from easiest to most complex: automatic configuration, manual
configuration, and a mix of both methods.

```csharp
// By default, all model classes in loaded assemblies are included.
// Use the RealmConfiguration when you want to
// construct a schema for only specific C# classes:
var config = new RealmConfiguration
{
    Schema = new[] { typeof(ClassA), typeof(ClassB) }
};

// More advanced: construct the schema manually
var manualConfig = new RealmConfiguration
{
    Schema = new RealmSchema.Builder
    {
        new ObjectSchema.Builder("ClassA", ObjectType.RealmObject)
        {
            Property.Primitive("Id",
                RealmValueType.Guid,
                isPrimaryKey: true),
            Property.Primitive("LastName",
                RealmValueType.String,
                isNullable: true,
                indexType: IndexType.General)
        }
    }
};

// Most advanced: mix and match
var mixedSchema = new ObjectSchema.Builder(typeof(ClassA));
mixedSchema.Add(Property.FromType<int>("ThisIsNotInTheCSharpClass"));
// `mixedSchema` now has all of the properties of the ClassA class
// and an extra integer property called "ThisIsNotInTheCSharpClass"

var mixedConfig = new RealmConfiguration
{
    Schema = new[] { mixedSchema.Build() }
};

```
