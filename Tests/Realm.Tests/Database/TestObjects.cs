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

using TestEmbeddedObject = Realms.IEmbeddedObject;
using TestRealmObject = Realms.IRealmObject;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using MongoDB.Bson;
using Realms.Tests.Database;

namespace Realms.Tests
{
    public partial class AllTypesObject : TestRealmObject
    {
        public partial char CharProperty { get; set; }

        public partial byte ByteProperty { get; set; }

        public partial short Int16Property { get; set; }

        public partial int Int32Property { get; set; }

        public partial long Int64Property { get; set; }

        public partial float SingleProperty { get; set; }

        public partial double DoubleProperty { get; set; }

        public partial bool BooleanProperty { get; set; }

        public partial DateTimeOffset DateTimeOffsetProperty { get; set; }

        public partial decimal DecimalProperty { get; set; }

        public partial Decimal128 Decimal128Property { get; set; }

        public partial ObjectId ObjectIdProperty { get; set; }

        public partial Guid GuidProperty { get; set; }

        public partial string RequiredStringProperty { get; set; }

        public partial string? StringProperty { get; set; }

        public partial byte[]? ByteArrayProperty { get; set; }

        public partial char? NullableCharProperty { get; set; }

        public partial byte? NullableByteProperty { get; set; }

        public partial short? NullableInt16Property { get; set; }

        public partial int? NullableInt32Property { get; set; }

        public partial long? NullableInt64Property { get; set; }

        public partial float? NullableSingleProperty { get; set; }

        public partial double? NullableDoubleProperty { get; set; }

        public partial bool? NullableBooleanProperty { get; set; }

        public partial DateTimeOffset? NullableDateTimeOffsetProperty { get; set; }

        public partial decimal? NullableDecimalProperty { get; set; }

        public partial Decimal128? NullableDecimal128Property { get; set; }

        public partial ObjectId? NullableObjectIdProperty { get; set; }

        public partial Guid? NullableGuidProperty { get; set; }

        public partial RealmInteger<byte> ByteCounterProperty { get; set; }

        public partial RealmInteger<short> Int16CounterProperty { get; set; }

        public partial RealmInteger<int> Int32CounterProperty { get; set; }

        public partial RealmInteger<long> Int64CounterProperty { get; set; }

        public partial RealmValue RealmValueProperty { get; set; }

        public AllTypesObject()
        {
            RequiredStringProperty = string.Empty;
        }
    }

    public partial class DecimalsObject : TestRealmObject
    {
        public partial decimal DecimalValue { get; set; }

        public partial Decimal128 Decimal128Value { get; set; }
    }

    public partial class ListsObject : TestRealmObject
    {
        public partial IList<char> CharList { get; }

        public partial IList<byte> ByteList { get; }

        public partial IList<short> Int16List { get; }

        public partial IList<int> Int32List { get; }

        public partial IList<long> Int64List { get; }

        public partial IList<float> SingleList { get; }

        public partial IList<double> DoubleList { get; }

        public partial IList<bool> BooleanList { get; }

        public partial IList<decimal> DecimalList { get; }

        public partial IList<Decimal128> Decimal128List { get; }

        public partial IList<ObjectId> ObjectIdList { get; }

        public partial IList<Guid> GuidList { get; }

        public partial IList<string> StringList { get; }

        public partial IList<byte[]> ByteArrayList { get; }

        public partial IList<DateTimeOffset> DateTimeOffsetList { get; }

        public partial IList<char?> NullableCharList { get; }

        public partial IList<byte?> NullableByteList { get; }

        public partial IList<short?> NullableInt16List { get; }

        public partial IList<int?> NullableInt32List { get; }

        public partial IList<long?> NullableInt64List { get; }

        public partial IList<float?> NullableSingleList { get; }

        public partial IList<double?> NullableDoubleList { get; }

        public partial IList<bool?> NullableBooleanList { get; }

        public partial IList<DateTimeOffset?> NullableDateTimeOffsetList { get; }

        public partial IList<decimal?> NullableDecimalList { get; }

        public partial IList<Decimal128?> NullableDecimal128List { get; }

        public partial IList<ObjectId?> NullableObjectIdList { get; }

        public partial IList<Guid?> NullableGuidList { get; }

        public partial IList<string?> NullableStringList { get; }

        public partial IList<byte[]?> NullableByteArrayList { get; }

        public partial IList<RealmValue> RealmValueList { get; }
    }

