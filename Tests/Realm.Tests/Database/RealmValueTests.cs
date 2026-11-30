////////////////////////////////////////////////////////////////////////////
//
// Copyright 2021 Realm Inc.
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

using TestRealmObject = Realms.IRealmObject;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using MongoDB.Bson;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RealmValueTests : RealmInstanceTest
{
    #region Primitive values

    private static readonly DateTimeOffset _someDate = new(1234, 5, 6, 7, 8, 9, TimeSpan.Zero);

    public static char[] CharValues = { (char)0, 'a', 'b', char.MinValue };
    public static byte[] ByteValues = { 0, 1, byte.MaxValue, byte.MinValue };
    public static int[] IntValues = { 0, 1, -1, int.MaxValue, int.MinValue };
    public static short[] ShortValues = { 0, 1, -1, short.MaxValue, short.MinValue };
    public static long[] LongValues = { 0, 1, -1, long.MaxValue, long.MinValue };
    public static float[] FloatValues = { 0, 1, -1, float.MaxValue, float.MinValue };
    public static double[] DoubleValues = { 0, 1, -1, double.MaxValue, double.MinValue };
    public static Decimal128[] Decimal128Values = { 0, 1, -1, Decimal128.MaxValue, Decimal128.MinValue };
    public static decimal[] DecimalValues = { 0, 1, -1, decimal.MaxValue, decimal.MinValue };
    public static bool[] BoolValues = { false, true };
    public static DateTimeOffset[] DateValues = { _someDate, DateTimeOffset.MaxValue, DateTimeOffset.MinValue };
    public static Guid[] GuidValues = { Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31"), Guid.Empty };
    public static ObjectId[] ObjectIdValues = { new("5f63e882536de46d71877979"), ObjectId.Empty };
    public static string[] StringValues = { "a", "abc", string.Empty };
    public static byte[][] DataValues = { new byte[] { 0, 1, 2 }, Array.Empty<byte>() };
    public static IRealmObject[] ObjectValues = { new InternalObject { IntProperty = 10, StringProperty = "brown" } };

    [Theory]
    [Combinatorial]
    public void CharTests(
        [ValueSource(nameof(CharValues))] char value,
        [Values(true, false)] bool isManaged)
    {
        RunNumericTests(value, value, isManaged);
    }

    [Theory]
    [Combinatorial]
    public void ByteTests(
        [ValueSource(nameof(ByteValues))] byte value,
        [Values(true, false)] bool isManaged)
    {
        RunNumericTests(value, value, isManaged);
    }

    [Theory]
    [Combinatorial]
    public void IntTests([ValueSource(nameof(ByteValues))] int value,
        [Values(true, false)] bool isManaged)
    {
        RunNumericTests(value, value, isManaged);
    }

    [Theory]
    [Combinatorial]
    public void ShortTests(
        [ValueSource(nameof(ShortValues))] short value,
        [Values(true, false)] bool isManaged)
    {
        RunNumericTests(value, value, isManaged);
    }

    [Theory]
    [Combinatorial]
    public void LongTests(
        [ValueSource(nameof(LongValues))] long value,
        [Values(true, false)] bool isManaged)
    {
        RunNumericTests(value, value, isManaged);
    }

    private void RunNumericTests(RealmValue rv, long value, bool isManaged)
    {
        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Int, rv.Type);
        Assert.True(rv != RealmValue.Null);

        // 8 - byte
        var byteValue = (byte)value;
        Assert.True((byte)rv == byteValue);
        Assert.True(rv.As<byte>() == byteValue);
        Assert.True((byte?)rv == byteValue);
        Assert.True(rv.As<byte?>() == byteValue);
        Assert.True(rv.AsByte() == byteValue);
        Assert.True(rv.AsNullableByte() == byteValue);
        Assert.True(rv.AsByteRealmInteger() == byteValue);
        Assert.True(rv.AsNullableByteRealmInteger() == byteValue);

        // 16 - short
        var shortValue = (short)value;
        Assert.True((short)rv == shortValue);
        Assert.True(rv.As<short>() == shortValue);
        Assert.True((short?)rv == shortValue);
        Assert.True(rv.As<short?>() == shortValue);
        Assert.True(rv.AsInt16() == shortValue);
        Assert.True(rv.AsNullableInt16() == shortValue);
        Assert.True(rv.AsInt16RealmInteger() == shortValue);
        Assert.True(rv.AsNullableInt16RealmInteger() == shortValue);

        // 32 - int
        var intValue = (int)value;
        Assert.True((int)rv == intValue);
        Assert.True(rv.As<int>() == intValue);
        Assert.True((int?)rv == intValue);
        Assert.True(rv.As<int?>() == intValue);
        Assert.True(rv.AsInt32() == intValue);
        Assert.True(rv.AsNullableInt32() == intValue);
        Assert.True(rv.AsInt32RealmInteger() == intValue);
        Assert.True(rv.AsNullableInt32RealmInteger() == intValue);

        // 64 - long
        Assert.True((long)rv == value);
        Assert.True(rv.As<long>() == value);
        Assert.True((long?)rv == value);
        Assert.True(rv.As<long?>() == value);
        Assert.True(rv.AsInt64() == value);
        Assert.True(rv.AsNullableInt64() == value);
        Assert.True(rv.AsInt64RealmInteger() == value);
        Assert.True(rv.AsNullableInt64RealmInteger() == value);
    }

    [Theory]
    [Combinatorial]
    public void FloatTests(
        [ValueSource(nameof(FloatValues))] float value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Float, rv.Type);

        Assert.True((float)rv == value);
        Assert.True(rv.As<float>() == value);
        Assert.True((float?)rv == value);
        Assert.True(rv.As<float?>() == value);
        Assert.True(rv.AsFloat() == value);
        Assert.True(rv.AsNullableFloat() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void DoubleTests(
        [ValueSource(nameof(DoubleValues))] double value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Double, rv.Type);

        Assert.True((double)rv == value);
        Assert.True(rv.As<double>() == value);
        Assert.True((double?)rv == value);
        Assert.True(rv.As<double?>() == value);
        Assert.True(rv.AsDouble() == value);
        Assert.True(rv.AsNullableDouble() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void Decimal128Tests(
        [ValueSource(nameof(Decimal128Values))] Decimal128 value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Decimal128, rv.Type);

        Assert.True((Decimal128)rv == value);
        Assert.True(rv.As<Decimal128>() == value);
        Assert.True((Decimal128?)rv == value);
        Assert.True(rv.As<Decimal128?>() == value);
        Assert.True(rv.AsDecimal128() == value);
        Assert.True(rv.AsNullableDecimal128() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void DecimalTests(
        [ValueSource(nameof(DecimalValues))] decimal value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Decimal128, rv.Type);

        Assert.True((decimal)rv == value);
        Assert.True(rv.As<decimal>() == value);
        Assert.True((decimal?)rv == value);
        Assert.True(rv.As<decimal?>() == value);
        Assert.True(rv.AsDecimal() == value);
        Assert.True(rv.AsNullableDecimal() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void BoolTests(
        [ValueSource(nameof(BoolValues))] bool value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Bool, rv.Type);

        Assert.True((bool)rv == value);
        Assert.True(rv.As<bool>() == value);
        Assert.True((bool?)rv == value);
        Assert.True(rv.As<bool?>() == value);
        Assert.True(rv.AsBool() == value);
        Assert.True(rv.AsNullableBool() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void DateTests(
        [ValueSource(nameof(DateValues))] DateTimeOffset value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Date, rv.Type);

        Assert.True((DateTimeOffset)rv == value);
        Assert.True(rv.As<DateTimeOffset>() == value);
        Assert.True((DateTimeOffset?)rv == value);
        Assert.True(rv.As<DateTimeOffset?>() == value);
        Assert.True(rv.AsDate() == value);
        Assert.True(rv.AsNullableDate() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void ObjectIdTests(
        [ValueSource(nameof(ObjectIdValues))] ObjectId value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.ObjectId, rv.Type);

        Assert.True((ObjectId)rv == value);
        Assert.True(rv.As<ObjectId>() == value);
        Assert.True((ObjectId?)rv == value);
        Assert.True(rv.As<ObjectId?>() == value);
        Assert.True(rv.AsObjectId() == value);
        Assert.True(rv.AsNullableObjectId() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void GuidTests(
        [ValueSource(nameof(GuidValues))] Guid value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.Guid, rv.Type);

        Assert.True((Guid)rv == value);
        Assert.True(rv.As<Guid>() == value);
        Assert.True((Guid?)rv == value);
        Assert.True(rv.As<Guid?>() == value);
        Assert.True(rv.AsGuid() == value);
        Assert.True(rv.AsNullableGuid() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void StringTests(
        [ValueSource(nameof(StringValues))] string value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == value);
        Assert.Equal(RealmValueType.String, rv.Type);

        Assert.True((string)rv! == value);
        Assert.True((string?)rv == value);
        Assert.True(rv.As<string>() == value);
        Assert.True(rv.AsString() == value);
        Assert.True(rv.AsNullableString() == value);
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void DataTests(
        [ValueSource(nameof(DataValues))] byte[] value,
        [Values(true, false)] bool isManaged)
    {
        RealmValue rv = value;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.Equal(RealmValueType.Data, rv.Type);

        Assert.Equal(value, (byte[])rv!);
        Assert.Equal(value, (byte[]?)rv);
        Assert.Equal(value, rv.As<byte[]>());
        Assert.Equal(value, rv.AsData());
        Assert.Equal(value, rv.AsNullableData());
        Assert.True(rv != RealmValue.Null);
    }

    [Theory]
    [Combinatorial]
    public void ObjectTests(
        [ValueSource(nameof(ObjectValues))] IRealmObjectBase value,
        [Values(true, false)] bool isManaged)
    {
        var rv = RealmValue.Object(value);

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.Equal(RealmValueType.Object, rv.Type);

        Assert.Equal(value, rv.As<IRealmObject>());
        Assert.Equal(value, rv.As<IRealmObjectBase>());
        Assert.Equal(value, rv.AsIRealmObject());
        Assert.True(rv != RealmValue.Null);
    }

    [Fact]
    public void RealmValuePropertyWithEmbeddedObject_WhenAddedToRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject
            {
                RealmValueProperty = new EmbeddedIntPropertyObject()
            };

            Assert.Throws<NotSupportedException>(() => _realm.Add(rvo));
        });
    }

    [Fact]
    public void RealmValueListWithEmbeddedObject_WhenAddedToRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject
            {
                RealmValueList = { new EmbeddedIntPropertyObject() }
            };

            Assert.Throws<NotSupportedException>(() => _realm.Add(rvo));
        });
    }

    [Fact]
    public void RealmValueSetWithEmbeddedObject_WhenAddedToRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject
            {
                RealmValueSet = { new EmbeddedIntPropertyObject() }
            };

            Assert.Throws<NotSupportedException>(() => _realm.Add(rvo));
        });
    }

    [Fact]
    public void RealmValueDictionaryWithEmbeddedObject_WhenAddedToRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject
            {
                RealmValueDictionary = { { "embedded", new EmbeddedIntPropertyObject() } }
            };

            Assert.Throws<NotSupportedException>(() => _realm.Add(rvo));
        });
    }

    [Fact]
    public void RealmValuePropertyWithEmbeddedObject_WhenModifiedInRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject();
            _realm.Add(rvo);

            Assert.Throws<NotSupportedException>(() => rvo.RealmValueProperty = new EmbeddedIntPropertyObject());
        });
    }

    [Fact]
    public void RealmValueListWithEmbeddedObject_WhenModifiedInRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject();
            _realm.Add(rvo);

            Assert.Throws<NotSupportedException>(() => rvo.RealmValueList.Add(new EmbeddedIntPropertyObject()));
            Assert.Throws<NotSupportedException>(() => rvo.RealmValueList.Insert(0, new EmbeddedIntPropertyObject()));
            Assert.Throws<NotSupportedException>(() => rvo.RealmValueList[0] = new EmbeddedIntPropertyObject());
        });
    }

    [Fact]
    public void RealmValueSetWithEmbeddedObject_WhenModifiedInRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject();
            _realm.Add(rvo);

            Assert.Throws<NotSupportedException>(() => rvo.RealmValueSet.Add(new EmbeddedIntPropertyObject()));
        });
    }

    [Fact]
    public void RealmValueDictionaryWithEmbeddedObject_WhenModifiedInRealm_Throws()
    {
        _realm.Write(() =>
        {
            var rvo = new RealmValueObject();
            _realm.Add(rvo);

            Assert.Throws<NotSupportedException>(() => rvo.RealmValueDictionary.Add("embedded", new EmbeddedIntPropertyObject()));
            Assert.Throws<NotSupportedException>(() => rvo.RealmValueDictionary["embedded"] = new EmbeddedIntPropertyObject());
        });
    }

    [Theory]
    [Combinatorial]
    public void NullTests([Values(true, false)] bool isManaged)
    {
        var rv = RealmValue.Null;

        if (isManaged)
        {
            var retrievedObject = PersistAndFind(rv);
            rv = retrievedObject.RealmValueProperty;
        }

        Assert.True(rv == RealmValue.Null);
        Assert.Equal(RealmValueType.Null, rv.Type);

        Assert.True(rv.AsNullableBool() == null);
        Assert.True(rv.AsNullableChar() == null);
        Assert.True(rv.AsNullableDate() == null);
        Assert.True(rv.AsNullableDecimal() == null);
        Assert.True(rv.AsNullableDecimal128() == null);
        Assert.True(rv.AsNullableDouble() == null);
        Assert.True(rv.AsNullableFloat() == null);
        Assert.True(rv.AsNullableGuid() == null);
        Assert.True(rv.AsNullableObjectId() == null);
        Assert.True(rv.AsNullableByte() == null);
        Assert.True(rv.AsNullableByteRealmInteger() == null);
        Assert.True(rv.AsNullableInt16() == null);
        Assert.True(rv.AsNullableInt16RealmInteger() == null);
        Assert.True(rv.AsNullableInt32() == null);
        Assert.True(rv.AsNullableInt32RealmInteger() == null);
        Assert.True(rv.AsNullableInt64() == null);
        Assert.True(rv.AsNullableInt64RealmInteger() == null);
        Assert.True(rv.AsNullableString() == null);
        Assert.True(rv.AsNullableData() == null);
        Assert.True(rv.AsNullableRealmObject() == null);
        Assert.True(rv.AsNullableIRealmObject() == null);

        Assert.True((bool?)rv == null);
        Assert.True((DateTimeOffset?)rv == null);
        Assert.True((decimal?)rv == null);
        Assert.True((Decimal128?)rv == null);
        Assert.True((double?)rv == null);
        Assert.True((float?)rv == null);
        Assert.True((Guid?)rv == null);
        Assert.True((ObjectId?)rv == null);
        Assert.True((byte?)rv == null);
        Assert.True((RealmInteger<byte>?)rv == null);
        Assert.True((short?)rv == null);
        Assert.True((RealmInteger<short>?)rv == null);
        Assert.True((int?)rv == null);
        Assert.True((RealmInteger<int>?)rv == null);
        Assert.True((long?)rv == null);
        Assert.True((RealmInteger<long>?)rv == null);
        Assert.True((string?)rv == null);
        Assert.True((byte[]?)rv == null);
        Assert.True((RealmObjectBase?)rv == null);
    }

    [Fact]
    public void RealmValue_WhenManaged_ObjectType()
    {
        RealmValue rv = new InternalObject { IntProperty = 10, StringProperty = "brown" };
        var managedObject = PersistAndFind(rv);

        Assert.Equal(nameof(InternalObject), managedObject.RealmValueProperty.ObjectType);

        _realm.Write(() =>
        {
            managedObject.RealmValueProperty = "string";
        });

        Assert.Null(managedObject.RealmValueProperty.ObjectType);
    }

    [Fact]
    public void RealmValue_WhenUnmanaged_ObjectType()
    {
        RealmValue rv = new InternalObject { IntProperty = 10, StringProperty = "brown" };
        var managedObject = new RealmValueObject { RealmValueProperty = rv };

        Assert.Equal(nameof(InternalObject), managedObject.RealmValueProperty.ObjectType);

        managedObject.RealmValueProperty = "string";

        Assert.Null(managedObject.RealmValueProperty.ObjectType);
    }

    [Fact]
    public void RealmValue_WhenRealmInteger_Increments()
    {
        RealmValue rv = 10;
        var retrievedObject = PersistAndFind(rv);

        Assert.True(retrievedObject.RealmValueProperty.AsInt32() == 10);

        _realm.Write(() =>
        {
            retrievedObject.RealmValueProperty.AsInt32RealmInteger().Increment();
        });

        Assert.True(retrievedObject.RealmValueProperty.AsInt32() == 11);

        _realm.Write(() =>
        {
            retrievedObject.RealmValueProperty.AsInt32RealmInteger().Decrement();
        });

        Assert.True(retrievedObject.RealmValueProperty.AsInt32() == 10);
    }

    [Fact]
    public void RealmValue_WhenCastingIsWrong_ThrowsException()
    {
        RealmValue rv = 10;

        Assert.Throws<InvalidCastException>(() => rv.AsString());
        Assert.Throws<InvalidCastException>(() => rv.AsFloat());

        rv = Guid.NewGuid().ToString();

        Assert.Throws<InvalidCastException>(() => rv.AsInt16());
        Assert.Throws<InvalidCastException>(() => rv.AsGuid());

        rv = true;

        Assert.Throws<InvalidCastException>(() => rv.AsInt16());
    }

    [Fact]
    public void RealmValue_Reference_IsChangedCorrectly()
    {
        var rvo = new RealmValueObject
        {
            RealmValueProperty = 10
        };

        _realm.Write(() =>
        {
            _realm.Add(rvo);
        });

        var savedValue = rvo.RealmValueProperty;

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = "abc";
        });

        Assert.True(rvo.RealmValueProperty != savedValue);
        Assert.True(savedValue == 10);
    }

    [Fact]
    public void RealmValue_WhenManaged_CanChangeType()
    {
        var rvo = new RealmValueObject
        {
            RealmValueProperty = 10
        };

        _realm.Write(() =>
        {
            _realm.Add(rvo);
        });

        Assert.True(rvo.RealmValueProperty == 10);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = "abc";
        });

        Assert.True(rvo.RealmValueProperty == "abc");

        var guidValue = Guid.NewGuid();

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = guidValue;
        });

        Assert.True(rvo.RealmValueProperty == guidValue);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = RealmValue.Null;
        });

        Assert.True(rvo.RealmValueProperty == RealmValue.Null);
    }

    [Fact]
    public void RealmValue_WhenManaged_NotificationTests()
    {
        var notifiedPropertyNames = new List<string?>();

        var handler = new PropertyChangedEventHandler((_, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        var rvo = new RealmValueObject();

        _realm.Write(() =>
        {
            _realm.Add(rvo);
        });

        rvo.PropertyChanged += handler;

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = "abc";
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[] { nameof(RealmValueObject.RealmValueProperty) }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = 10;
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[]
        {
            nameof(RealmValueObject.RealmValueProperty),
            nameof(RealmValueObject.RealmValueProperty)
        }, notifiedPropertyNames);
    }

    [Theory]
    [Combinatorial]
    public void RealmValue_WhenManaged_BoolNotificationTests([Values(0, 1)] int intValue, [Values(true, false)] bool boolValue)
    {
        var notifiedPropertyNames = new List<string?>();

        var handler = new PropertyChangedEventHandler((_, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        var rvo = new RealmValueObject();

        _realm.Write(() =>
        {
            _realm.Add(rvo);
        });

        rvo.PropertyChanged += handler;

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = intValue;
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[] { nameof(RealmValueObject.RealmValueProperty) }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = boolValue;
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[]
        {
            nameof(RealmValueObject.RealmValueProperty),
            nameof(RealmValueObject.RealmValueProperty)
        }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = intValue;
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[]
        {
            nameof(RealmValueObject.RealmValueProperty),
            nameof(RealmValueObject.RealmValueProperty),
            nameof(RealmValueObject.RealmValueProperty)
        }, notifiedPropertyNames);
    }

    [Fact]
    public void RealmValue_WhenManaged_ObjectGetsPersisted()
    {
        var value = new InternalObject { IntProperty = 10, StringProperty = "brown" };
        RealmValue rv = value;

        _realm.Write(() =>
        {
            _realm.Add(new RealmValueObject { RealmValueProperty = rv });
        });

        var objs = _realm.All<InternalObject>().ToList();

        Assert.Equal(1, objs.Count);
        Assert.Equal(value, objs[0]);
    }

    [Fact]
    public void RealmValueProperty_WhenObjectIsNotInSchema_ReturnsDynamic()
    {
        _realm.Write(() =>
        {
            _realm.Add(new RealmValueObject { RealmValueProperty = new InternalObject { IntProperty = 10, StringProperty = "brown" } });
        });

        _realm.Dispose();

        var config = _configuration.ConfigWithPath(_configuration.DatabasePath);
        config.Schema = new[] { typeof(RealmValueObject) };

        using var singleSchemaRealm = GetRealm(config);

        var rvo = singleSchemaRealm.All<RealmValueObject>().First();
        var rv = rvo.RealmValueProperty;

        Assert.Equal(RealmValueType.Object, rv.Type);
        var d = rv.AsIRealmObject();

        Assert.Equal(10, d.DynamicApi.Get<int>(nameof(InternalObject.IntProperty)));
        Assert.Equal("brown", d.DynamicApi.Get<string>(nameof(InternalObject.StringProperty)));
    }

    [Fact]
    public void RealmValueList_WhenObjectIsNotInSchema_ReturnsDynamic()
    {
        _realm.Write(() =>
        {
            var obj = _realm.Add(new RealmValueObject());
            obj.RealmValueList.Add(new InternalObject { IntProperty = 10, StringProperty = "brown" });
        });

        _realm.Dispose();

        var config = _configuration.ConfigWithPath(_configuration.DatabasePath);
        config.Schema = new[] { typeof(RealmValueObject) };

        using var singleSchemaRealm = GetRealm(config);

        var rvo = singleSchemaRealm.All<RealmValueObject>().First();
        var rv = rvo.RealmValueList.Single();

        Assert.Equal(RealmValueType.Object, rv.Type);
        var d = rv.AsIRealmObject();

        Assert.Equal(10, d.DynamicApi.Get<int>(nameof(InternalObject.IntProperty)));
        Assert.Equal("brown", d.DynamicApi.Get<string>(nameof(InternalObject.StringProperty)));
    }

    [Fact]
    public void RealmValueSet_WhenObjectIsNotInSchema_ReturnsDynamic()
    {
        _realm.Write(() =>
        {
            var obj = _realm.Add(new RealmValueObject());
            obj.RealmValueSet.Add(new InternalObject { IntProperty = 10, StringProperty = "brown" });
        });

        _realm.Dispose();

        var config = _configuration.ConfigWithPath(_configuration.DatabasePath);
        config.Schema = new[] { typeof(RealmValueObject) };

        using var singleSchemaRealm = GetRealm(config);

        var rvo = singleSchemaRealm.All<RealmValueObject>().First();
        var rv = rvo.RealmValueSet.Single();

        Assert.Equal(RealmValueType.Object, rv.Type);
        var d = rv.AsIRealmObject();

        Assert.Equal(10, d.DynamicApi.Get<int>(nameof(InternalObject.IntProperty)));
        Assert.Equal("brown", d.DynamicApi.Get<string>(nameof(InternalObject.StringProperty)));
    }

    [Fact]
    public void RealmValueDictionary_WhenObjectIsNotInSchema_ReturnsDynamic()
    {
        _realm.Write(() =>
        {
            var obj = _realm.Add(new RealmValueObject());
            obj.RealmValueDictionary.Add("foo", new InternalObject { IntProperty = 10, StringProperty = "brown" });
        });

        _realm.Dispose();

        var config = _configuration.ConfigWithPath(_configuration.DatabasePath);
        config.Schema = new[] { typeof(RealmValueObject) };

        using var singleSchemaRealm = GetRealm(config);

        var rvo = singleSchemaRealm.All<RealmValueObject>().First();
        var rv = rvo.RealmValueDictionary["foo"];

        Assert.Equal(RealmValueType.Object, rv.Type);
        var d = rv.AsIRealmObject();

        Assert.Equal(10, d.DynamicApi.Get<int>(nameof(InternalObject.IntProperty)));
        Assert.Equal("brown", d.DynamicApi.Get<string>(nameof(InternalObject.StringProperty)));
    }

    [Fact]
    public void RealmValueResults_WhenObjectIsNotInSchema_ReturnsDynamic()
    {
        _realm.Write(() =>
        {
            var obj = _realm.Add(new RealmValueObject());
            obj.RealmValueDictionary.Add("foo", new InternalObject { IntProperty = 10, StringProperty = "brown" });
        });

        _realm.Dispose();

        var config = _configuration.ConfigWithPath(_configuration.DatabasePath);
        config.Schema = new[] { typeof(RealmValueObject) };

        using var singleSchemaRealm = GetRealm(config);

        var rvo = singleSchemaRealm.All<RealmValueObject>().First();

        // A bit hacky - we take advantage of the fact Values is Results
        Assert.IsType<RealmResults<RealmValue>>(rvo.RealmValueDictionary.Values);
        var rv = rvo.RealmValueDictionary.Values.Single();

        Assert.Equal(RealmValueType.Object, rv.Type);
        var d = rv.AsIRealmObject();

        Assert.Equal(10, d.DynamicApi.Get<int>(nameof(InternalObject.IntProperty)));
        Assert.Equal("brown", d.DynamicApi.Get<string>(nameof(InternalObject.StringProperty)));
    }

    #endregion

    #region Queries

    [Fact]
    public void Query_Generic()
    {
        var realmValues = new[]
        {
            RealmValue.Null,
            RealmValue.Create(10, RealmValueType.Int),
            RealmValue.Create(true, RealmValueType.Bool),
            RealmValue.Create("abc", RealmValueType.String),
            RealmValue.Create(new byte[] { 0, 1, 2 }, RealmValueType.Data),
            RealmValue.Create(DateTimeOffset.FromUnixTimeSeconds(1616137641), RealmValueType.Date),
            RealmValue.Create(1.5f, RealmValueType.Float),
            RealmValue.Create(2.5d, RealmValueType.Double),
            RealmValue.Create(5m, RealmValueType.Decimal128),
            RealmValue.Create(new ObjectId("5f63e882536de46d71877979"), RealmValueType.ObjectId),
            RealmValue.Create(new Guid("{F2952191-A847-41C3-8362-497F92CB7D24}"), RealmValueType.Guid),
            RealmValue.Create(new InternalObject { IntProperty = 10, StringProperty = "brown" }, RealmValueType.Object),
        };

        var rvObjects = realmValues.Select((rv, index) => new RealmValueObject { Id = index, RealmValueProperty = rv }).ToList();

        _realm.Write(() =>
        {
            _realm.Add(rvObjects);
        });

        foreach (var realmValue in realmValues)
        {
            // Equality
            var referenceResult = rvObjects.Where(r => r.RealmValueProperty == realmValue).OrderBy(r => r.Id).ToList();

            var q = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == realmValue).OrderBy(r => r.Id).ToList();
            var f = _realm.All<RealmValueObject>().Filter($"RealmValueProperty == $0", realmValue).OrderBy(r => r.Id).ToList();

            AssertEx.Equivalent(referenceResult, q);
            AssertEx.Equivalent(referenceResult, f);

            // Non-Equality
            referenceResult = rvObjects.Where(r => r.RealmValueProperty != realmValue).OrderBy(r => r.Id).ToList();

            q = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty != realmValue).OrderBy(r => r.Id).ToList();
            f = _realm.All<RealmValueObject>().Filter($"RealmValueProperty != $0", realmValue).OrderBy(r => r.Id).ToList();

            AssertEx.Equivalent(referenceResult, q);
            AssertEx.Equivalent(referenceResult, f);
        }

        foreach (var type in TestHelpers.PrimitiveRealmValueTypes)
        {
            // Equality on RealmValueType
            var referenceResult = rvObjects.Where(r => r.RealmValueProperty.Type == type).OrderBy(r => r.Id).ToList();

            var q = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == type).OrderBy(r => r.Id).ToList();
            var f = _realm.All<RealmValueObject>().Filter($"RealmValueProperty.@type == '{ConvertRealmValueTypeToFilterAttribute(type)}'").OrderBy(r => r.Id).ToList();

            AssertEx.Equivalent(referenceResult, q);
            AssertEx.Equivalent(referenceResult, f);

            // Non-Equality on RealmValueType
            referenceResult = rvObjects.Where(r => r.RealmValueProperty.Type != type).OrderBy(r => r.Id).ToList();

            q = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type != type).OrderBy(r => r.Id).ToList();
            f = _realm.All<RealmValueObject>().Filter($"RealmValueProperty.@type != '{ConvertRealmValueTypeToFilterAttribute(type)}'").OrderBy(r => r.Id).ToList();

            AssertEx.Equivalent(referenceResult, q);
            AssertEx.Equivalent(referenceResult, f);
        }
    }

    [Fact]
    public void Query_Numeric()
    {
        var rvo1 = new RealmValueObject { Id = 1, RealmValueProperty = 1 };
        var rvo2 = new RealmValueObject { Id = 2, RealmValueProperty = 1.0f };
        var rvo3 = new RealmValueObject { Id = 3, RealmValueProperty = 1.0d };
        var rvo4 = new RealmValueObject { Id = 4, RealmValueProperty = 1.0m };
        var rvo5 = new RealmValueObject { Id = 5, RealmValueProperty = 1.1 };
        var rvo6 = new RealmValueObject { Id = 6, RealmValueProperty = true };
        var rvo7 = new RealmValueObject { Id = 7, RealmValueProperty = "1" };

        _realm.Write(() =>
        {
            _realm.Add(new[] { rvo1, rvo2, rvo3, rvo4, rvo5, rvo6, rvo7 });
        });

        // Numeric values are converted when possible
        var n1 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == 1).OrderBy(r => r.Id).ToList();
        var n2 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == 1.0f).OrderBy(r => r.Id).ToList();
        var n3 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == 1.0d).OrderBy(r => r.Id).ToList();
        var n4 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == 1.0m).OrderBy(r => r.Id).ToList();
        var n5 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == 1.1d).OrderBy(r => r.Id).ToList();

        AssertEx.Equivalent(n2, n1);
        AssertEx.Equivalent(n3, n1);
        AssertEx.Equivalent(n4, n1);
        AssertEx.Equivalent(new[] { rvo1, rvo2, rvo3, rvo4 }, n1);
        AssertEx.NotEquivalent(n5, n1);
        AssertEx.Equivalent(new[] { rvo5 }, n5);

        // Bool values are not compared with numbers
        var b1 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == true).OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new List<RealmValueObject> { rvo6 }, b1);

        // String values are not compared with numbers
        var s1 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty == "1").OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new List<RealmValueObject> { rvo7 }, s1);

        // Types are correctly assessed
        var t1 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.Int).OrderBy(r => r.Id).ToList();
        var t2 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.Float).OrderBy(r => r.Id).ToList();
        var t3 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.Double).OrderBy(r => r.Id).ToList();
        var t4 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.Decimal128).OrderBy(r => r.Id).ToList();
        var t5 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.Bool).OrderBy(r => r.Id).ToList();
        var t6 = _realm.All<RealmValueObject>().Where(r => r.RealmValueProperty.Type == RealmValueType.String).OrderBy(r => r.Id).ToList();

        var f1 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'int'").OrderBy(r => r.Id).ToList();
        var f2 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'float'").OrderBy(r => r.Id).ToList();
        var f3 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'double'").OrderBy(r => r.Id).ToList();
        var f4 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'decimal'").OrderBy(r => r.Id).ToList();
        var f5 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'bool'").OrderBy(r => r.Id).ToList();
        var f6 = _realm.All<RealmValueObject>().Filter("RealmValueProperty.@type == 'string'").OrderBy(r => r.Id).ToList();

        AssertEx.Equivalent(new[] { rvo1 }, t1);
        AssertEx.Equivalent(new[] { rvo2 }, t2);
        AssertEx.Equivalent(new[] { rvo3, rvo5 }, t3);
        AssertEx.Equivalent(new[] { rvo4 }, t4);
        AssertEx.Equivalent(new[] { rvo6 }, t5);
        AssertEx.Equivalent(new[] { rvo7 }, t6);

        AssertEx.Equivalent(t1, f1);
        AssertEx.Equivalent(t2, f2);
        AssertEx.Equivalent(t3, f3);
        AssertEx.Equivalent(t4, f4);
        AssertEx.Equivalent(t5, f5);
        AssertEx.Equivalent(t6, f6);
    }

    [Fact]
    public void Query_Filter()
    {
        var rvo1 = new RealmValueObject { Id = 1, RealmValueProperty = 11 };
        var rvo2 = new RealmValueObject { Id = 2, RealmValueProperty = 15.0f };
        var rvo3 = new RealmValueObject { Id = 3, RealmValueProperty = 15.0d };
        var rvo4 = new RealmValueObject { Id = 4, RealmValueProperty = 31.0m };
        var rvo5 = new RealmValueObject { Id = 5, RealmValueProperty = DateTimeOffset.Now.AddDays(-1) };
        var rvo6 = new RealmValueObject { Id = 6, RealmValueProperty = DateTimeOffset.Now.AddDays(1) };
        var rvo7 = new RealmValueObject { Id = 7, RealmValueProperty = "42" };

        _realm.Write(() =>
        {
            _realm.Add(new[] { rvo1, rvo2, rvo3, rvo4, rvo5, rvo6, rvo7 });
        });

        var f1 = _realm.All<RealmValueObject>().Filter("RealmValueProperty > 20").OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo4 }, f1);

        var f2 = _realm.All<RealmValueObject>().Filter("RealmValueProperty < 20").OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo1, rvo2, rvo3 }, f2);

        var f3 = _realm.All<RealmValueObject>().Filter("RealmValueProperty >= 15").OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo2, rvo3, rvo4 }, f3);

        var f4 = _realm.All<RealmValueObject>().Filter("RealmValueProperty <= 15").OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo1, rvo2, rvo3 }, f4);

        var f5 = _realm.All<RealmValueObject>().Filter("RealmValueProperty < $0", DateTimeOffset.Now).OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo5 }, f5);

        var f6 = _realm.All<RealmValueObject>().Filter("RealmValueProperty > $0", DateTimeOffset.Now).OrderBy(r => r.Id).ToList();
        AssertEx.Equivalent(new[] { rvo6 }, f6);
    }

    #endregion

    private RealmValueObject PersistAndFind(RealmValue rv)
    {
        _realm.Write(() =>
        {
            _realm.Add(new RealmValueObject { RealmValueProperty = rv });
        });

        return _realm.All<RealmValueObject>().First();
    }

    private static string ConvertRealmValueTypeToFilterAttribute(RealmValueType rvt)
    {
        return rvt switch
        {
            RealmValueType.Null => "null",
            RealmValueType.Int => "int",
            RealmValueType.Bool => "bool",
            RealmValueType.String => "string",
            RealmValueType.Data => "binary",
            RealmValueType.Date => "date",
            RealmValueType.Float => "float",
            RealmValueType.Double => "double",
            RealmValueType.Decimal128 => "decimal",
            RealmValueType.ObjectId => "objectid",
            RealmValueType.Object => "objectlink",
            RealmValueType.Guid => "uuid",
            _ => throw new NotImplementedException(),
        };
    }
}

public partial class InternalObject : TestRealmObject, IEquatable<InternalObject>
{
    public partial int IntProperty { get; set; }

    public partial string? StringProperty { get; set; }

    public override bool Equals(object? obj) => Equals(obj as InternalObject);

    public bool Equals(InternalObject? other) => other != null &&
               IntProperty == other.IntProperty &&
               StringProperty == other.StringProperty;

    public override string ToString() => $"{IntProperty} - {StringProperty}";
}
