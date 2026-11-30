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
using MongoDB.Bson;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class ConvertTests : RealmInstanceTest
{
    private const byte ByteOne = 1;
    private const short ShortOne = 1;
    private const long LongOne = 1;
    private const float FloatOne = 1;
    private const double DoubleOne = 1;
    private const decimal DecimalOne = 1;
    private static readonly Decimal128 Decimal128One = 1;

    private static readonly int? NullableOne = 1;
    private static readonly int? NullableZero = 0;

    private static readonly DateTimeOffset TwoThousandSeventeen = new DateTimeOffset(2017, 1, 1, 0, 0, 0, TimeSpan.Zero);

    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        _realm.Write(() =>
        {
            _realm.Add(new AllTypesObject
            {
                RequiredStringProperty = string.Empty
            });
            _realm.Add(new AllTypesObject
            {
                BooleanProperty = true,
                ByteProperty = 1,
                CharProperty = 'a',
                DateTimeOffsetProperty = TwoThousandSeventeen,
                DoubleProperty = 1,
                Int16Property = 1,
                Int32Property = 1,
                Int64Property = 1,
                NullableBooleanProperty = true,
                NullableByteProperty = 1,
                NullableCharProperty = 'a',
                NullableDateTimeOffsetProperty = TwoThousandSeventeen,
                NullableDoubleProperty = 1,
                NullableInt16Property = 1,
                NullableInt32Property = 1,
                NullableInt64Property = 1,
                NullableSingleProperty = 1,
                SingleProperty = 1,
                RequiredStringProperty = string.Empty,
                DecimalProperty = 1,
                Decimal128Property = 1,
                NullableDecimalProperty = 1,
                NullableDecimal128Property = 1,
            });

            _realm.Add(new CounterObject());
            _realm.Add(new CounterObject
            {
                Id = 1,
                ByteProperty = 1,
                Int16Property = 1,
                Int32Property = 1,
                Int64Property = 1,
                NullableByteProperty = 1,
                NullableInt16Property = 1,
                NullableInt32Property = 1,
                NullableInt64Property = 1
            });
        });
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Byte()
    {
        var byteQuery = _realm.All<AllTypesObject>().Where(o => o.ByteProperty == LongOne).ToArray();
        Assert.Equal(1, byteQuery.Length);
        Assert.Equal(LongOne, byteQuery[0].Int64Property);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Int16()
    {
        var int16Query = _realm.All<AllTypesObject>().Where(o => o.Int16Property == LongOne).ToArray();
        Assert.Equal(1, int16Query.Length);
        Assert.Equal(LongOne, int16Query[0].Int64Property);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Int32()
    {
        var int32Query = _realm.All<AllTypesObject>().Where(o => o.Int32Property == LongOne).ToArray();
        Assert.Equal(1, int32Query.Length);
        Assert.Equal(LongOne, int32Query[0].Int64Property);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Single()
    {
        var singleQuery = _realm.All<AllTypesObject>().Where(o => o.SingleProperty == DoubleOne).ToArray();
        Assert.Equal(1, singleQuery.Length);
        Assert.Equal(DoubleOne, singleQuery[0].DoubleProperty);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Decimal()
    {
        var singleQuery = _realm.All<AllTypesObject>().Where(o => o.DecimalProperty == Decimal128One).ToArray();
        Assert.Equal(1, singleQuery.Length);
        Assert.Equal(DoubleOne, singleQuery[0].DoubleProperty);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_ByteInteger()
    {
        var byteIntegerQuery = _realm.All<CounterObject>().Where(o => o.ByteProperty == LongOne).ToArray();
        Assert.Equal(1, byteIntegerQuery.Length);
        Assert.Equal(1, byteIntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Int16Integer()
    {
        var int16IntegerQuery = _realm.All<CounterObject>().Where(o => o.Int16Property == LongOne).ToArray();
        Assert.Equal(1, int16IntegerQuery.Length);
        Assert.Equal(1, int16IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenUsingBroaderType_Int32Integer()
    {
        var int32IntegerQuery = _realm.All<CounterObject>().Where(o => o.Int32Property == LongOne).ToArray();
        Assert.Equal(1, int32IntegerQuery.Length);
        Assert.Equal(1, int32IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int16()
    {
        var int16Query = _realm.All<AllTypesObject>().Where(o => o.Int16Property == ByteOne).ToArray();
        Assert.Equal(1, int16Query.Length);
        Assert.Equal(ByteOne, int16Query[0].ByteProperty);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int32()
    {
        var int32Query = _realm.All<AllTypesObject>().Where(o => o.Int32Property == ByteOne).ToArray();
        Assert.Equal(1, int32Query.Length);
        Assert.Equal(ByteOne, int32Query[0].ByteProperty);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int64()
    {
        var longQuery = _realm.All<AllTypesObject>().Where(o => o.Int64Property == ByteOne).ToArray();
        Assert.Equal(1, longQuery.Length);
        Assert.Equal(ByteOne, longQuery[0].ByteProperty);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Double()
    {
        var doubleQuery = _realm.All<AllTypesObject>().Where(o => o.DoubleProperty == FloatOne).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(1.0, doubleQuery[0].DoubleProperty);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Decimal()
    {
        var decimalQuery = _realm.All<AllTypesObject>().Where(o => o.DecimalProperty == ByteOne).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(DecimalOne, decimalQuery[0].DecimalProperty);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Decimal128()
    {
        var decimalByDecimalQuery = _realm.All<AllTypesObject>().Where(o => o.Decimal128Property == DecimalOne).ToArray();
        Assert.Equal(1, decimalByDecimalQuery.Length);
        Assert.Equal(Decimal128One, decimalByDecimalQuery[0].Decimal128Property);

        var decimalByLongQuery = _realm.All<AllTypesObject>().Where(o => o.Decimal128Property == LongOne).ToArray();
        Assert.Equal(1, decimalByLongQuery.Length);
        Assert.Equal(Decimal128One, decimalByLongQuery[0].Decimal128Property);

        var decimalByByteQuery = _realm.All<AllTypesObject>().Where(o => o.Decimal128Property == ByteOne).ToArray();
        Assert.Equal(1, decimalByByteQuery.Length);
        Assert.Equal(Decimal128One, decimalByByteQuery[0].Decimal128Property);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int16Integer()
    {
        var int16IntegerQuery = _realm.All<CounterObject>().Where(o => o.Int16Property == ByteOne).ToArray();
        Assert.Equal(1, int16IntegerQuery.Length);
        Assert.Equal(1, int16IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int32Integer()
    {
        var int32IntegerQuery = _realm.All<CounterObject>().Where(o => o.Int32Property == ByteOne).ToArray();
        Assert.Equal(1, int32IntegerQuery.Length);
        Assert.Equal(1, int32IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenUsingNarrowerType_Int64Integer()
    {
        var int64IntegerQuery = _realm.All<CounterObject>().Where(o => o.Int64Property == ByteOne).ToArray();
        Assert.Equal(1, int64IntegerQuery.Length);
        Assert.Equal(1, int64IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Bool()
    {
        var boolQuery = _realm.All<AllTypesObject>().Where(o => o.NullableBooleanProperty == true).ToArray();
        Assert.Equal(1, boolQuery.Length);
        Assert.Equal(true, boolQuery[0].NullableBooleanProperty);

        boolQuery = _realm.All<AllTypesObject>().Where(o => o.NullableBooleanProperty != null).ToArray();
        Assert.Equal(1, boolQuery.Length);
        Assert.Equal(true, boolQuery[0].NullableBooleanProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Byte()
    {
        var byteQuery = _realm.All<AllTypesObject>().Where(o => o.NullableByteProperty == ByteOne).ToArray();
        Assert.Equal(1, byteQuery.Length);
        Assert.Equal(ByteOne, byteQuery[0].NullableByteProperty);

        byteQuery = _realm.All<AllTypesObject>().Where(o => o.NullableByteProperty != null).ToArray();
        Assert.Equal(1, byteQuery.Length);
        Assert.Equal(ByteOne, byteQuery[0].NullableByteProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Char()
    {
        var charQuery = _realm.All<AllTypesObject>().Where(o => o.NullableCharProperty == 'a').ToArray();
        Assert.Equal(1, charQuery.Length);
        Assert.Equal('a', charQuery[0].NullableCharProperty);

        charQuery = _realm.All<AllTypesObject>().Where(o => o.NullableCharProperty != null).ToArray();
        Assert.Equal(1, charQuery.Length);
        Assert.Equal('a', charQuery[0].NullableCharProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Date()
    {
        var dateQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDateTimeOffsetProperty == TwoThousandSeventeen).ToArray();
        Assert.Equal(1, dateQuery.Length);
        Assert.Equal(TwoThousandSeventeen, dateQuery[0].NullableDateTimeOffsetProperty);

        dateQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDateTimeOffsetProperty != null).ToArray();
        Assert.Equal(1, dateQuery.Length);
        Assert.Equal(TwoThousandSeventeen, dateQuery[0].NullableDateTimeOffsetProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Double()
    {
        var doubleQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDoubleProperty == 1.0).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(1.0, doubleQuery[0].NullableDoubleProperty);

        doubleQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDoubleProperty != null).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(1.0, doubleQuery[0].NullableDoubleProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Decimal()
    {
        var decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimalProperty == DecimalOne).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(1, decimalQuery[0].NullableDecimalProperty);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimalProperty == LongOne).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(1, decimalQuery[0].NullableDecimalProperty);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimalProperty == Decimal128One).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(1, decimalQuery[0].NullableDecimalProperty);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimalProperty != null).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(1, decimalQuery[0].NullableDecimalProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Decimal128()
    {
        var decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimal128Property == Decimal128One).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(Decimal128One, decimalQuery[0].NullableDecimal128Property);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimal128Property == DecimalOne).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(Decimal128One, decimalQuery[0].NullableDecimal128Property);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimal128Property == LongOne).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(Decimal128One, decimalQuery[0].NullableDecimal128Property);

        decimalQuery = _realm.All<AllTypesObject>().Where(o => o.NullableDecimal128Property != null).ToArray();
        Assert.Equal(1, decimalQuery.Length);
        Assert.Equal(Decimal128One, decimalQuery[0].NullableDecimal128Property);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int16()
    {
        var shortQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt16Property == ShortOne).ToArray();
        Assert.Equal(1, shortQuery.Length);
        Assert.Equal(ShortOne, shortQuery[0].NullableInt16Property);

        shortQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt16Property != null).ToArray();
        Assert.Equal(1, shortQuery.Length);
        Assert.Equal(ShortOne, shortQuery[0].NullableInt16Property);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int32()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property == 1).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);

        intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property != null).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int64()
    {
        var longQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt64Property == 1L).ToArray();
        Assert.Equal(1, longQuery.Length);
        Assert.Equal(1L, longQuery[0].NullableInt64Property);

        longQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt64Property != null).ToArray();
        Assert.Equal(1, longQuery.Length);
        Assert.Equal(1L, longQuery[0].NullableInt64Property);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Float()
    {
        var floatQuery = _realm.All<AllTypesObject>().Where(o => o.NullableSingleProperty == 1f).ToArray();
        Assert.Equal(1, floatQuery.Length);
        Assert.Equal(1f, floatQuery[0].NullableSingleProperty);

        floatQuery = _realm.All<AllTypesObject>().Where(o => o.NullableSingleProperty != null).ToArray();
        Assert.Equal(1, floatQuery.Length);
        Assert.Equal(1f, floatQuery[0].NullableSingleProperty);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_ByteInteger()
    {
        var byteIntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableByteProperty != null).ToArray();
        Assert.Equal(1, byteIntegerQuery.Length);
        Assert.Equal(1, byteIntegerQuery[0].Id);

        byteIntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableByteProperty == ByteOne).ToArray();
        Assert.Equal(1, byteIntegerQuery.Length);
        Assert.Equal(1, byteIntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int16Integer()
    {
        var int16IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt16Property != null).ToArray();
        Assert.Equal(1, int16IntegerQuery.Length);
        Assert.Equal(1, int16IntegerQuery[0].Id);

        int16IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt16Property == ShortOne).ToArray();
        Assert.Equal(1, int16IntegerQuery.Length);
        Assert.Equal(1, int16IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int32Integer()
    {
        var int32IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt32Property != null).ToArray();
        Assert.Equal(1, int32IntegerQuery.Length);
        Assert.Equal(1, int32IntegerQuery[0].Id);

        int32IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt32Property == 1).ToArray();
        Assert.Equal(1, int32IntegerQuery.Length);
        Assert.Equal(1, int32IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenPropertyIsNullable_Int64Integer()
    {
        var int64IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt64Property != null).ToArray();
        Assert.Equal(1, int64IntegerQuery.Length);
        Assert.Equal(1, int64IntegerQuery[0].Id);

        int64IntegerQuery = _realm.All<CounterObject>().Where(o => o.NullableInt64Property == 1L).ToArray();
        Assert.Equal(1, int64IntegerQuery.Length);
        Assert.Equal(1, int64IntegerQuery[0].Id);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Bool()
    {
        bool? boolValue = true;
        var boolQuery = _realm.All<AllTypesObject>().Where(o => o.BooleanProperty == boolValue).ToArray();
        Assert.Equal(1, boolQuery.Length);
        Assert.True(boolQuery[0].BooleanProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Byte()
    {
        byte? byteValue = 1;
        var byteQuery = _realm.All<AllTypesObject>().Where(o => o.ByteProperty == byteValue).ToArray();
        Assert.Equal(1, byteQuery.Length);
        Assert.Equal(byteValue, byteQuery[0].ByteProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Char()
    {
        char? charValue = 'a';
        var charQuery = _realm.All<AllTypesObject>().Where(o => o.CharProperty == charValue).ToArray();
        Assert.Equal(1, charQuery.Length);
        Assert.Equal('a', charQuery[0].CharProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Date()
    {
        DateTimeOffset? dateValue = TwoThousandSeventeen;
        var dateQuery = _realm.All<AllTypesObject>().Where(o => o.DateTimeOffsetProperty == dateValue).ToArray();
        Assert.Equal(1, dateQuery.Length);
        Assert.Equal(dateValue, dateQuery[0].DateTimeOffsetProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Double()
    {
        double? doubleValue = 1.0;
        var doubleQuery = _realm.All<AllTypesObject>().Where(o => o.DoubleProperty == doubleValue).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(doubleValue, doubleQuery[0].DoubleProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Decimal()
    {
        decimal? decimalValue = 1M;
        var doubleQuery = _realm.All<AllTypesObject>().Where(o => o.DecimalProperty == decimalValue).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(decimalValue, doubleQuery[0].DecimalProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Decimal128()
    {
        Decimal128? decimalValue = 1;
        var doubleQuery = _realm.All<AllTypesObject>().Where(o => o.Decimal128Property == decimalValue).ToArray();
        Assert.Equal(1, doubleQuery.Length);
        Assert.Equal(decimalValue, doubleQuery[0].Decimal128Property);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Int16()
    {
        short? shortValue = 1;
        var shortQuery = _realm.All<AllTypesObject>().Where(o => o.Int16Property == shortValue).ToArray();
        Assert.Equal(1, shortQuery.Length);
        Assert.Equal(shortValue, shortQuery[0].Int16Property);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Int32()
    {
        int? intValue = 1;
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property == intValue).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].Int32Property);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Int64()
    {
        long? longValue = 1;
        var longQuery = _realm.All<AllTypesObject>().Where(o => o.Int64Property == longValue).ToArray();
        Assert.Equal(1, longQuery.Length);
        Assert.Equal(longValue, longQuery[0].Int64Property);
    }

    [Fact]
    public void Equal_WhenVariableIsNullable_Float()
    {
        float? floatValue = 1;
        var floatQuery = _realm.All<AllTypesObject>().Where(o => o.SingleProperty == floatValue).ToArray();
        Assert.Equal(1, floatQuery.Length);
        Assert.Equal(floatValue, floatQuery[0].SingleProperty);
    }

    [Fact]
    public void Equal_WhenVariableIsEnum()
    {
        var one = MyEnum.One;
        var enumQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property == (int)one).ToArray();
        Assert.Equal(1, enumQuery.Length);
        Assert.Equal(1, enumQuery[0].Int32Property);

        var reverseCastEnumQuery = _realm.All<AllTypesObject>().Where(o => (MyEnum)o.Int32Property == one).ToArray();
        Assert.Equal(1, reverseCastEnumQuery.Length);
        Assert.Equal(1, reverseCastEnumQuery[0].Int32Property);
    }

    [Fact]
    public void Equal_WhenVariableIsInlineEnum()
    {
        var enumQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property == (int)MyEnum.One).ToArray();
        Assert.Equal(1, enumQuery.Length);
        Assert.Equal(1, enumQuery[0].Int32Property);

        var reverseCastEnumQuery = _realm.All<AllTypesObject>().Where(o => (MyEnum)o.Int32Property == MyEnum.One).ToArray();
        Assert.Equal(1, reverseCastEnumQuery.Length);
        Assert.Equal(1, reverseCastEnumQuery[0].Int32Property);
    }

    [Fact]
    public void Equal_WhenVariableIsClassWithImplicitOperator_Fails()
    {
        var one = new MyOneClass();
        Assert.Throws<InvalidCastException>(() => _realm.All<AllTypesObject>().Where(o => o.Int32Property == one).ToArray());
    }

    [Fact]
    public void Equal_WhenVariableIsClassWithImplicitOperator_WhenCastToCorrectType_Succeeds()
    {
        int one = new MyOneClass();
        var classQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property == one).ToArray();
        Assert.Equal(1, classQuery.Length);
        Assert.Equal(1, classQuery[0].Int32Property);
    }

    [Fact]
    public void GreaterThan_WhenPropertyIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property > 0).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void GreaterThanOrEqual_WhenPropertyIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property >= 1).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void LessThan_WhenPropertyIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property < 2).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void LessThanOrEqual_WhenPropertyIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property <= 1).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void NotEqual_WhenPropertyIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.NullableInt32Property != 1).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Null(intQuery[0].NullableInt32Property);
    }

    [Fact]
    public void GreaterThan_WhenVariableIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property > NullableZero).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].Int32Property);
    }

    [Fact]
    public void GreaterThanOrEqual_WhenVariableIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property >= NullableOne).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].Int32Property);
    }

    [Fact]
    public void LessThan_WhenVariableIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property < NullableOne).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(0, intQuery[0].Int32Property);
    }

    [Fact]
    public void LessThanOrEqual_WhenVariableIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property <= NullableZero).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(0, intQuery[0].Int32Property);
    }

    [Fact]
    public void NotEqual_WhenVariableIsNullable()
    {
        var intQuery = _realm.All<AllTypesObject>().Where(o => o.Int32Property != NullableZero).ToArray();
        Assert.Equal(1, intQuery.Length);
        Assert.Equal(1, intQuery[0].Int32Property);
    }

    private enum MyEnum
    {
        Zero,
        One
    }

    private class MyOneClass
    {
        public static implicit operator int(MyOneClass _) => 1;
    }
}