    public partial class CollectionsObject : TestRealmObject
    {
        public partial ISet<char> CharSet { get; }

        public partial ISet<byte> ByteSet { get; }

        public partial ISet<short> Int16Set { get; }

        public partial ISet<int> Int32Set { get; }

        public partial ISet<long> Int64Set { get; }

        public partial ISet<float> SingleSet { get; }

        public partial ISet<double> DoubleSet { get; }

        public partial ISet<bool> BooleanSet { get; }

        public partial ISet<decimal> DecimalSet { get; }

        public partial ISet<Decimal128> Decimal128Set { get; }

        public partial ISet<ObjectId> ObjectIdSet { get; }

        public partial ISet<string> StringSet { get; }

        public partial ISet<string?> NullableStringSet { get; }

        public partial ISet<byte[]> ByteArraySet { get; }

        public partial ISet<byte[]?> NullableByteArraySet { get; }

        public partial ISet<DateTimeOffset> DateTimeOffsetSet { get; }

        public partial ISet<char?> NullableCharSet { get; }

        public partial ISet<byte?> NullableByteSet { get; }

        public partial ISet<short?> NullableInt16Set { get; }

        public partial ISet<int?> NullableInt32Set { get; }

        public partial ISet<long?> NullableInt64Set { get; }

        public partial ISet<float?> NullableSingleSet { get; }

        public partial ISet<double?> NullableDoubleSet { get; }

        public partial ISet<bool?> NullableBooleanSet { get; }

        public partial ISet<DateTimeOffset?> NullableDateTimeOffsetSet { get; }

        public partial ISet<decimal?> NullableDecimalSet { get; }

        public partial ISet<Decimal128?> NullableDecimal128Set { get; }

        public partial ISet<ObjectId?> NullableObjectIdSet { get; }

        public partial ISet<IntPropertyObject> ObjectSet { get; }

        public partial ISet<RealmValue> RealmValueSet { get; }

        public partial IList<char> CharList { get; }

        public partial IList<byte> ByteList { get; }

        public partial IList<short> Int16List { get; }

        public partial IList<int> Int32List { get; }

        public partial IList<long> Int64List { get; }

        public partial IList<float> SingleList { get; }

        public partial IList<double> DoubleList { get; }

        public partial IList<bool> BooleanList { get; }

        public partial IList<decimal> DecimalList { get; }

        public partial IList<Decimal128> Decimal128List { get; }

        public partial IList<ObjectId> ObjectIdList { get; }

        public partial IList<string> StringList { get; }

        public partial IList<string?> NullableStringList { get; }

        public partial IList<byte[]> ByteArrayList { get; }

        public partial IList<byte[]?> NullableByteArrayList { get; }

        public partial IList<DateTimeOffset> DateTimeOffsetList { get; }

        public partial IList<char?> NullableCharList { get; }

        public partial IList<byte?> NullableByteList { get; }

        public partial IList<short?> NullableInt16List { get; }

        public partial IList<int?> NullableInt32List { get; }

        public partial IList<long?> NullableInt64List { get; }

        public partial IList<float?> NullableSingleList { get; }

        public partial IList<double?> NullableDoubleList { get; }

        public partial IList<bool?> NullableBooleanList { get; }

        public partial IList<DateTimeOffset?> NullableDateTimeOffsetList { get; }

        public partial IList<decimal?> NullableDecimalList { get; }

        public partial IList<Decimal128?> NullableDecimal128List { get; }

        public partial IList<ObjectId?> NullableObjectIdList { get; }

        public partial IList<IntPropertyObject> ObjectList { get; }

        public partial IList<EmbeddedIntPropertyObject> EmbeddedObjectList { get; }

        public partial IList<RealmValue> RealmValueList { get; }

        public partial IDictionary<string, char> CharDict { get; }

        public partial IDictionary<string, byte> ByteDict { get; }

        public partial IDictionary<string, short> Int16Dict { get; }

        public partial IDictionary<string, int> Int32Dict { get; }

        public partial IDictionary<string, long> Int64Dict { get; }

        public partial IDictionary<string, float> SingleDict { get; }

        public partial IDictionary<string, double> DoubleDict { get; }

        public partial IDictionary<string, bool> BooleanDict { get; }

        public partial IDictionary<string, decimal> DecimalDict { get; }

        public partial IDictionary<string, Decimal128> Decimal128Dict { get; }

