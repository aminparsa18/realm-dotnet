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
using System.Linq;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class AccessTests : RealmInstanceTest
{
    [Theory]
    [TestCaseSource(nameof(SetAndGetValueCases))]
    public void SetAndGetValue(string propertyName, object propertyValue)
    {
        var ato = _realm.Write(() =>
        {
            var result = _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });

            TestHelpers.SetPropertyValue(result, propertyName, propertyValue);

            return result;
        });

        Assert.Equal(propertyValue, TestHelpers.GetPropertyValue(ato, propertyName));
    }

    public static object[] SetAndGetValueCases =
    {
        new object[] { "CharProperty", '0' },
        new object[] { "ByteProperty", (byte)100 },
        new object[] { "Int16Property", (short)100 },
        new object[] { "Int32Property", 100 },
        new object[] { "Int64Property", 100L },
        new object[] { "SingleProperty", 123.123f },
        new object[] { "DoubleProperty", 123.123 },
        new object[] { "BooleanProperty", true },
        new object[] { "ByteArrayProperty", new byte[] { 0xde, 0xad, 0xbe, 0xef } },
        new object[] { "ByteArrayProperty", Array.Empty<byte>() },
        new object[] { "StringProperty", "hello" },
        new object[] { "DateTimeOffsetProperty", new DateTimeOffset(1956, 6, 1, 0, 0, 0, TimeSpan.Zero) },
        new object[] { "DecimalProperty", 123.456M },
        new object[] { "DecimalProperty", decimal.MinValue },
        new object[] { "DecimalProperty", decimal.MaxValue },
        new object[] { "DecimalProperty", decimal.One },
        new object[] { "DecimalProperty", decimal.MinusOne },
        new object[] { "DecimalProperty", decimal.Zero },
        new object[] { "Decimal128Property", System.Convert.ToDecimal(564.42343424323) },
        new object[] { "Decimal128Property", System.Convert.ToDecimal(decimal.MinValue) },
        new object[] { "Decimal128Property", System.Convert.ToDecimal(decimal.MaxValue) },
        new object[] { "Decimal128Property", decimal.MinValue },
        new object[] { "Decimal128Property", decimal.MaxValue },
        new object[] { "Decimal128Property", decimal.Zero },
        new object[] { "ObjectIdProperty", ObjectId.Empty },
        new object[] { "ObjectIdProperty", new ObjectId("5f63e882536de46d71877979") },
        new object[] { "GuidProperty", Guid.Empty },
        new object[] { "GuidProperty", Guid.Parse("{C4EC8CEF-D62A-405E-83BB-B0A3D8DABB36}") },
    };

    [Theory]
    [TestCaseSource(nameof(SetAndReplaceWithNullCases))]
    public void SetValueAndReplaceWithNull(string propertyName, object propertyValue)
    {
        var ato = _realm.Write(() =>
        {
            var result = _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });

            TestHelpers.SetPropertyValue(result, propertyName, propertyValue);

            return result;
        });

        Assert.Equal(propertyValue, TestHelpers.GetPropertyValue(ato, propertyName));

        _realm.Write(() =>
        {
            TestHelpers.SetPropertyValue(ato, propertyName, null);
        });

        Assert.Null(TestHelpers.GetPropertyValue(ato, propertyName));
    }

    public static object[] SetAndReplaceWithNullCases =
    {
        new object[] { "NullableCharProperty", '0' },
        new object[] { "NullableByteProperty", (byte)100 },
        new object[] { "NullableInt16Property", (short)100 },
        new object[] { "NullableInt32Property", 100 },
        new object[] { "NullableInt64Property", 100L },
        new object[] { "NullableSingleProperty", 123.123f },
        new object[] { "NullableDoubleProperty", 123.123 },
        new object[] { "NullableBooleanProperty", true },
        new object[] { "NullableDecimalProperty", 123.456M },
        new object[] { "NullableDecimal128Property", System.Convert.ToDecimal(123.456) },
        new object[] { "ByteArrayProperty", new byte[] { 0xde, 0xad, 0xbe, 0xef } },
        new object[] { "ByteArrayProperty", Array.Empty<byte>() },
        new object[] { "StringProperty", "hello" },
        new object[] { "StringProperty", string.Empty },
        new object[] { "NullableDateTimeOffsetProperty", new DateTimeOffset(1956, 6, 1, 0, 0, 0, TimeSpan.Zero) },
        new object[] { "NullableObjectIdProperty", new ObjectId("5f63e882536de46d71877979") },
        new object[] { "NullableGuidProperty", Guid.Parse("{C4EC8CEF-D62A-405E-83BB-B0A3D8DABB36}") }
    };

    [Fact]
    public void AccessingRemovedObjectShouldThrow()
    {
        // Arrange
        var person = _realm.Write(() =>
        {
            var result = _realm.Add(new Person());

            // Create another object to ensure there is a row in the db after deleting p1.
            _realm.Add(new Person());

            _realm.Remove(result);

            return result;
        });

        // Act and assert
        Assert.Throws<RealmInvalidObjectException>(() => _ = person.FirstName);
    }

    [Fact]
    public void AccessingObject_WhenRealmIsClosed_ShouldThrow()
    {
        var person = _realm.Write(() => _realm.Add(new Person()));
        _realm.Dispose();

        Assert.Throws<RealmClosedException>(() => _ = person.FirstName);
    }

    [Fact]
    public void AccessingObject_WhenRealmIsClosedWhileAnotherInstanceIsOpen_WhenShouldThrow()
    {
        var sameRealm = GetRealm(_realm.Config);

        var person = _realm.Write(() => _realm.Add(new Person()));
        var samePerson = sameRealm.All<Person>().Single();

        _realm.Dispose();

        Assert.Throws<RealmClosedException>(() => _ = person.FirstName);
        Assert.Null(Record.Exception(() => _ = samePerson.FirstName));
    }

    private void TestAccessingCollection_WhenRealmIsClosed<T>(Action<CollectionsObject> populate, Func<CollectionsObject, IRealmCollection<T>> getter)
    {
        var collection = _realm.Write(() =>
        {
            var obj = _realm.Add(new CollectionsObject());
            populate(obj);

            return getter(obj);
        });

        _realm.Dispose();
        Realm.DeleteRealm(_realm.Config);

        Assert.Throws<RealmClosedException>(() => _ = collection[0]);
    }

    private void TestAccessingCollection_WhenRealmIsClosedWhileAnotherInstanceIsOpen<T>(Action<CollectionsObject> populate, Func<CollectionsObject, IRealmCollection<T>> getter)
    {
        var sameRealm = GetRealm(_realm.Config);

        var collection = _realm.Write(() =>
        {
            var obj = _realm.Add(new CollectionsObject());
            populate(obj);

            return getter(obj);
        });

        var sameCollection = getter(sameRealm.All<CollectionsObject>().Single());

        _realm.Dispose();

        Assert.Throws<RealmClosedException>(() => _ = collection[0]);
        Assert.Null(Record.Exception(() => _ = sameCollection[0]));
    }

    [Fact]
    public void AccessingList_WhenRealmIsClosed_ShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosed(obj =>
        {
            obj.StringList.Add("foo");
        }, obj => obj.StringList.AsRealmCollection());
    }

    [Fact]
    public void AccessingList_WhenRealmIsClosedWhileAnotherInstanceIsOpen_WhenShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosedWhileAnotherInstanceIsOpen(obj =>
        {
            obj.StringList.Add("foo");
        }, obj => obj.StringList.AsRealmCollection());
    }

    [Fact]
    public void AccessingSet_WhenRealmIsClosed_ShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosed(obj =>
        {
            obj.StringSet.Add("foo");
        }, obj => obj.StringSet.AsRealmCollection());
    }

    [Fact]
    public void AccessingSet_WhenRealmIsClosedWhileAnotherInstanceIsOpen_WhenShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosedWhileAnotherInstanceIsOpen(obj =>
        {
            obj.StringSet.Add("foo");
        }, obj => obj.StringSet.AsRealmCollection());
    }

    [Fact]
    public void AccessingDict_WhenRealmIsClosed_ShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosed(obj =>
        {
            obj.StringDict.Add("foo", "bar");
        }, obj => obj.StringDict.AsRealmCollection());
    }

    [Fact]
    public void AccessingDict_WhenRealmIsClosedWhileAnotherInstanceIsOpen_WhenShouldThrow()
    {
        TestAccessingCollection_WhenRealmIsClosedWhileAnotherInstanceIsOpen(obj =>
        {
            obj.StringDict.Add("foo", "bar");
        }, obj => obj.StringDict.AsRealmCollection());
    }

    [Fact]
    public void AccessingResults_WhenRealmIsClosed_ShouldThrow()
    {
        _realm.Write(() => _realm.Add(new CollectionsObject()));
        var collection = _realm.All<CollectionsObject>();

        _realm.Dispose();

        Assert.Throws<RealmClosedException>(() => _ = collection.AsRealmCollection()[0]);
    }

    [Fact]
    public void AccessingResults_WhenRealmIsClosedWhileAnotherInstanceIsOpen_WhenShouldThrow()
    {
        var sameRealm = GetRealm(_realm.Config);

        _realm.Write(() => _realm.Add(new CollectionsObject()));
        var collection = _realm.All<CollectionsObject>();
        var sameCollection = sameRealm.All<CollectionsObject>();

        _realm.Dispose();

        Assert.Throws<RealmClosedException>(() => _ = collection.AsRealmCollection()[0]);
        Assert.Null(Record.Exception(() => _ = sameCollection.ElementAt(0)));
    }

    [Fact]
    public void RealmObjectProperties_WhenNotSet_ShouldHaveDefaultValues()
    {
        var obj = new AllTypesObject
        {
            RequiredStringProperty = string.Empty
        };

        _realm.Write(() => _realm.Add(obj));

        Assert.Equal(default(byte[]), obj.ByteArrayProperty);
        Assert.Equal(default(string), obj.StringProperty);
        Assert.Equal(default(bool), obj.BooleanProperty);
        Assert.Equal(default(byte), obj.ByteProperty);
        Assert.Equal(default(char), obj.CharProperty);
        Assert.Equal(default(DateTimeOffset), obj.DateTimeOffsetProperty);
        Assert.Equal(default(float), obj.SingleProperty);
        Assert.Equal(default(double), obj.DoubleProperty);
        Assert.Equal(default(short), obj.Int16Property);
        Assert.Equal(default(int), obj.Int32Property);
        Assert.Equal(default(long), obj.Int64Property);
        Assert.Equal(default(decimal), obj.DecimalProperty);
        Assert.Equal(default(decimal), obj.Decimal128Property);
        Assert.Equal(default(ObjectId), obj.ObjectIdProperty);
        Assert.Equal(default(Guid), obj.GuidProperty);
        Assert.Equal(default(bool?), obj.NullableBooleanProperty);
        Assert.Equal(default(byte?), obj.NullableByteProperty);
        Assert.Equal(default(char?), obj.NullableCharProperty);
        Assert.Equal(default(DateTimeOffset?), obj.NullableDateTimeOffsetProperty);
        Assert.Equal(default(float?), obj.NullableSingleProperty);
        Assert.Equal(default(double?), obj.NullableDoubleProperty);
        Assert.Equal(default(short?), obj.NullableInt16Property);
        Assert.Equal(default(int?), obj.NullableInt32Property);
        Assert.Equal(default(long?), obj.NullableInt64Property);
        Assert.Equal(default(decimal?), obj.NullableDecimalProperty);
        Assert.Equal(default(decimal?), obj.NullableDecimal128Property);
        Assert.Equal(default(ObjectId?), obj.NullableObjectIdProperty);
        Assert.Equal(default(Guid?), obj.NullableGuidProperty);
    }
}
