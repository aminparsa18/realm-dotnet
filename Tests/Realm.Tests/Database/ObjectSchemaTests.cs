////////////////////////////////////////////////////////////////////////////
//
// Copyright 2016 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
// http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
//
////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Linq;
using MongoDB.Bson;
using Realms.Schema;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class ObjectSchemaTests
{
    public static readonly PropertyType[] CollectionModifiers = new[]
    {
        PropertyType.Int,
        PropertyType.Array,
        PropertyType.Dictionary,
        PropertyType.Set
    };

    public static readonly PropertyType[] CollectionTypes = new[]
    {
        PropertyType.Array,
        PropertyType.Dictionary,
        PropertyType.Set
    };

    public static readonly bool[] BoolValues = new[] { true, false };

    public static readonly IndexType[] IndexTypes = new[] { IndexType.None, IndexType.General };

    public static readonly bool?[] NullableBoolValues = new[] { true, false, (bool?)null };

    [Fact]
    public void Property_WhenRequired_ShouldBeNonNullable()
    {
        var schema = ObjectSchema.FromType(typeof(RequiredPropertyClass));

        Assert.True(schema.TryFindProperty(nameof(RequiredPropertyClass.FooRequired), out var prop));
        Assert.False(prop.Type.HasFlag(PropertyType.Nullable));
    }

    [Fact]
    public void Class_WhenExplicit_ShouldNotBeInDefaultSchema()
    {
        var isInSchema = RealmSchema.Default.TryFindObjectSchema(nameof(ExplicitClass), out var schema);
        Assert.False(isInSchema);
        Assert.Null(schema);
    }

    public static FromTypeTestData[] FromTypeTestCases =
    {
        new FromTypeTestData(typeof(bool), PropertyType.Bool),
        new FromTypeTestData(typeof(bool?), PropertyType.NullableBool),
        new FromTypeTestData(typeof(char), PropertyType.Int),
        new FromTypeTestData(typeof(char?), PropertyType.NullableInt),
        new FromTypeTestData(typeof(byte), PropertyType.Int),
        new FromTypeTestData(typeof(byte?), PropertyType.NullableInt),
        new FromTypeTestData(typeof(short), PropertyType.Int),
        new FromTypeTestData(typeof(short?), PropertyType.NullableInt),
        new FromTypeTestData(typeof(int), PropertyType.Int),
        new FromTypeTestData(typeof(int?), PropertyType.NullableInt),
        new FromTypeTestData(typeof(long), PropertyType.Int),
        new FromTypeTestData(typeof(long?), PropertyType.NullableInt),
        new FromTypeTestData(typeof(string), PropertyType.NullableString),
        new FromTypeTestData(typeof(byte[]), PropertyType.NullableData),
        new FromTypeTestData(typeof(float), PropertyType.Float),
        new FromTypeTestData(typeof(float?), PropertyType.NullableFloat),
        new FromTypeTestData(typeof(double), PropertyType.Double),
        new FromTypeTestData(typeof(double?), PropertyType.NullableDouble),
        new FromTypeTestData(typeof(decimal), PropertyType.Decimal),
        new FromTypeTestData(typeof(decimal?), PropertyType.NullableDecimal),
        new FromTypeTestData(typeof(Decimal128), PropertyType.Decimal),
        new FromTypeTestData(typeof(Decimal128?), PropertyType.NullableDecimal),
        new FromTypeTestData(typeof(DateTimeOffset), PropertyType.Date),
        new FromTypeTestData(typeof(DateTimeOffset?), PropertyType.NullableDate),
        new FromTypeTestData(typeof(ObjectId), PropertyType.ObjectId),
        new FromTypeTestData(typeof(ObjectId?), PropertyType.NullableObjectId),
        new FromTypeTestData(typeof(Guid), PropertyType.Guid),
        new FromTypeTestData(typeof(Guid?), PropertyType.NullableGuid),
    };

    [Theory]
    [Combinatorial]
    public void Property_FromType_Tests(
        [ValueSource(nameof(FromTypeTestCases))] FromTypeTestData typeInfo,
        [ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier,
        [ValueSource(nameof(BoolValues))] bool isPrimaryKey,
        [ValueSource(nameof(IndexTypes))] IndexType indexType,
        [ValueSource(nameof(NullableBoolValues))] bool? isNullable)
    {
        var expectedType = isNullable switch
        {
            true => typeInfo.InherentType | PropertyType.Nullable,
            false => typeInfo.InherentType & ~PropertyType.Nullable,
            _ => typeInfo.InherentType
        };

        var expectedIndexType = isPrimaryKey ? IndexType.General : indexType;
        Property getProperty() => collectionModifier switch
        {
            PropertyType.Array => Property.FromType("foo", typeof(IList<>).MakeGenericType(typeInfo.Type), isPrimaryKey, indexType, isNullable),
            PropertyType.Set => Property.FromType("foo", typeof(ISet<>).MakeGenericType(typeInfo.Type), isPrimaryKey, indexType, isNullable),
            PropertyType.Dictionary => Property.FromType("foo", typeof(IDictionary<,>).MakeGenericType(typeof(string), typeInfo.Type), isPrimaryKey, indexType, isNullable),
            _ => Property.FromType("foo", typeInfo.Type, isPrimaryKey, indexType, isNullable),
        };

        if (isPrimaryKey && (collectionModifier != default || !Property.PrimaryKeyTypes.Contains(typeInfo.InherentType & ~PropertyType.Nullable)))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be primary key", ex.Message, StringComparison.Ordinal);
        }
        else if (isPrimaryKey && indexType == IndexType.FullText)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("PrimaryKey properties cannot have a FullText index", ex.Message, StringComparison.Ordinal);
        }
        else if (expectedIndexType == IndexType.General && (collectionModifier != default || !Property.IndexableTypes.Contains(typeInfo.InherentType & ~PropertyType.Nullable)))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be indexed", ex.Message, StringComparison.Ordinal);
        }
        else if (expectedIndexType == IndexType.FullText && typeInfo.Type != typeof(string))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot have a FullText index added to it", ex.Message, StringComparison.Ordinal);
        }
        else
        {
            var property = getProperty();
            Assert.Equal("foo", property.Name);
            Assert.Equal(isPrimaryKey, property.IsPrimaryKey);
            Assert.Equal(expectedIndexType, property.IndexType);
            Assert.Equal(expectedType | collectionModifier, property.Type);
        }
    }

    public static TypeInfoTestCase[] ObjectTypeTestCases =
    {
        new TypeInfoTestCase(typeof(Person), nameof(Person)),
        new TypeInfoTestCase(typeof(RemappedTypeObject), "__RemappedTypeObject"),
    };

    [Theory]
    [Combinatorial]
    public void Property_FromType_Object(
        [ValueSource(nameof(ObjectTypeTestCases))] TypeInfoTestCase typeInfo,
        [ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier,
        [ValueSource(nameof(BoolValues))] bool isPrimaryKey,
        [ValueSource(nameof(IndexTypes))] IndexType indexType,
        [ValueSource(nameof(NullableBoolValues))] bool? isNullable)
    {
        Property getProperty() => collectionModifier switch
        {
            PropertyType.Array => Property.FromType("foo", typeof(IList<>).MakeGenericType(typeInfo.Type), isPrimaryKey, indexType, isNullable),
            PropertyType.Set => Property.FromType("foo", typeof(ISet<>).MakeGenericType(typeInfo.Type), isPrimaryKey, indexType, isNullable),
            PropertyType.Dictionary => Property.FromType("foo", typeof(IDictionary<,>).MakeGenericType(typeof(string), typeInfo.Type), isPrimaryKey, indexType, isNullable),
            _ => Property.FromType("foo", typeInfo.Type, isPrimaryKey, indexType, isNullable),
        };

        if (isPrimaryKey)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be primary key", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.General)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be indexed", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.FullText)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot have a FullText index", ex.Message, StringComparison.Ordinal);
        }
        else if (isNullable == true && (collectionModifier == PropertyType.Array || collectionModifier == PropertyType.Set))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be nullable", ex.Message, StringComparison.Ordinal);
        }
        else if (isNullable == false && (collectionModifier == PropertyType.Dictionary || collectionModifier == default))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be required", ex.Message, StringComparison.Ordinal);
        }
        else
        {
            var nullableModifier = (collectionModifier == PropertyType.Array || collectionModifier == PropertyType.Set) ? default : PropertyType.Nullable;
            var property = getProperty();
            Assert.Equal("foo", property.Name);
            Assert.False(property.IsPrimaryKey);
            Assert.Equal(IndexType.None, property.IndexType);
            Assert.Equal(PropertyType.Object | nullableModifier | collectionModifier, property.Type);
            Assert.Equal(typeInfo.ExpectedObjectName, property.ObjectType);
        }
    }

    [Theory]
    [Combinatorial]
    public void Property_FromType_Generic_String(
        [ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier,
        [ValueSource(nameof(BoolValues))] bool isPrimaryKey,
        [ValueSource(nameof(IndexTypes))] IndexType indexType,
        [ValueSource(nameof(NullableBoolValues))] bool? isNullable)
    {
        var inherentType = PropertyType.String | PropertyType.Nullable;
        var expectedType = isNullable switch
        {
            true => inherentType | PropertyType.Nullable,
            false => inherentType & ~PropertyType.Nullable,
            _ => inherentType
        };

        var expectedIndexType = isPrimaryKey ? IndexType.General : indexType;

        Property getProperty() => collectionModifier switch
        {
            PropertyType.Array => Property.FromType<IList<string>>("foo", isPrimaryKey, indexType, isNullable),
            PropertyType.Set => Property.FromType<ISet<string>>("foo", isPrimaryKey, indexType, isNullable),
            PropertyType.Dictionary => Property.FromType<IDictionary<string, string>>("foo", isPrimaryKey, indexType, isNullable),
            _ => Property.FromType<string>("foo", isPrimaryKey, indexType, isNullable),
        };

        if (isPrimaryKey && collectionModifier != default)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be primary key", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.General && collectionModifier != default)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be indexed", ex.Message, StringComparison.Ordinal);
        }
        else
        {
            var property = getProperty();
            Assert.Equal("foo", property.Name);
            Assert.Equal(isPrimaryKey, property.IsPrimaryKey);
            Assert.Equal(expectedIndexType, property.IndexType);
            Assert.Equal(expectedType | collectionModifier, property.Type);
        }
    }

    [Theory]
    [Combinatorial]
    public void Property_FromTypeGeneric_Object(
        [ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier,
        [ValueSource(nameof(BoolValues))] bool isPrimaryKey,
        [ValueSource(nameof(IndexTypes))] IndexType indexType,
        [ValueSource(nameof(NullableBoolValues))] bool? isNullable)
    {
        Property getProperty() => collectionModifier switch
        {
            PropertyType.Array => Property.FromType<IList<Person>>("foo", isPrimaryKey, indexType, isNullable),
            PropertyType.Set => Property.FromType<ISet<Person>>("foo", isPrimaryKey, indexType, isNullable),
            PropertyType.Dictionary => Property.FromType<IDictionary<string, Person>>("foo", isPrimaryKey, indexType, isNullable),
            _ => Property.FromType<Person>("foo", isPrimaryKey, indexType, isNullable),
        };

        if (isPrimaryKey)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be primary key", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.General)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be indexed", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.FullText)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot have a FullText index", ex.Message, StringComparison.Ordinal);
        }
        else if (isNullable == true && (collectionModifier == PropertyType.Array || collectionModifier == PropertyType.Set))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be nullable", ex.Message, StringComparison.Ordinal);
        }
        else if (isNullable == false && (collectionModifier == PropertyType.Dictionary || collectionModifier == default))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be required", ex.Message, StringComparison.Ordinal);
        }
        else
        {
            var nullableModifier = (collectionModifier == PropertyType.Array || collectionModifier == PropertyType.Set) ? default : PropertyType.Nullable;
            var property = getProperty();
            Assert.Equal("foo", property.Name);
            Assert.False(property.IsPrimaryKey);
            Assert.Equal(IndexType.None, property.IndexType);
            Assert.Equal(PropertyType.Object | nullableModifier | collectionModifier, property.Type);
            Assert.Equal(nameof(Person), property.ObjectType);
        }
    }

    [Theory]
    [Combinatorial]
    public void Property_Primitive_Tests(
        [ValueSource(typeof(TestHelpers), nameof(TestHelpers.PrimitiveRealmValueTypes))] RealmValueType type,
        [ValueSource(nameof(BoolValues))] bool isPrimaryKey,
        [ValueSource(nameof(IndexTypes))] IndexType indexType,
        [ValueSource(nameof(BoolValues))] bool isNullable)
    {
        Property getProperty() => Property.Primitive("foo", type, isPrimaryKey, indexType, isNullable);

        if (type == RealmValueType.Null || type == RealmValueType.Object)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains($"can't be {type}", ex.Message, StringComparison.Ordinal);
            return;
        }

        var expectedIndexType = isPrimaryKey ? IndexType.General : indexType;
        var expectedType = type.ToPropertyType(isNullable);

        if (isPrimaryKey && !Property.PrimaryKeyTypes.Contains(expectedType & ~PropertyType.Nullable))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be primary key", ex.Message, StringComparison.Ordinal);
        }
        else if (isPrimaryKey && indexType == IndexType.FullText)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("PrimaryKey properties cannot have a FullText index", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.General && !Property.IndexableTypes.Contains(expectedType & ~PropertyType.Nullable))
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot be indexed", ex.Message, StringComparison.Ordinal);
        }
        else if (indexType == IndexType.FullText && (expectedType & ~PropertyType.Nullable) != PropertyType.String)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains("cannot have a FullText index", ex.Message, StringComparison.Ordinal);
        }
        else
        {
            var property = getProperty();
            Assert.Equal("foo", property.Name);
            Assert.Null(property.ObjectType);
            Assert.Null(property.LinkOriginPropertyName);
            Assert.Equal(isPrimaryKey, property.IsPrimaryKey);
            Assert.Equal(expectedIndexType, property.IndexType);
            Assert.Equal(expectedType, property.Type);
        }
    }

    [Theory]
    [Combinatorial]
    public void Property_PrimitiveCollection_Tests(
        [ValueSource(nameof(CollectionTypes))] PropertyType collectionType,
        [ValueSource(typeof(TestHelpers), nameof(TestHelpers.PrimitiveRealmValueTypes))] RealmValueType type,
        [ValueSource(nameof(BoolValues))] bool isNullable)
    {
        Property getProperty() => collectionType switch
        {
            PropertyType.Array => Property.PrimitiveList("foo", type, isNullable),
            PropertyType.Set => Property.PrimitiveSet("foo", type, isNullable),
            PropertyType.Dictionary => Property.PrimitiveDictionary("foo", type, isNullable),
            _ => throw new Exception($"Unexpected modifier: {CollectionTypes}"),
        };

        if (type == RealmValueType.Null || type == RealmValueType.Object)
        {
            var ex = Assert.Throws<ArgumentException>(() => getProperty())!;
            Assert.Contains($"can't be {type}", ex.Message, StringComparison.Ordinal);
            return;
        }

        var expectedType = type.ToPropertyType(isNullable) | collectionType;

        var property = getProperty();
        Assert.Equal("foo", property.Name);
        Assert.False(property.IsPrimaryKey);
        Assert.Equal(IndexType.None, property.IndexType);
        Assert.Null(property.ObjectType);
        Assert.Null(property.LinkOriginPropertyName);
        Assert.Equal(expectedType, property.Type);
    }

    [Theory]
    [Combinatorial]
    public void Property_Object_Tests([ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier)
    {
        Property getProperty() => collectionModifier switch
        {
            PropertyType.Array => Property.ObjectList("foo", "Bar"),
            PropertyType.Set => Property.ObjectSet("foo", "Bar"),
            PropertyType.Dictionary => Property.ObjectDictionary("foo", "Bar"),
            _ => Property.Object("foo", "Bar"),
        };

        var nullabilityModifier = collectionModifier == PropertyType.Array || collectionModifier == PropertyType.Set ? default : PropertyType.Nullable;
        var expectedType = PropertyType.Object | collectionModifier | nullabilityModifier;

        var property = getProperty();
        Assert.Equal("foo", property.Name);
        Assert.False(property.IsPrimaryKey);
        Assert.Equal(IndexType.None, property.IndexType);
        Assert.Equal("Bar", property.ObjectType);
        Assert.Null(property.LinkOriginPropertyName);
        Assert.Equal(expectedType, property.Type);
    }

    [Fact]
    public void Property_Backlinks()
    {
        var property = Property.Backlinks("foo", "Bar", "OriginProperty");
        Assert.Equal("foo", property.Name);
        Assert.False(property.IsPrimaryKey);
        Assert.Equal(IndexType.None, property.IndexType);
        Assert.Equal("Bar", property.ObjectType);
        Assert.Equal("OriginProperty", property.LinkOriginPropertyName);
        Assert.Equal(PropertyType.Array | PropertyType.LinkingObjects, property.Type);
    }

    [Fact]
    public void Property_FromType_InvalidArguments()
    {
        var ex1 = Assert.Throws<ArgumentNullException>(() => Property.FromType(null!, typeof(string)))!;
        Assert.Equal("name", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentException>(() => Property.FromType(string.Empty, typeof(string)))!;
        Assert.Equal("name", ex2.ParamName);

        var ex3 = Assert.Throws<ArgumentNullException>(() => Property.FromType("foo", null!))!;
        Assert.Equal("type", ex3.ParamName);

        var ex4 = Assert.Throws<ArgumentException>(() => Property.FromType("foo", typeof(Exception)))!;
        Assert.Equal("type", ex4.ParamName);
    }

    [Fact]
    public void Property_FromType_Generic_InvalidArguments()
    {
        var ex1 = Assert.Throws<ArgumentNullException>(() => Property.FromType<string>(null!))!;
        Assert.Equal("name", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentException>(() => Property.FromType<string>(string.Empty))!;
        Assert.Equal("name", ex2.ParamName);

        var ex3 = Assert.Throws<ArgumentException>(() => Property.FromType<Exception>("foo"))!;
        Assert.Equal("type", ex3.ParamName);
    }

    [Theory]
    [Combinatorial]
    public void Property_Primitive_InvalidArguments([ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier)
    {
        Property getProperty(string name) => collectionModifier switch
        {
            PropertyType.Array => Property.PrimitiveList(name, RealmValueType.Int),
            PropertyType.Set => Property.PrimitiveSet(name, RealmValueType.Int),
            PropertyType.Dictionary => Property.PrimitiveDictionary(name, RealmValueType.Int),
            _ => Property.Primitive(name, RealmValueType.Int),
        };

        var ex1 = Assert.Throws<ArgumentNullException>(() => getProperty(null!))!;
        Assert.Equal("name", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentException>(() => getProperty(string.Empty))!;
        Assert.Equal("name", ex2.ParamName);
    }

    [Theory]
    [Combinatorial]
    public void Property_Object_InvalidArguments([ValueSource(nameof(CollectionModifiers))] PropertyType collectionModifier)
    {
        Property getProperty(string name, string objectType) => collectionModifier switch
        {
            PropertyType.Array => Property.ObjectList(name, objectType),
            PropertyType.Set => Property.ObjectSet(name, objectType),
            PropertyType.Dictionary => Property.ObjectDictionary(name, objectType),
            _ => Property.Object(name, objectType),
        };

        var ex1 = Assert.Throws<ArgumentNullException>(() => getProperty(null!, "Bar"))!;
        Assert.Equal("name", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentException>(() => getProperty(string.Empty, "Bar"))!;
        Assert.Equal("name", ex2.ParamName);

        var ex3 = Assert.Throws<ArgumentNullException>(() => getProperty("Foo", null!))!;
        Assert.Equal("objectType", ex3.ParamName);

        var ex4 = Assert.Throws<ArgumentException>(() => getProperty("Foo", string.Empty))!;
        Assert.Equal("objectType", ex4.ParamName);
    }

    [Fact]
    public void Property_Backlinks_InvalidArguments()
    {
        var ex1 = Assert.Throws<ArgumentNullException>(() => Property.Backlinks(null!, "Bar", "Origin"))!;
        Assert.Equal("name", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentException>(() => Property.Backlinks(string.Empty, "Bar", "Origin"))!;
        Assert.Equal("name", ex2.ParamName);

        var ex3 = Assert.Throws<ArgumentNullException>(() => Property.Backlinks("Foo", null!, "Origin"))!;
        Assert.Equal("originObjectType", ex3.ParamName);

        var ex4 = Assert.Throws<ArgumentException>(() => Property.Backlinks("Foo", string.Empty, "Origin"))!;
        Assert.Equal("originObjectType", ex4.ParamName);

        var ex5 = Assert.Throws<ArgumentNullException>(() => Property.Backlinks("Foo", "Bar", null!))!;
        Assert.Equal("originPropertyName", ex5.ParamName);

        var ex6 = Assert.Throws<ArgumentException>(() => Property.Backlinks("Foo", "Bar", string.Empty))!;
        Assert.Equal("originPropertyName", ex6.ParamName);
    }

    [Fact]
    public void ObjectSchemaBuilder_FromType_AddsCorrectProperties()
    {
        var builder = new ObjectSchema.Builder(typeof(ClassWithUnqueryableMembers));
        Assert.Equal(nameof(ClassWithUnqueryableMembers), builder.Name);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, builder.RealmSchemaType);

        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.PublicField)));
        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.PublicMethod)));
        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.IgnoredProperty)));
        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.NonAutomaticProperty)));
        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.PropertyWithOnlyGet)));
        Assert.False(builder.Contains(nameof(ClassWithUnqueryableMembers.StaticProperty)));

        Assert.True(builder.Contains(nameof(ClassWithUnqueryableMembers.RealPropertyToSatisfyWeaver)));
        Assert.True(builder.Contains(nameof(ClassWithUnqueryableMembers.RealmObjectProperty)));
        Assert.True(builder.Contains(nameof(ClassWithUnqueryableMembers.RealmListProperty)));
        Assert.True(builder.Contains(nameof(ClassWithUnqueryableMembers.FirstName)));
        Assert.True(builder.Contains(nameof(ClassWithUnqueryableMembers.BacklinkProperty)));

        Assert.Equal(typeof(ClassWithUnqueryableMembers), builder.Build().Type);
    }

    [Fact]
    public void ObjectSchemaBuilder_FromType_CanAddProperties()
    {
        var builder = new ObjectSchema.Builder(typeof(PrimaryKeyGuidObject));
        Assert.Equal(nameof(PrimaryKeyGuidObject), builder.Name);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, builder.RealmSchemaType);

        Assert.Equal(1, builder.Count);

        builder.Add(Property.FromType<int>("Foo"));

        Assert.Equal(2, builder.Count);

        Assert.Equal(PropertyType.Guid, builder["_id"].Type);
        Assert.Equal(PropertyType.Int, builder["Foo"].Type);
    }

    [Fact]
    public void ObjectSchemaBuilder_FromType_InvalidCases()
    {
        Assert.Throws<ArgumentNullException>(() => new ObjectSchema.Builder(null!));
        Assert.Throws<ArgumentException>(() => new ObjectSchema.Builder(typeof(string)));
    }

    [Fact]
    public void ObjectSchemaBuilder_FromType_Indexes()
    {
        var builder = new ObjectSchema.Builder(typeof(IndexesClass));
        Assert.Equal(nameof(IndexesClass), builder.Name);
        Assert.Equal(8, builder.Count);

        Assert.Equal(IndexType.General, builder[nameof(IndexesClass.Id)].IndexType);
        Assert.True(builder[nameof(IndexesClass.Id)].IsPrimaryKey);

        Assert.Equal(IndexType.FullText, builder[nameof(IndexesClass.StringFts)].IndexType);
        Assert.Equal(IndexType.General, builder[nameof(IndexesClass.StringGeneral)].IndexType);
        Assert.Equal(IndexType.General, builder[nameof(IndexesClass.StringDefault)].IndexType);
        Assert.Equal(IndexType.None, builder[nameof(IndexesClass.StringNone)].IndexType);
        Assert.Equal(IndexType.General, builder[nameof(IndexesClass.IntGeneral)].IndexType);
        Assert.Equal(IndexType.General, builder[nameof(IndexesClass.IntDefault)].IndexType);
        Assert.Equal(IndexType.None, builder[nameof(IndexesClass.IntNone)].IndexType);
    }

    [Fact]
    public void ObjectSchemaBuilder_CanBuildEmptySchema()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.EmbeddedObject);
        var schema = builder.Build();

        Assert.Equal(0, schema.Count);
        Assert.Equal("MyClass", schema.Name);
        Assert.Equal(ObjectSchema.ObjectType.EmbeddedObject, builder.RealmSchemaType);
    }

    [Fact]
    public void ObjectSchemaBuilder_InvalidArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new ObjectSchema.Builder(null!, ObjectSchema.ObjectType.EmbeddedObject));
        Assert.Throws<ArgumentException>(() => new ObjectSchema.Builder(string.Empty, ObjectSchema.ObjectType.EmbeddedObject));
    }

    [Fact]
    public void ObjectSchemaBuilder_Indexer_InvalidArguments()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        // null is not a valid name
        Assert.Throws<ArgumentNullException>(() => _ = builder[null!]);
        Assert.Throws<ArgumentNullException>(() => builder[null!] = Property.Primitive("Foo", RealmValueType.Int));

        // Getting a non-existent item
        Assert.Throws<KeyNotFoundException>(() => _ = builder["non-existent"]);

        // Mismatch between provided name and property name
        var ex = Assert.Throws<ArgumentException>(() => builder["Bar"] = Property.Primitive("Foo", RealmValueType.Int))!;
        Assert.Contains("Bar", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Foo", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ObjectSchemaBuilder_Indexer_GetSet()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        Assert.Equal(0, builder.Count);

        var propertyToSet = Property.Primitive("Foo", RealmValueType.Int);
        builder["Foo"] = propertyToSet;

        Assert.Equal(1, builder.Count);

        var propertyFromGet = builder["Foo"];
        Assert.Equal(propertyToSet, propertyFromGet);

        ValidateBuiltSchema(builder, propertyToSet);
    }

    [Fact]
    public void ObjectSchemaBuilder_Indexer_ReplaceExisting()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        var propertyToSet = Property.Primitive("Foo", RealmValueType.Int);
        builder["Foo"] = propertyToSet;

        Assert.Equal(1, builder.Count);
        Assert.Equal(PropertyType.Int, builder["Foo"].Type);

        var propertyToReplace = Property.Primitive("Foo", RealmValueType.String, isNullable: true);
        builder["Foo"] = propertyToReplace;

        Assert.Equal(1, builder.Count);
        Assert.Equal(PropertyType.NullableString, builder["Foo"].Type);
        Assert.Equal(propertyToReplace, builder["Foo"]);

        ValidateBuiltSchema(builder, propertyToReplace);
    }

    [Fact]
    public void ObjectSchemaBuilder_Add_AddsProperty()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        var propertyFoo = Property.Primitive("Foo", RealmValueType.Int);
        var propertyBar = Property.Primitive("Bar", RealmValueType.Int);

        builder.Add(propertyFoo);
        builder.Add(propertyBar);

        Assert.Equal(2, builder.Count);
        Assert.Equal(propertyFoo, builder["Foo"]);
        Assert.Equal(propertyBar, builder["Bar"]);

        ValidateBuiltSchema(builder, propertyFoo, propertyBar);
    }

    [Fact]
    public void ObjectSchemaBuilder_Add_WhenDuplicate_Throws()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        var propertyFoo = Property.Primitive("Foo", RealmValueType.Int);
        var propertyFooAgain = Property.Primitive("Foo", RealmValueType.String);

        builder.Add(propertyFoo);

        Assert.Throws<ArgumentException>(() => builder.Add(propertyFoo));
        Assert.Throws<ArgumentException>(() => builder.Add(propertyFooAgain));

        Assert.Equal(1, builder.Count);
        Assert.Equal(propertyFoo, builder["Foo"]);

        ValidateBuiltSchema(builder, propertyFoo);
    }

    [Fact]
    public void ObjectSchemaBuilder_Add_ReturnsSameBuilderInstance()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject);

        var propertyFoo = Property.Primitive("Foo", RealmValueType.Int);

        var returnedBuilder = builder.Add(propertyFoo);

        Assert.Same(builder, returnedBuilder);
    }

    [Fact]
    public void ObjectSchemaBuilder_ContainsItem_ReturnsTrueForMatches()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Foo", RealmValueType.Int)
        };

        // Contains should return true for both the added property and an equivalent one
        Assert.True(builder.Contains(builder["Foo"]));
        Assert.True(builder.Contains(Property.Primitive("Foo", RealmValueType.Int)));

        // Should return false for wrong type or different name
        Assert.False(builder.Contains(Property.Primitive("Bar", RealmValueType.Int)));
        Assert.False(builder.Contains(Property.Primitive("Foo", RealmValueType.String)));
    }

    [Fact]
    public void ObjectSchemaBuilder_ContainsString_ReturnsTrueForMatches()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Foo", RealmValueType.Int)
        };

        Assert.True(builder.Contains("Foo"));
        Assert.False(builder.Contains("Bar"));

        Assert.Throws<ArgumentNullException>(() => builder.Contains(null!));
    }

    [Fact]
    public void ObjectSchemaBuilder_RemoveItem()
    {
        var propertyToRemain = Property.Primitive("Foo", RealmValueType.Decimal128);
        var propertyToRemove = Property.Object("Bar", "MyOtherClass");
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            propertyToRemain,
            propertyToRemove
        };

        Assert.Equal(2, builder.Count);

        Assert.True(builder.Remove(propertyToRemove));
        Assert.Equal(1, builder.Count);

        ValidateBuiltSchema(builder, propertyToRemain);
    }

    [Fact]
    public void ObjectSchemaBuilder_RemoveItem_WhenItemIsNotEquivalent_DoesntRemove()
    {
        var foo = Property.Primitive("Foo", RealmValueType.Decimal128);
        var bar = Property.Object("Bar", "MyOtherClass");
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        Assert.False(builder.Remove(Property.Primitive("Foo", RealmValueType.Int)));
        Assert.False(builder.Remove(Property.Primitive("FooFoo", RealmValueType.Decimal128)));

        Assert.Equal(2, builder.Count);

        ValidateBuiltSchema(builder, foo, bar);
    }

    [Fact]
    public void ObjectSchemaBuilder_RemoveString()
    {
        var propertyToRemain = Property.Primitive("Foo", RealmValueType.Decimal128);
        var propertyToRemove = Property.Object("Bar", "MyOtherClass");
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            propertyToRemain,
            propertyToRemove
        };

        Assert.Equal(2, builder.Count);

        Assert.True(builder.Remove("Bar"));
        Assert.Equal(1, builder.Count);

        ValidateBuiltSchema(builder, propertyToRemain);
    }

    [Fact]
    public void ObjectSchemaBuilder_RemoveString_WhenItemIsNotEquivalent_DoesntRemove()
    {
        var foo = Property.Primitive("Foo", RealmValueType.Decimal128);
        var bar = Property.Object("Bar", "MyOtherClass");
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        Assert.False(builder.Remove("FooFoo"));

        Assert.Equal(2, builder.Count);

        ValidateBuiltSchema(builder, foo, bar);
    }

    [Fact]
    public void ObjectSchemaBuilder_Build_WhenMultiplePKProperties_Throws()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("PK1", RealmValueType.Int, isPrimaryKey: true),
            Property.Primitive("PK2", RealmValueType.Int, isPrimaryKey: true),
        };

        var ex = Assert.Throws<ArgumentException>(() => builder.Build())!;
        Assert.Contains("PK1", ex.Message, StringComparison.Ordinal);
        Assert.Contains("PK2", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ObjectSchemaBuilder_Build_ResolvesPrimaryKey()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Foo", RealmValueType.Date, isNullable: true),
            Property.Primitive("PK", RealmValueType.Int, isPrimaryKey: true),
            Property.Primitive("SomeOtherProp", RealmValueType.Int, indexType: IndexType.General),
        };

        var schema = builder.Build();
        Assert.NotNull(schema.PrimaryKeyProperty);
        Assert.Equal(builder["PK"], schema.PrimaryKeyProperty!.Value);
    }

    [Fact]
    public void ObjectSchemaBuilder_Build_WhenNoPK()
    {
        var builder = new ObjectSchema.Builder("MyClass", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Foo", RealmValueType.Date, isNullable: true),
            Property.Primitive("SomeOtherProp", RealmValueType.Int, indexType: IndexType.General),
        };

        var schema = builder.Build();
        Assert.Null(schema.PrimaryKeyProperty);
    }

    [Theory]
    [Combinatorial]
    public void ObjectSchema_FromType_AssignsTypeInfo([Values(typeof(Person), typeof(EmbeddedAllTypesObject))] Type type)
    {
        var schema = ObjectSchema.FromType(type);

        Assert.Equal(type.Name, schema.Name);
        Assert.Equal(typeof(IEmbeddedObject).IsAssignableFrom(type), schema.BaseType == ObjectSchema.ObjectType.EmbeddedObject);
        Assert.Equal(type, schema.Type);
    }

    [Fact]
    public void ObjectSchema_FromType_RemappedType()
    {
        var schema = ObjectSchema.FromType(typeof(RemappedTypeObject));

        Assert.Equal("__RemappedTypeObject", schema.Name);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, schema.BaseType);
        Assert.True(schema.TryFindProperty("__mappedLink", out var remappedProp));
        Assert.Equal(PropertyType.Object | PropertyType.Nullable, remappedProp.Type);
        Assert.Equal("__RemappedTypeObject", remappedProp.ObjectType);
    }

    [Fact]
    public void ObjectSchema_FromType_ResolvesPrimaryKey()
    {
        var schema = ObjectSchema.FromType(typeof(PrimaryKeyStringObject));

        Assert.Equal(nameof(PrimaryKeyStringObject), schema.Name);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, schema.BaseType);
        Assert.NotNull(schema.PrimaryKeyProperty);
        Assert.True(schema.PrimaryKeyProperty!.Value.IsPrimaryKey);
        Assert.Equal(PropertyType.NullableString, schema.PrimaryKeyProperty.Value.Type);
        Assert.Equal("_id", schema.PrimaryKeyProperty.Value.Name);
    }

    [Fact]
    public void ObjectSchema_FromType_InvalidCases()
    {
        Assert.Throws<ArgumentNullException>(() => ObjectSchema.FromType(null!));
        Assert.Throws<ArgumentException>(() => ObjectSchema.FromType(typeof(string)));
    }

    [Fact]
    public void ObjectSchema_TryFindProperty_InvalidCases()
    {
        var schema = ObjectSchema.FromType(typeof(AllTypesObject));

        Assert.Throws<ArgumentNullException>(() => schema.TryFindProperty(null!, out _));
        Assert.Throws<ArgumentException>(() => schema.TryFindProperty(string.Empty, out _));
    }

    [Fact]
    public void ObjectSchema_GetBuilder_Build_CreatesNewInstance()
    {
        var originalSchema = ObjectSchema.FromType(typeof(PrimaryKeyGuidObject));
        var newlyBuiltSchema = originalSchema.GetBuilder().Build();

        Assert.NotSame(newlyBuiltSchema, originalSchema);
    }

    [Fact]
    public void ObjectSchema_GetBuilder_ContainsAllProperties()
    {
        var originalSchema = ObjectSchema.FromType(typeof(PrimaryKeyGuidObject));
        var builder = originalSchema.GetBuilder();

        AssertEx.Equivalent(builder, originalSchema);
        Assert.Equal(builder.Name, originalSchema.Name);
        Assert.Equal(builder.RealmSchemaType, originalSchema.BaseType);
    }

    [Fact]
    public void ObjectSchema_GetBuilder_PreservesTypeInfo()
    {
        var typedSchema = ObjectSchema.FromType(typeof(PrimaryKeyGuidObject));
        var typedBuilder = typedSchema.GetBuilder();

        Assert.Equal(typedBuilder.Type, typedSchema.Type);
        Assert.Equal(typeof(PrimaryKeyGuidObject), typedBuilder.Type);

        var untypedSchema = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject)
        {
            Property.FromType<int>("Bar")
        }.Build();
        var untypedBuilder = untypedSchema.GetBuilder();
        Assert.Equal(untypedBuilder.Type, untypedSchema.Type);
        Assert.Null(untypedBuilder.Type);
    }

    [Fact]
    public void ObjectSchema_GetBuilder_DoesntModifyOriginal()
    {
        var schema = ObjectSchema.FromType(typeof(PrimaryKeyGuidObject));
        var builder = schema.GetBuilder();
        builder.Add(Property.FromType<int>("Foo"));

        AssertEx.NotEquivalent(builder, schema);
        AssertEx.NotEquivalent(builder.Build(), schema);
    }

    [Fact]
    public void RealmSchema_AddDefaultTypes_InvalidTestCases()
    {
        // Can't pass null for types
        Assert.Throws<ArgumentNullException>(() => RealmSchema.AddDefaultTypes(null!));

        // Can't pass a non-RealmObject inheritor
        Assert.Throws<ArgumentException>(() => RealmSchema.AddDefaultTypes(new[] { typeof(string) }));

        // Can't add a new type after defaultTypes has been evaluated
        _ = RealmSchema.Default;
        Assert.Throws<NotSupportedException>(() => RealmSchema.AddDefaultTypes(new[] { typeof(ExplicitClass) }));
    }

    [Fact]
    public void RealmSchema_AddDefaultTypes_WhenTypeIsAlreadyPresent_IsNoOp()
    {
        // Evaluate default schema, then try to add a class already in there
        _ = RealmSchema.Default;
        Assert.Null(Record.Exception(() => RealmSchema.AddDefaultTypes(new[] { typeof(Person) })));
    }

    [Fact]
    public void RealmSchema_TryFindProperty_InvalidCases()
    {
        var schema = RealmSchema.Empty;

        Assert.Throws<ArgumentNullException>(() => schema.TryFindObjectSchema(null!, out _));
        Assert.Throws<ArgumentException>(() => schema.TryFindObjectSchema(string.Empty, out _));
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromObjectSchemas([Values(BclCollectionType.Array, BclCollectionType.List)] BclCollectionType collectionType)
    {
        var atoSchema = ObjectSchema.FromType(typeof(AllTypesObject));
        var personSchema = ObjectSchema.FromType(typeof(Person));
        RealmSchema schema = collectionType switch
        {
            BclCollectionType.Array => new[] { atoSchema, personSchema },
            BclCollectionType.List => new List<ObjectSchema> { atoSchema, personSchema },
            _ => throw new NotSupportedException(),
        };

        Assert.Equal(2, schema.Count);
        AssertEx.Equivalent(new[] { atoSchema, personSchema }, schema);

        Assert.True(schema.TryFindObjectSchema(nameof(AllTypesObject), out var foundAtoSchema));
        Assert.Equal(atoSchema, foundAtoSchema);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromNullObjectSchemas([Values(BclCollectionType.Array, BclCollectionType.List)] BclCollectionType collectionType)
    {
        RealmSchema schema = collectionType switch
        {
            BclCollectionType.Array => (ObjectSchema[])null!,
            BclCollectionType.List => (List<ObjectSchema>)null!,
            _ => throw new NotSupportedException(),
        };

        Assert.Null(schema);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromObjectSchemas_WithDuplicates([Values(BclCollectionType.Array, BclCollectionType.List)] BclCollectionType collectionType)
    {
        var foo1 = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var foo2 = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var ex = Assert.Throws<ArgumentException>(() =>
        {
            RealmSchema schema = collectionType switch
            {
                BclCollectionType.Array => new[] { foo1, foo2 },
                BclCollectionType.List => new List<ObjectSchema> { foo1, foo2 },
                _ => throw new NotSupportedException(),
            };
        })!;

        Assert.Contains("Foo", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromObjectSchemas_WithNulls([Values(BclCollectionType.Array, BclCollectionType.List)] BclCollectionType collectionType)
    {
        var foo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var ex = Assert.Throws<ArgumentNullException>(() =>
        {
            RealmSchema schema = collectionType switch
            {
                BclCollectionType.Array => new[] { foo, null! },
                BclCollectionType.List => new List<ObjectSchema> { foo, null! },
                _ => throw new NotSupportedException(),
            };
        });
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromTypes(
        [Values(BclCollectionType.Array, BclCollectionType.List, BclCollectionType.HashSet)] BclCollectionType collectionType)
    {
        var atoSchema = typeof(AllTypesObject);
        var personSchema = typeof(Person);
        RealmSchema schema = collectionType switch
        {
            BclCollectionType.Array => new[] { atoSchema, personSchema },
            BclCollectionType.List => new List<Type> { atoSchema, personSchema },
            BclCollectionType.HashSet => new HashSet<Type> { atoSchema, personSchema },
            _ => throw new NotSupportedException(),
        };

        Assert.Equal(2, schema.Count);

        Assert.True(schema.TryFindObjectSchema(nameof(AllTypesObject), out var foundAtoSchema));
        AssertEx.Equivalent(ObjectSchema.FromType(atoSchema), foundAtoSchema);
        Assert.Equal(atoSchema, foundAtoSchema!.Type);

        Assert.True(schema.TryFindObjectSchema(nameof(Person), out var foundPersonSchema));
        AssertEx.Equivalent(ObjectSchema.FromType(personSchema), foundPersonSchema);
        Assert.Equal(personSchema, foundPersonSchema!.Type);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromNullTypes(
        [Values(BclCollectionType.Array, BclCollectionType.List, BclCollectionType.HashSet)] BclCollectionType collectionType)
    {
        RealmSchema schema = collectionType switch
        {
            BclCollectionType.Array => (Type[])null!,
            BclCollectionType.List => (List<Type>)null!,
            BclCollectionType.HashSet => (HashSet<Type>)null!,
            _ => throw new NotSupportedException(),
        };

        Assert.Null(schema);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromTypes_WithDuplicates(
        [Values(BclCollectionType.Array, BclCollectionType.List, BclCollectionType.HashSet)] BclCollectionType collectionType)
    {
        var type1 = typeof(Person);
        var type2 = typeof(Person);
        RealmSchema schema = collectionType switch
        {
            BclCollectionType.Array => new[] { type1, type2 },
            BclCollectionType.List => new List<Type> { type1, type2 },
            BclCollectionType.HashSet => new HashSet<Type> { type1, type2 },
            _ => throw new NotSupportedException(),
        };

        Assert.Equal(1, schema.Count);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromTypes_WithDuplicatesFromDifferentNamespaces(
        [Values(BclCollectionType.Array, BclCollectionType.List, BclCollectionType.HashSet)] BclCollectionType collectionType)
    {
        var type1 = typeof(Foo.DuplicateClass);
        var type2 = typeof(Bar.DuplicateClass);
        var ex = Assert.Throws<ArgumentException>(() =>
        {
            RealmSchema schema = collectionType switch
            {
                BclCollectionType.Array => new[] { type1, type2 },
                BclCollectionType.List => new List<Type> { type1, type2 },
                BclCollectionType.HashSet => new HashSet<Type> { type1, type2 },
                _ => throw new NotSupportedException(),
            };
        })!;

        Assert.Contains("Foo", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [Combinatorial]
    public void RealmSchema_ImplicitConversion_FromTypes_WithNulls(
        [Values(BclCollectionType.Array, BclCollectionType.List, BclCollectionType.HashSet)] BclCollectionType collectionType)
    {
        var type = typeof(AllTypesObject);
        var ex = Assert.Throws<ArgumentNullException>(() =>
        {
            RealmSchema schema = collectionType switch
            {
                BclCollectionType.Array => new[] { type, null! },
                BclCollectionType.List => new List<Type> { type, null! },
                BclCollectionType.HashSet => new HashSet<Type> { type, null! },
                _ => throw new NotSupportedException(),
            };
        });
    }

    [Fact]
    public void RealmSchema_ImplicitConversion_FromNullBuilder()
    {
        RealmSchema.Builder builder = null!;
        RealmSchema schema = builder;

        Assert.Null(schema);

        RealmSchema.Builder? nullableBuilder = null;
        RealmSchema? nullableSchema = nullableBuilder;

        Assert.Null(nullableSchema);
    }

    [Fact]
    public void RealmSchema_ImplicitConversion_FromBuilder()
    {
        var builder = new RealmSchema.Builder(new[] { typeof(Person) });
        RealmSchema schema = builder;

        Assert.Equal(1, schema.Count);
        Assert.True(schema.TryFindObjectSchema(nameof(Person), out var personSchema));
        Assert.Equal(typeof(Person), personSchema!.Type);
    }

    [Fact]
    public void RealmSchema_GetBuilder_Build_CreatesNewInstance()
    {
        RealmSchema originalSchema = new[] { typeof(PrimaryKeyGuidObject) };
        var newlyBuiltSchema = originalSchema.GetBuilder().Build();

        Assert.NotSame(newlyBuiltSchema, originalSchema);
    }

    [Fact]
    public void RealmSchema_GetBuilder_ContainsAllSchemas()
    {
        var types = new[] { typeof(Person), typeof(AllTypesObject), typeof(EmbeddedIntPropertyObject) };
        RealmSchema originalSchema = types;
        var builder = originalSchema.GetBuilder();

        AssertEx.Equivalent(originalSchema, builder);
        AssertEx.Equivalent(types.Select(t => t.Name), builder.Select(b => b.Name));
    }

    [Fact]
    public void RealmSchema_GetBuilder_DoesntModifyOriginal()
    {
        RealmSchema schema = new[] { typeof(PrimaryKeyGuidObject) };
        var builder = schema.GetBuilder();
        builder.Add(typeof(AllTypesObject));

        AssertEx.NotEquivalent(builder.Select(t => t.Name), schema.Select(t => t.Name));
        AssertEx.NotEquivalent(builder.Build().Select(t => t.Name), schema.Select(t => t.Name));
    }

    [Fact]
    public void RealmSchemaBuilder_CanBuildEmptySchema()
    {
        var builder = new RealmSchema.Builder();
        var schema = builder.Build();

        Assert.Equal(0, schema.Count);
    }

    [Fact]
    public void RealmSchemaBuilder_InvalidArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new RealmSchema.Builder((IEnumerable<ObjectSchema>)null!));
        Assert.Throws<ArgumentNullException>(() => new RealmSchema.Builder((IEnumerable<Type>)null!));
    }

    [Fact]
    public void RealmSchemaBuilder_Indexer_InvalidArguments()
    {
        var builder = new RealmSchema.Builder();

        // null is not a valid name
        Assert.Throws<ArgumentNullException>(() => _ = builder[null!]);
        Assert.Throws<ArgumentNullException>(() => builder[null!] = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build());

        // Getting a non-existent item
        Assert.Throws<KeyNotFoundException>(() => _ = builder["non-existent"]);

        // Mismatch between provided name and property name
        var ex = Assert.Throws<ArgumentException>(() => builder["Bar"] = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build())!;
        Assert.Contains("Bar", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Foo", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RealmSchemaBuilder_Indexer_GetSet()
    {
        var builder = new RealmSchema.Builder();

        Assert.Equal(0, builder.Count);

        var schemaToSet = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        builder["Foo"] = schemaToSet;

        Assert.Equal(1, builder.Count);

        var schemaFromGet = builder["Foo"];
        Assert.Equal(schemaToSet, schemaFromGet);
    }

    [Fact]
    public void RealmSchemaBuilder_Indexer_ReplaceExisting()
    {
        var builder = new RealmSchema.Builder();

        var schemaToSet = ObjectSchema.FromType(typeof(AllTypesObject));
        builder[nameof(AllTypesObject)] = schemaToSet;

        Assert.Equal(1, builder.Count);
        Assert.Equal(typeof(AllTypesObject), builder[nameof(AllTypesObject)].Type);

        var schemaToReplace = new ObjectSchema.Builder(nameof(AllTypesObject), ObjectSchema.ObjectType.RealmObject)
            .Add(Property.Primitive("Foo", RealmValueType.String))
            .Build();
        builder[nameof(AllTypesObject)] = schemaToReplace;

        Assert.Equal(1, builder.Count);
        Assert.Equal(schemaToReplace, builder[nameof(AllTypesObject)]);
        Assert.Null(builder[nameof(AllTypesObject)].Type);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchema()
    {
        var builder = new RealmSchema.Builder();

        var atoSchema = ObjectSchema.FromType(typeof(AllTypesObject));
        var personSchema = ObjectSchema.FromType(typeof(Person));

        builder.Add(atoSchema);
        builder.Add(personSchema);

        Assert.Equal(2, builder.Count);
        Assert.Equal(atoSchema, builder[nameof(AllTypesObject)]);
        Assert.Equal(personSchema, builder[nameof(Person)]);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchema_WhenDuplicate_Throws()
    {
        var builder = new RealmSchema.Builder();

        var schemaFoo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var schemaFooAgain = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();

        builder.Add(schemaFoo);

        Assert.Throws<ArgumentException>(() => builder.Add(schemaFoo));
        Assert.Throws<ArgumentException>(() => builder.Add(schemaFooAgain));

        Assert.Equal(1, builder.Count);
        Assert.Equal(schemaFoo, builder["Foo"]);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchema_ReturnsSameBuilderInstance()
    {
        var builder = new RealmSchema.Builder();

        var schemaFoo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();

        var returnedBuilder = builder.Add(schemaFoo);

        Assert.Same(builder, returnedBuilder);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchemaBuilder()
    {
        var builder = new RealmSchema.Builder();

        var fooBuilder = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Prop1", RealmValueType.String)
        };

        var barBuilder = new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Prop2", RealmValueType.Float)
        };

        builder.Add(fooBuilder);
        builder.Add(barBuilder);

        Assert.Equal(2, builder.Count);
        AssertEx.Equivalent(fooBuilder, builder["Foo"]);
        AssertEx.Equivalent(barBuilder, builder["Bar"]);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchemaBuilder_WhenDuplicate_Throws()
    {
        var builder = new RealmSchema.Builder();

        var fooBuilder = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Prop", RealmValueType.String)
        };

        var fooBuilderAgain = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject);

        builder.Add(fooBuilder);

        Assert.Throws<ArgumentException>(() => builder.Add(fooBuilder));
        Assert.Throws<ArgumentException>(() => builder.Add(fooBuilderAgain));

        Assert.Equal(1, builder.Count);
        AssertEx.Equivalent(fooBuilder, builder["Foo"]);
    }

    [Fact]
    public void RealmSchemaBuilder_AddObjectSchemaBuilder_ReturnsSameBuilderInstance()
    {
        var builder = new RealmSchema.Builder();

        var schemaFoo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject);

        var returnedBuilder = builder.Add(schemaFoo);

        Assert.Same(builder, returnedBuilder);
    }

    [Fact]
    public void RealmSchemaBuilder_AddType()
    {
        var builder = new RealmSchema.Builder();

        var atoType = typeof(AllTypesObject);
        var personType = typeof(Person);

        builder.Add(atoType);
        builder.Add(personType);

        Assert.Equal(2, builder.Count);
        Assert.Equal(atoType, builder[nameof(AllTypesObject)].Type);
        Assert.Equal(personType, builder[nameof(Person)].Type);
    }

    [Fact]
    public void RealmSchemaBuilder_AddType_WhenDuplicate_Throws()
    {
        var builder = new RealmSchema.Builder();

        var fooDuplicate = typeof(Foo.DuplicateClass);
        var barDuplicate = typeof(Bar.DuplicateClass);

        builder.Add(fooDuplicate);

        // Adding the same type should be ignored
        Assert.Null(Record.Exception(() => builder.Add(fooDuplicate)));
        var ex = Assert.Throws<ArgumentException>(() => builder.Add(barDuplicate))!;
        Assert.Contains(fooDuplicate.FullName!, ex.Message, StringComparison.Ordinal);
        Assert.Contains(barDuplicate.FullName!, ex.Message, StringComparison.Ordinal);

        Assert.Equal(1, builder.Count);
        Assert.Equal(fooDuplicate, builder[nameof(Foo.DuplicateClass)].Type);
    }

    [Fact]
    public void RealmSchemaBuilder_AddType_ReturnsSameBuilderInstance()
    {
        var builder = new RealmSchema.Builder();

        var returnedBuilder = builder.Add(typeof(AllTypesObject));

        Assert.Same(builder, returnedBuilder);
    }

    [Fact]
    public void RealmSchemaBuilder_Add_InvalidArguments()
    {
        var builder = new RealmSchema.Builder();

        Assert.Throws<ArgumentNullException>(() => builder.Add((ObjectSchema)null!));
        Assert.Throws<ArgumentNullException>(() => builder.Add((Type)null!));
        Assert.Throws<ArgumentNullException>(() => builder.Add((ObjectSchema.Builder)null!));
    }

    [Fact]
    public void RealmSchemaBuilder_ContainsItem_ReturnsTrueForMatches()
    {
        var fooBuilder = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject)
        {
            Property.Primitive("Bar", RealmValueType.Double)
        };

        var builder = new RealmSchema.Builder
        {
            fooBuilder
        };

        // Contains should return true for both the added property and an equivalent one
        Assert.True(builder.Contains(builder["Foo"]));

        // Should return false for different name or different instance
        Assert.False(builder.Contains(fooBuilder.Build()));
        Assert.False(builder.Contains(new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject).Build()));

        Assert.Throws<ArgumentNullException>(() => builder.Contains((ObjectSchema)null!));
    }

    [Fact]
    public void RealmSchemaBuilder_ContainsString_ReturnsTrueForMatches()
    {
        var builder = new RealmSchema.Builder
        {
            new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject)
        };

        Assert.True(builder.Contains("Foo"));
        Assert.False(builder.Contains("Bar"));

        Assert.Throws<ArgumentNullException>(() => builder.Contains((null as string)!));
    }

    [Fact]
    public void RealmSchemaBuilder_RemoveItem()
    {
        var foo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var bar = new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject).Build();
        var builder = new RealmSchema.Builder
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        Assert.True(builder.Remove(bar));
        Assert.Equal(1, builder.Count);

        Assert.Equal(foo, builder["Foo"]);
    }

    [Fact]
    public void RealmSchemaBuilder_RemoveItem_WhenItemIsNotEqual_DoesntRemove()
    {
        var foo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var bar = new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject).Build();
        var builder = new RealmSchema.Builder
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        var fooAgain = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        Assert.False(builder.Remove(fooAgain));
        Assert.False(builder.Remove(new ObjectSchema.Builder("FooFoo", ObjectSchema.ObjectType.RealmObject).Build()));

        Assert.Equal(2, builder.Count);
    }

    [Fact]
    public void RealmSchemaBuilder_RemoveString()
    {
        var foo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var bar = new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject).Build();
        var builder = new RealmSchema.Builder
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        Assert.True(builder.Remove("Bar"));
        Assert.Equal(1, builder.Count);

        Assert.Equal(foo, builder["Foo"]);
    }

    [Fact]
    public void RealmSchemaBuilder_RemoveString_WhenItemIsNotEquivalent_DoesntRemove()
    {
        var foo = new ObjectSchema.Builder("Foo", ObjectSchema.ObjectType.RealmObject).Build();
        var bar = new ObjectSchema.Builder("Bar", ObjectSchema.ObjectType.RealmObject).Build();
        var builder = new RealmSchema.Builder
        {
            foo,
            bar
        };

        Assert.Equal(2, builder.Count);

        Assert.False(builder.Remove("FooFoo"));

        Assert.Equal(2, builder.Count);
        Assert.Equal(foo, builder["Foo"]);
        Assert.Equal(bar, builder["Bar"]);
    }

    private static void ValidateBuiltSchema(ObjectSchema.Builder builder, params Property[] expectedProperties)
    {
        var schema = builder.Build();
        Assert.Equal("MyClass", schema.Name);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, schema.BaseType);
        Assert.Equal(expectedProperties.Length, schema.Count);

        foreach (var prop in expectedProperties)
        {
            Assert.True(schema.TryFindProperty(prop.Name, out var schemaProperty));
            Assert.Equal(prop, schemaProperty);
        }

        AssertEx.Equivalent(expectedProperties, schema);
    }

    public class TypeInfoTestCase
    {
        public Type Type { get; }

        public string ExpectedObjectName { get; }

        public TypeInfoTestCase(Type type, string expectedObjectName)
        {
            Type = type;
            ExpectedObjectName = expectedObjectName;
        }

        public override string ToString() => ExpectedObjectName;
    }

    public class FromTypeTestData
    {
        public Type Type { get; }

        public PropertyType InherentType { get; }

        public FromTypeTestData(Type type, PropertyType propertyType)
        {
            Type = type;
            InherentType = propertyType;
        }

        public override string? ToString() => Type.FullName;
    }

    public enum BclCollectionType
    {
        Array,
        List,
        HashSet
    }
}

public partial class RequiredPropertyClass : TestRealmObject
{
    public partial string FooRequired { get; set; }

    public RequiredPropertyClass()
    {
        FooRequired = string.Empty;
    }
}

[Explicit]
public partial class ExplicitClass : TestRealmObject
{
    public partial int Foo { get; set; }
}

public partial class IndexesClass : TestRealmObject
{
    [PrimaryKey]
    public partial ObjectId Id { get; set;  }

    [Indexed(IndexType.FullText)]
    public partial string? StringFts { get; set; }

    [Indexed(IndexType.General)]
    public partial string? StringGeneral { get; set; }

    [Indexed]
    public partial string? StringDefault { get; set; }

    public partial string? StringNone { get; set; }

    [Indexed(IndexType.General)]
    public partial int IntGeneral { get; set; }

    [Indexed]
    public partial int IntDefault { get; set; }

    public partial int IntNone { get; set; }
}