        public partial IDictionary<string, ObjectId> ObjectIdDict { get; }

        public partial IDictionary<string, string> StringDict { get; }

        public partial IDictionary<string, string?> NullableStringDict { get; }

        public partial IDictionary<string, byte[]> ByteArrayDict { get; }

        public partial IDictionary<string, byte[]?> NullableByteArrayDict { get; }

        public partial IDictionary<string, DateTimeOffset> DateTimeOffsetDict { get; }

        public partial IDictionary<string, char?> NullableCharDict { get; }

        public partial IDictionary<string, byte?> NullableByteDict { get; }

        public partial IDictionary<string, short?> NullableInt16Dict { get; }

        public partial IDictionary<string, int?> NullableInt32Dict { get; }

        public partial IDictionary<string, long?> NullableInt64Dict { get; }

        public partial IDictionary<string, float?> NullableSingleDict { get; }

        public partial IDictionary<string, double?> NullableDoubleDict { get; }

        public partial IDictionary<string, bool?> NullableBooleanDict { get; }

        public partial IDictionary<string, DateTimeOffset?> NullableDateTimeOffsetDict { get; }

        public partial IDictionary<string, decimal?> NullableDecimalDict { get; }

        public partial IDictionary<string, Decimal128?> NullableDecimal128Dict { get; }

        public partial IDictionary<string, ObjectId?> NullableObjectIdDict { get; }

        public partial IDictionary<string, IntPropertyObject?> ObjectDict { get; }

        public partial IDictionary<string, RealmValue> RealmValueDict { get; }
    }

    // This is a stripped-down version of SetsObject because Sync doesn't support
    // collections of nullable primitives
    public partial class SyncCollectionsObject : TestRealmObject
    {
        [MapTo("_id")]
        [PrimaryKey]
        public partial ObjectId Id { get; private set; }

        public partial Guid GuidProperty { get; set; }

        public partial IList<char> CharList { get; }

        public partial IList<byte> ByteList { get; }

        public partial IList<short> Int16List { get; }

        public partial IList<int> Int32List { get; }

        public partial IList<long> Int64List { get; }

        public partial IList<float> FloatList { get; }

        public partial IList<double> DoubleList { get; }

        public partial IList<bool> BooleanList { get; }

        public partial IList<decimal> DecimalList { get; }

        public partial IList<Decimal128> Decimal128List { get; }

        public partial IList<ObjectId> ObjectIdList { get; }

        public partial IList<string> StringList { get; }

        public partial IList<byte[]> ByteArrayList { get; }

        public partial IList<DateTimeOffset> DateTimeOffsetList { get; }

        public partial IList<IntPropertyObject> ObjectList { get; }

        public partial IList<EmbeddedIntPropertyObject> EmbeddedObjectList { get; }

        public partial IList<RealmValue> RealmValueList { get; }

        public partial ISet<char> CharSet { get; }

        public partial ISet<byte> ByteSet { get; }

        public partial ISet<short> Int16Set { get; }

        public partial ISet<int> Int32Set { get; }

        public partial ISet<long> Int64Set { get; }

        public partial ISet<float> FloatSet { get; }

        public partial ISet<double> DoubleSet { get; }

        public partial ISet<bool> BooleanSet { get; }

        public partial ISet<decimal> DecimalSet { get; }

        public partial ISet<Decimal128> Decimal128Set { get; }

        public partial ISet<ObjectId> ObjectIdSet { get; }

        public partial ISet<string> StringSet { get; }

        public partial ISet<byte[]> ByteArraySet { get; }

        public partial ISet<DateTimeOffset> DateTimeOffsetSet { get; }

        public partial ISet<IntPropertyObject> ObjectSet { get; }

        public partial ISet<RealmValue> RealmValueSet { get; }

        public partial IDictionary<string, char> CharDict { get; }

        public partial IDictionary<string, byte> ByteDict { get; }

        public partial IDictionary<string, short> Int16Dict { get; }

        public partial IDictionary<string, int> Int32Dict { get; }

        public partial IDictionary<string, long> Int64Dict { get; }

        public partial IDictionary<string, float> FloatDict { get; }

        public partial IDictionary<string, double> DoubleDict { get; }

        public partial IDictionary<string, bool> BooleanDict { get; }

        public partial IDictionary<string, decimal> DecimalDict { get; }

        public partial IDictionary<string, Decimal128> Decimal128Dict { get; }

        public partial IDictionary<string, ObjectId> ObjectIdDict { get; }

        public partial IDictionary<string, string> StringDict { get; }

        public partial IDictionary<string, byte[]> ByteArrayDict { get; }

        public partial IDictionary<string, DateTimeOffset> DateTimeOffsetDict { get; }

        public partial IDictionary<string, IntPropertyObject?> ObjectDict { get; }

        public partial IDictionary<string, EmbeddedIntPropertyObject?> EmbeddedObjectDict { get; }

        public partial IDictionary<string, RealmValue> RealmValueDict { get; }

        public SyncCollectionsObject()
        {
            Id = ObjectId.GenerateNewId();
        }
    }

    // This is a stripped-down version of SetsObject because Sync doesn't support
    // collections of nullable primitives
    public partial class SyncAllTypesObject : TestRealmObject
    {
        [MapTo("_id")]
        [PrimaryKey]
        public partial ObjectId Id { get; set; }

        public partial char CharProperty { get; set; }

        public partial byte ByteProperty { get; set; }

        public partial short Int16Property { get; set; }

        public partial int Int32Property { get; set; }

        public partial long Int64Property { get; set; }

        public partial float FloatProperty { get; set; }

        public partial double DoubleProperty { get; set; }

        public partial bool BooleanProperty { get; set; }

        public partial DateTimeOffset DateTimeOffsetProperty { get; set; }

        public partial decimal DecimalProperty { get; set; }

        public partial Decimal128 Decimal128Property { get; set; }

        public partial ObjectId ObjectIdProperty { get; set; }

        public partial Guid GuidProperty { get; set; }

        public partial string? StringProperty { get; set; }

        public partial byte[]? ByteArrayProperty { get; set; }

        public partial RealmValue RealmValueProperty { get; set; }

        public partial IntPropertyObject? ObjectProperty { get; set; }

        public partial EmbeddedIntPropertyObject? EmbeddedObjectProperty { get; set; }

        public SyncAllTypesObject()
        {
            Id = ObjectId.GenerateNewId();
        }
    }

    public partial class DictionariesObject : TestRealmObject
    {
        public partial IDictionary<string, char> CharDictionary { get; }

        public partial IDictionary<string, byte> ByteDictionary { get; }

        public partial IDictionary<string, short> Int16Dictionary { get; }

        public partial IDictionary<string, int> Int32Dictionary { get; }

        public partial IDictionary<string, long> Int64Dictionary { get; }

        public partial IDictionary<string, float> SingleDictionary { get; }

        public partial IDictionary<string, double> DoubleDictionary { get; }

        public partial IDictionary<string, bool> BooleanDictionary { get; }

        public partial IDictionary<string, decimal> DecimalDictionary { get; }

        public partial IDictionary<string, Decimal128> Decimal128Dictionary { get; }

        public partial IDictionary<string, ObjectId> ObjectIdDictionary { get; }

        public partial IDictionary<string, string> StringDictionary { get; }

        public partial IDictionary<string, string?> NullableStringDictionary { get; }

        public partial IDictionary<string, byte[]> ByteArrayDictionary { get; }

        public partial IDictionary<string, DateTimeOffset> DateTimeOffsetDictionary { get; }

        public partial IDictionary<string, char?> NullableCharDictionary { get; }

        public partial IDictionary<string, byte?> NullableByteDictionary { get; }

        public partial IDictionary<string, short?> NullableInt16Dictionary { get; }

        public partial IDictionary<string, int?> NullableInt32Dictionary { get; }

        public partial IDictionary<string, long?> NullableInt64Dictionary { get; }

        public partial IDictionary<string, float?> NullableSingleDictionary { get; }

        public partial IDictionary<string, double?> NullableDoubleDictionary { get; }

        public partial IDictionary<string, bool?> NullableBooleanDictionary { get; }

        public partial IDictionary<string, DateTimeOffset?> NullableDateTimeOffsetDictionary { get; }

        public partial IDictionary<string, decimal?> NullableDecimalDictionary { get; }

        public partial IDictionary<string, Decimal128?> NullableDecimal128Dictionary { get; }

        public partial IDictionary<string, ObjectId?> NullableObjectIdDictionary { get; }

        public partial IDictionary<string, byte[]?> NullableBinaryDictionary { get; }

        public partial IDictionary<string, byte[]> BinaryDictionary { get; }

        public partial IDictionary<string, IntPropertyObject?> ObjectDictionary { get; }

        public partial IDictionary<string, EmbeddedIntPropertyObject?> EmbeddedObjectDictionary { get; }

        public partial IDictionary<string, RealmValue> RealmValueDictionary { get; }
    }

    public partial class CounterObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }

        public partial RealmInteger<byte> ByteProperty { get; set; }

        public partial RealmInteger<short> Int16Property { get; set; }

        public partial RealmInteger<int> Int32Property { get; set; }

        public partial RealmInteger<long> Int64Property { get; set; }

        public partial RealmInteger<byte>? NullableByteProperty { get; set; }

        public partial RealmInteger<short>? NullableInt16Property { get; set; }

        public partial RealmInteger<int>? NullableInt32Property { get; set; }

        public partial RealmInteger<long>? NullableInt64Property { get; set; }

        public override string ToString() => Id.ToString();
    }

    public partial class ObjectIdPrimaryKeyWithValueObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId Id { get; set; }

        public partial string? StringValue { get; set; }

        public ObjectIdPrimaryKeyWithValueObject()
        {
            Id = ObjectId.GenerateNewId();
        }
    }

    public partial class IntPrimaryKeyWithValueObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }

        public partial string? StringValue { get; set; }
    }

    public partial class PrimaryKeyCharObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial char Id { get; set; }
    }

    public partial class PrimaryKeyByteObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial byte Id { get; set; }
    }

    public partial class PrimaryKeyInt16Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial short Id { get; set; }
    }

    public partial class PrimaryKeyInt32Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }
    }

    public partial class PrimaryKeyInt64Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial long Id { get; set; }
    }

    public partial class PrimaryKeyStringObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial string? Id { get; set; }

        public partial string? Value { get; set; }
    }

    public partial class RequiredPrimaryKeyStringObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial string Id { get; set; }

        public partial string? Value { get; set; }
    }

    public partial class PrimaryKeyObjectIdObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId Id { get; set; }
    }

    public partial class PrimaryKeyGuidObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial Guid Id { get; set; }
    }

    public partial class PrimaryKeyNullableCharObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial char? Id { get; set; }
    }

    public partial class PrimaryKeyNullableByteObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial byte? Id { get; set; }
    }

    public partial class PrimaryKeyNullableInt16Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial short? Id { get; set; }
    }

    public partial class PrimaryKeyNullableInt32Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int? Id { get; set; }
    }

    public partial class PrimaryKeyNullableInt64Object : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial long? Id { get; set; }
    }

    public partial class PrimaryKeyNullableObjectIdObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId? Id { get; set; }
    }

    public partial class PrimaryKeyNullableGuidObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial Guid? Id { get; set; }
    }

    public partial class ClassWithUnqueryableMembers : TestRealmObject
    {
        public partial string? RealPropertyToSatisfyWeaver { get; set; }

        public string? PublicField;

        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "This is intentionally an instance method.")]
        public string? PublicMethod()
        {
            return null;
        }

        [Ignored]
        public string? IgnoredProperty { get; set; }

        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "This is intentionally an instance property.")]
        public string? NonAutomaticProperty => null;

        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "This is intentionally an instance property.")]
        public string? PropertyWithOnlyGet
        {
            get
            {
                return null;
            }
        }

        public partial Person? RealmObjectProperty { get; set; }

        public partial IList<Person> RealmListProperty { get; }

        public partial string? FirstName { get; set; }

        [Backlink(nameof(UnqueryableBacklinks.Parent))]
        public partial IQueryable<UnqueryableBacklinks> BacklinkProperty { get; }

        public static string? StaticProperty { get; set; }
    }

    public partial class UnqueryableBacklinks : TestRealmObject
    {
        public partial ClassWithUnqueryableMembers? Parent { get; set; }
    }

    public partial class Dog : TestRealmObject
    {
        public partial string? Name { get; set; }

        public partial string? Color { get; set; }

        public partial bool Vaccinated { get; set; }

        public partial int Age { get; set; }

        [Backlink(nameof(Owner.ListOfDogs))]
        public partial IQueryable<Owner> Owners { get; }
    }

    public partial class Owner : TestRealmObject
    {
        public partial string? Name { get; set; }

        public partial Dog? TopDog { get; set; }

        public partial IList<Dog> ListOfDogs { get; }

        public partial ISet<Dog> SetOfDogs { get; }

        public partial IDictionary<string, Dog?> DictOfDogs { get; }
    }

    // A copy of Owner that verifies that different objects referring to the same type (Dog)
    // results in the correct backlink count being calculated
    public partial class Walker : TestRealmObject
    {
        public partial string? Name { get; set; }

        public partial Dog? TopDog { get; set; }

        public partial IList<Dog> ListOfDogs { get; }

        public partial ISet<Dog> SetOfDogs { get; }
    }

    public partial class RequiredStringObject : TestRealmObject
    {
        public partial string String { get; set; }
    }

    public partial class ContainerObject : TestRealmObject
    {
        public partial IList<IntPropertyObject> Items { get; }
    }

    public partial class IntPropertyObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId Id { get; private set; }

        public partial int Int { get; set; }

        public partial Guid GuidProperty { get; set; }

        [Backlink(nameof(SyncCollectionsObject.ObjectList))]
        public partial IQueryable<SyncCollectionsObject> ContainingCollections { get; }

        public IntPropertyObject()
        {
            Id = ObjectId.GenerateNewId();
        }

        public override string ToString() => $"Int: {Int}";
    }

    public partial class ObjectWithObjectProperties : TestRealmObject
    {
        public partial IntPropertyObject? StandaloneObject { get; set; }

        public partial EmbeddedIntPropertyObject? EmbeddedObject { get; set; }
    }

    public partial class EmbeddedIntPropertyObject : TestEmbeddedObject
    {
        public partial int Int { get; set; }

        public override string ToString() => $"Int: {Int}";
    }

    public partial class RecursiveBacklinksObject : TestRealmObject
    {
        public partial int Id { get; set; }

        public partial RecursiveBacklinksObject? Parent { get; set; }

        [Backlink(nameof(Parent))]
        public partial IQueryable<RecursiveBacklinksObject> Children { get; }
    }

    public partial class RemappedPropertiesObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("id")]
        public partial int Id { get; set; }

        [MapTo("name")]
        public partial string? Name { get; set; }
    }

    [MapTo("__RemappedTypeObject")]
    public partial class RemappedTypeObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial RemappedTypeObject? NormalLink { get; set; }

        [MapTo("__mappedLink")]
        public partial RemappedTypeObject? MappedLink { get; set; }

        public partial IList<RemappedTypeObject> NormalList { get; }

        [MapTo("__mappedList")]
        public partial IList<RemappedTypeObject> MappedList { get; }

        [Backlink(nameof(NormalLink))]
        public partial IQueryable<RemappedTypeObject> NormalBacklink { get; }

        [Backlink(nameof(MappedLink))]
        [MapTo("__mappedBacklink")]
        public partial IQueryable<RemappedTypeObject> MappedBacklink { get; }
    }

    public partial class ObjectWithRequiredStringList : TestRealmObject
    {
        public partial IList<string> Strings { get; }
    }

    public partial class ObjectWithEmbeddedProperties : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId PrimaryKey { get; set; }

        public partial EmbeddedAllTypesObject? AllTypesObject { get; set; }

        public partial EmbeddedLevel1? RecursiveObject { get; set; }

        public partial IList<EmbeddedAllTypesObject> ListOfAllTypesObjects { get; }

        public partial IDictionary<string, EmbeddedAllTypesObject?> DictionaryOfAllTypesObjects { get; }

        public ObjectWithEmbeddedProperties()
        {
            PrimaryKey = ObjectId.GenerateNewId();
        }
    }

    public partial class EmbeddedAllTypesObject : TestEmbeddedObject
    {
        public partial char CharProperty { get; set; }

        public partial byte ByteProperty { get; set; }

        public partial short Int16Property { get; set; }

        public partial int Int32Property { get; set; }

        public partial long Int64Property { get; set; }

        public partial float SingleProperty { get; set; }

        public partial double DoubleProperty { get; set; }

        public partial decimal DecimalProperty { get; set; }

        public partial Decimal128 Decimal128Property { get; set; }

        public partial bool BooleanProperty { get; set; }

        public partial string? StringProperty { get; set; }

        public partial DateTimeOffset DateTimeOffsetProperty { get; set; }

        public partial ObjectId ObjectIdProperty { get; set; }

        public partial Guid GuidProperty { get; set; }

        public partial byte[]? ByteArrayProperty { get; set; }

        public partial char? NullableCharProperty { get; set; }

        public partial byte? NullableByteProperty { get; set; }

        public partial short? NullableInt16Property { get; set; }

        public partial int? NullableInt32Property { get; set; }

        public partial long? NullableInt64Property { get; set; }

        public partial float? NullableSingleProperty { get; set; }

        public partial double? NullableDoubleProperty { get; set; }

        public partial bool? NullableBooleanProperty { get; set; }

        public partial decimal? NullableDecimalProperty { get; set; }

        public partial Decimal128? NullableDecimal128Property { get; set; }

        public partial DateTimeOffset? NullableDateTimeOffsetProperty { get; set; }

        public partial RealmInteger<byte> ByteCounterProperty { get; set; }

        public partial RealmInteger<short> Int16CounterProperty { get; set; }

        public partial RealmInteger<int> Int32CounterProperty { get; set; }

        public partial RealmInteger<long> Int64CounterProperty { get; set; }

        public partial RealmInteger<byte>? NullableByteCounterProperty { get; set; }

        public partial RealmInteger<short>? NullableInt16CounterProperty { get; set; }

        public partial RealmInteger<int>? NullableInt32CounterProperty { get; set; }

        public partial RealmInteger<long>? NullableInt64CounterProperty { get; set; }

        [Backlink(nameof(ObjectWithEmbeddedProperties.AllTypesObject))]
        public partial IQueryable<ObjectWithEmbeddedProperties> ContainersObjects { get; }
    }

    public partial class EmbeddedLevel1 : TestEmbeddedObject
    {
        public partial string? String { get; set; }

        public partial EmbeddedLevel2? Child { get; set; }

        public partial IList<EmbeddedLevel2> Children { get; }
    }

    public partial class EmbeddedLevel2 : TestEmbeddedObject
    {
        public partial string? String { get; set; }

        public partial EmbeddedLevel3? Child { get; set; }

        public partial IList<EmbeddedLevel3> Children { get; }
    }

    public partial class EmbeddedLevel3 : TestEmbeddedObject
    {
        public partial string? String { get; set; }
    }

    public partial class HugeSyncObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial ObjectId Id { get; set; }

        public partial byte[]? Data { get; set; }

        public HugeSyncObject()
        {
            Id = ObjectId.GenerateNewId();
        }

        public HugeSyncObject(int dataSize)
        {
            Id = ObjectId.GenerateNewId();

            var data = new byte[dataSize];
            TestHelpers.Random.NextBytes(data);
            Data = data;
        }
    }

    public partial class RealmValueObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }

        public partial RealmValue RealmValueProperty { get; set; }

        public partial IList<RealmValue> RealmValueList { get; }

        public partial ISet<RealmValue> RealmValueSet { get; }

        public partial IDictionary<string, RealmValue> RealmValueDictionary { get; }

        public partial IDictionary<string, int> TestDict { get; }

        public RealmValueObject()
        {
            Id = TestHelpers.Random.Next();
        }
    }

    public partial class IndexedRealmValueObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial int Id { get; set; }

        [Indexed]
        public partial RealmValue RealmValueProperty { get; set; }

        public IndexedRealmValueObject()
        {
            Id = TestHelpers.Random.Next();
        }
    }

    public partial class LinksObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        public partial string Id { get; private set; }

        public partial int Value { get; set; }

        public partial LinksObject? Link { get; set; }

        public partial IList<LinksObject> List { get; }

        public partial ISet<LinksObject> Set { get; }

        public partial IDictionary<string, LinksObject?> Dictionary { get; }

        public LinksObject(string id)
        {
            Id = id;
        }

    }

    public partial class ObjectWithFtsIndex : TestRealmObject
    {
        [PrimaryKey]
        public partial string Title { get; set; }

        [Indexed(IndexType.FullText)]
        public partial string Summary { get; set; }

        [Indexed(IndexType.FullText)]
        public partial string? NullableSummary { get; set; }

        public ObjectWithFtsIndex(string title, string summary)
        {
            Summary = string.Empty;

            Title = title;
            Summary = summary;
            NullableSummary = summary;
        }

    }

    [Explicit]
    public partial class PrivatePrimaryKeyObject : TestRealmObject
    {
        [PrimaryKey]
        [MapTo("_id")]
        private partial string Id { get; set; }

        public partial string? Value { get; set; }

        public PrivatePrimaryKeyObject()
        {
            Id = ObjectId.GenerateNewId().ToString();
        }

        public string GetId() => Id;
    }
}
