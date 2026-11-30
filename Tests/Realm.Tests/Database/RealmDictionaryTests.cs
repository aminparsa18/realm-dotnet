////////////////////////////////////////////////////////////////////////////
//
// Copyright 2020 Realm Inc.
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
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Bson;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RealmDictionaryTests : RealmInstanceTest
{
    #region Boolean

    public static IEnumerable<TestCaseData<bool>> BoolTestValues()
    {
        yield return new TestCaseData<bool>(true);
        yield return new TestCaseData<bool>(true, ("a", true));
        yield return new TestCaseData<bool>(false, ("b", false));
        yield return new TestCaseData<bool>(true, ("a", false), ("b", true));
        yield return new TestCaseData<bool>(false, ("a", true), ("b", false), ("c", true));
    }

    public static IEnumerable<TestCaseData<bool?>> NullableBoolTestValues()
    {
        yield return new TestCaseData<bool?>(true);
        yield return new TestCaseData<bool?>(true, ("a", true));
        yield return new TestCaseData<bool?>(true, ("b", false));
        yield return new TestCaseData<bool?>(false, ("c", null));
        yield return new TestCaseData<bool?>(true, ("a", false), ("b", true));
        yield return new TestCaseData<bool?>(null, ("a", true), ("b", false), ("c", null));
    }

    [Theory]
    [TestCaseSource(nameof(BoolTestValues))]
    public void Bool_Unmanaged(TestCaseData<bool> testData)
    {
        RunUnmanagedTests(o => o.BooleanDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableBoolTestValues))]
    public void NullableBool_Unmanaged(TestCaseData<bool?> testData)
    {
        RunUnmanagedTests(o => o.NullableBooleanDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(BoolTestValues))]
    public void Bool_Managed(TestCaseData<bool> testData)
    {
        RunManagedTests(o => o.BooleanDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableBoolTestValues))]
    public void NullableBool_Managed(TestCaseData<bool?> testData)
    {
        RunManagedTests(o => o.NullableBooleanDictionary, testData);
    }

    [Fact]
    public void Bool_Notifications()
    {
        RunManagedNotificationsTests(o => o.BooleanDictionary, BoolTestValues().Last());
    }

    [Fact]
    public void NullableBool_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableBooleanDictionary, NullableBoolTestValues().Last());
    }

    #endregion

    #region Byte

    public static IEnumerable<TestCaseData<byte>> ByteTestValues()
    {
        yield return new TestCaseData<byte>(5);
        yield return new TestCaseData<byte>(5, ("123", 123));
        yield return new TestCaseData<byte>(5, ("a", 1), ("b", 1), ("c", 1));
        yield return new TestCaseData<byte>(5, ("a", 1), ("b", 2), ("c", 3));
        yield return new TestCaseData<byte>(5, ("a", byte.MinValue), ("z", byte.MaxValue));
        yield return new TestCaseData<byte>(5, ("a", byte.MinValue), ("zero", 0), ("one", 1), ("z", byte.MaxValue));
    }

    public static IEnumerable<TestCaseData<byte?>> NullableByteTestValues()
    {
        yield return new TestCaseData<byte?>(5);
        yield return new TestCaseData<byte?>(null, ("123", 123));
        yield return new TestCaseData<byte?>(5, ("null", null));
        yield return new TestCaseData<byte?>(1, ("null1", null), ("null2", null));
        yield return new TestCaseData<byte?>(9, ("a", 1), ("b", null), ("c", 3));
        yield return new TestCaseData<byte?>(5, ("a", byte.MinValue), ("m", null), ("z", byte.MaxValue));
        yield return new TestCaseData<byte?>(5, ("a", byte.MinValue), ("zero", 0), ("null", null), ("one", 1), ("z", byte.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(ByteTestValues))]
    public void Byte_Unmanaged(TestCaseData<byte> testData)
    {
        RunUnmanagedTests(o => o.ByteDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableByteTestValues))]
    public void NullableByte_Unmanaged(TestCaseData<byte?> testData)
    {
        RunUnmanagedTests(o => o.NullableByteDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(ByteTestValues))]
    public void Byte_Managed(TestCaseData<byte> testData)
    {
        RunManagedTests(o => o.ByteDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableByteTestValues))]
    public void NullableByte_Managed(TestCaseData<byte?> testData)
    {
        RunManagedTests(o => o.NullableByteDictionary, testData);
    }

    [Fact]
    public void Byte_Notifications()
    {
        RunManagedNotificationsTests(o => o.ByteDictionary, ByteTestValues().Last());
    }

    [Fact]
    public void NullableByte_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableByteDictionary, NullableByteTestValues().Last());
    }

    #endregion

    #region Int16

    public static IEnumerable<TestCaseData<short>> Int16TestValues()
    {
        yield return new TestCaseData<short>(9);
        yield return new TestCaseData<short>(-5, ("123", 123));
        yield return new TestCaseData<short>(9, ("123", -123));
        yield return new TestCaseData<short>(19, ("a", 1), ("b", 1), ("c", 1));
        yield return new TestCaseData<short>(9, ("a", 1), ("b", 2), ("c", 3));
        yield return new TestCaseData<short>(49, ("a", short.MinValue), ("z", short.MaxValue));
        yield return new TestCaseData<short>(9, ("a", short.MinValue), ("zero", 0), ("one", 1), ("z", short.MaxValue));
    }

    public static IEnumerable<TestCaseData<short?>> NullableInt16TestValues()
    {
        yield return new TestCaseData<short?>(7);
        yield return new TestCaseData<short?>(7, ("123", 123));
        yield return new TestCaseData<short?>(null, ("123", -123));
        yield return new TestCaseData<short?>(7, ("null", null));
        yield return new TestCaseData<short?>(7, ("null1", null), ("null2", null));
        yield return new TestCaseData<short?>(-15, ("a", 1), ("b", null), ("c", 3));
        yield return new TestCaseData<short?>(7, ("a", short.MinValue), ("m", null), ("z", short.MaxValue));
        yield return new TestCaseData<short?>(7, ("a", short.MinValue), ("zero", 0), ("null", null), ("one", 1), ("z", short.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(Int16TestValues))]
    public void Int16_Unmanaged(TestCaseData<short> testData)
    {
        RunUnmanagedTests(o => o.Int16Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt16TestValues))]
    public void NullableInt16_Unmanaged(TestCaseData<short?> testData)
    {
        RunUnmanagedTests(o => o.NullableInt16Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(Int16TestValues))]
    public void Int16_Managed(TestCaseData<short> testData)
    {
        RunManagedTests(o => o.Int16Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt16TestValues))]
    public void NullableInt16_Managed(TestCaseData<short?> testData)
    {
        RunManagedTests(o => o.NullableInt16Dictionary, testData);
    }

    [Fact]
    public void Int16_Notifications()
    {
        RunManagedNotificationsTests(o => o.Int16Dictionary, Int16TestValues().Last());
    }

    [Fact]
    public void NullableInt16_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableInt16Dictionary, NullableInt16TestValues().Last());
    }

    #endregion

    #region Int32

    public static IEnumerable<TestCaseData<int>> Int32TestValues()
    {
        yield return new TestCaseData<int>(999);
        yield return new TestCaseData<int>(999, ("123", 123));
        yield return new TestCaseData<int>(999, ("123", -123));
        yield return new TestCaseData<int>(999, ("a", 1), ("b", 1), ("c", 1));
        yield return new TestCaseData<int>(999, ("a", 1), ("b", 2), ("c", 3));
        yield return new TestCaseData<int>(999, ("a", int.MinValue), ("z", int.MaxValue));
        yield return new TestCaseData<int>(999, ("a", int.MinValue), ("zero", 0), ("one", 1), ("z", int.MaxValue));
    }

    public static IEnumerable<TestCaseData<int?>> NullableInt32TestValues()
    {
        yield return new TestCaseData<int?>(777);
        yield return new TestCaseData<int?>(null, ("123", 123));
        yield return new TestCaseData<int?>(777, ("123", -123));
        yield return new TestCaseData<int?>(777, ("null", null));
        yield return new TestCaseData<int?>(777, ("null1", null), ("null2", null));
        yield return new TestCaseData<int?>(777, ("a", 1), ("b", null), ("c", 3));
        yield return new TestCaseData<int?>(null, ("a", int.MinValue), ("m", null), ("z", int.MaxValue));
        yield return new TestCaseData<int?>(777, ("a", int.MinValue), ("zero", 0), ("null", null), ("one", 1), ("z", int.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(Int32TestValues))]
    public void Int32_Unmanaged(TestCaseData<int> testData)
    {
        RunUnmanagedTests(o => o.Int32Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt32TestValues))]
    public void NullableInt32_Unmanaged(TestCaseData<int?> testData)
    {
        RunUnmanagedTests(o => o.NullableInt32Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(Int32TestValues))]
    public void Int32_Managed(TestCaseData<int> testData)
    {
        RunManagedTests(o => o.Int32Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt32TestValues))]
    public void NullableInt32_Managed(TestCaseData<int?> testData)
    {
        RunManagedTests(o => o.NullableInt32Dictionary, testData);
    }

    [Fact]
    public void Int32_Notifications()
    {
        RunManagedNotificationsTests(o => o.Int32Dictionary, Int32TestValues().Last());
    }

    [Fact]
    public void NullableInt32_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableInt32Dictionary, NullableInt32TestValues().Last());
    }

    #endregion

    #region Int64

    public static IEnumerable<TestCaseData<long>> Int64TestValues()
    {
        yield return new TestCaseData<long>(123456789);
        yield return new TestCaseData<long>(123456789, ("123", 123));
        yield return new TestCaseData<long>(123456789, ("123", -123));
        yield return new TestCaseData<long>(123456789, ("a", 1), ("b", 1), ("c", 1));
        yield return new TestCaseData<long>(123456789, ("a", 1), ("b", 2), ("c", 3));
        yield return new TestCaseData<long>(123456789, ("a", long.MinValue), ("z", long.MaxValue));
        yield return new TestCaseData<long>(123456789, ("a", long.MinValue), ("zero", 0), ("one", 1), ("z", long.MaxValue));
    }

    public static IEnumerable<TestCaseData<long?>> NullableInt64TestValues()
    {
        yield return new TestCaseData<long?>(1234);
        yield return new TestCaseData<long?>(null, ("123", 123));
        yield return new TestCaseData<long?>(1234, ("123", -123));
        yield return new TestCaseData<long?>(1234, ("null", null));
        yield return new TestCaseData<long?>(1234, ("null1", null), ("null2", null));
        yield return new TestCaseData<long?>(null, ("a", 1), ("b", null), ("c", 3));
        yield return new TestCaseData<long?>(1234, ("a", long.MinValue), ("m", null), ("z", long.MaxValue));
        yield return new TestCaseData<long?>(1234, ("a", long.MinValue), ("zero", 0), ("null", null), ("one", 1), ("z", long.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(Int64TestValues))]
    public void Int64_Unmanaged(TestCaseData<long> testData)
    {
        RunUnmanagedTests(o => o.Int64Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt64TestValues))]
    public void NullableInt64_Unmanaged(TestCaseData<long?> testData)
    {
        RunUnmanagedTests(o => o.NullableInt64Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(Int64TestValues))]
    public void Int64_Managed(TestCaseData<long> testData)
    {
        RunManagedTests(o => o.Int64Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableInt64TestValues))]
    public void NullableInt64_Managed(TestCaseData<long?> testData)
    {
        RunManagedTests(o => o.NullableInt64Dictionary, testData);
    }

    [Fact]
    public void Int64_Notifications()
    {
        RunManagedNotificationsTests(o => o.Int64Dictionary, Int64TestValues().Last());
    }

    [Fact]
    public void NullableInt64_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableInt64Dictionary, NullableInt64TestValues().Last());
    }
    #endregion

    #region Float

    public static IEnumerable<TestCaseData<float>> FloatTestValues()
    {
        yield return new TestCaseData<float>(1.23f);
        yield return new TestCaseData<float>(1.23f, ("123", 123.123f));
        yield return new TestCaseData<float>(1.23f, ("123", -123.456f));
        yield return new TestCaseData<float>(1.23f, ("a", 1.1f), ("b", 1.1f), ("c", 1.1f));
        yield return new TestCaseData<float>(0.8f, ("a", 1), ("b", 2.2f), ("c", 3.3f));
        yield return new TestCaseData<float>(1.23f, ("a", float.MinValue), ("z", float.MaxValue));
        yield return new TestCaseData<float>(1.23f, ("a", float.MinValue), ("zero", 0.0f), ("one", 1.1f), ("z", float.MaxValue));
    }

    public static IEnumerable<TestCaseData<float?>> NullableFloatTestValues()
    {
        yield return new TestCaseData<float?>(999.888f);
        yield return new TestCaseData<float?>(999.888f, ("123", 123.123f));
        yield return new TestCaseData<float?>(999.888f, ("123", -123.456f));
        yield return new TestCaseData<float?>(null, ("null", null));
        yield return new TestCaseData<float?>(999.888f, ("null1", null), ("null2", null));
        yield return new TestCaseData<float?>(null, ("a", 1), ("b", null), ("c", 3.3f));
        yield return new TestCaseData<float?>(999.888f, ("a", float.MinValue), ("m", null), ("z", float.MaxValue));
        yield return new TestCaseData<float?>(999.888f, ("a", float.MinValue), ("zero", 0), ("null", null), ("one", 1.1f), ("z", float.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(FloatTestValues))]
    public void Float_Unmanaged(TestCaseData<float> testData)
    {
        RunUnmanagedTests(o => o.SingleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableFloatTestValues))]
    public void NullableFloat_Unmanaged(TestCaseData<float?> testData)
    {
        RunUnmanagedTests(o => o.NullableSingleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(FloatTestValues))]
    public void Float_Managed(TestCaseData<float> testData)
    {
        RunManagedTests(o => o.SingleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableFloatTestValues))]
    public void NullableFloat_Managed(TestCaseData<float?> testData)
    {
        RunManagedTests(o => o.NullableSingleDictionary, testData);
    }

    [Fact]
    public void Float_Notifications()
    {
        RunManagedNotificationsTests(o => o.SingleDictionary, FloatTestValues().Last());
    }

    [Fact]
    public void NullableFloat_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableSingleDictionary, NullableFloatTestValues().Last());
    }

    #endregion

    #region Double

    public static IEnumerable<TestCaseData<double>> DoubleTestValues()
    {
        yield return new TestCaseData<double>(789.123);
        yield return new TestCaseData<double>(789.123, ("123", 123.123));
        yield return new TestCaseData<double>(789.123, ("123", -123.456));
        yield return new TestCaseData<double>(789.123, ("a", 1.1), ("b", 1.1), ("c", 1.1));
        yield return new TestCaseData<double>(789.123, ("a", 1), ("b", 2.2), ("c", 3.3));
        yield return new TestCaseData<double>(789.123, ("a", 1), ("b", 2.2), ("c", 3.3), ("d", 4385948963486946854968945789458794538793438693486934869.238593285932859238952398));
        yield return new TestCaseData<double>(789.123, ("a", double.MinValue), ("z", double.MaxValue));
        yield return new TestCaseData<double>(789.123, ("a", double.MinValue), ("zero", 0.0), ("one", 1.1), ("z", double.MaxValue));
    }

    public static IEnumerable<TestCaseData<double?>> NullableDoubleTestValues()
    {
        yield return new TestCaseData<double?>(-123.789);
        yield return new TestCaseData<double?>(-123.789, ("123", 123.123));
        yield return new TestCaseData<double?>(null, ("123", -123.456));
        yield return new TestCaseData<double?>(-123.789, ("null", null));
        yield return new TestCaseData<double?>(-123.789, ("null1", null), ("null2", null));
        yield return new TestCaseData<double?>(-123.789, ("a", 1), ("b", null), ("c", 3.3));
        yield return new TestCaseData<double?>(null, ("a", 1), ("b", null), ("c", 3.3), ("d", 4385948963486946854968945789458794538793438693486934869.238593285932859238952398));
        yield return new TestCaseData<double?>(-123.789, ("a", double.MinValue), ("m", null), ("z", double.MaxValue));
        yield return new TestCaseData<double?>(-123.789, ("a", double.MinValue), ("zero", 0), ("null", null), ("one", 1.1), ("z", double.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(DoubleTestValues))]
    public void Double_Unmanaged(TestCaseData<double> testData)
    {
        RunUnmanagedTests(o => o.DoubleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDoubleTestValues))]
    public void NullableDouble_Unmanaged(TestCaseData<double?> testData)
    {
        RunUnmanagedTests(o => o.NullableDoubleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(DoubleTestValues))]
    public void Double_Managed(TestCaseData<double> testData)
    {
        RunManagedTests(o => o.DoubleDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDoubleTestValues))]
    public void NullableDouble_Managed(TestCaseData<double?> testData)
    {
        RunManagedTests(o => o.NullableDoubleDictionary, testData);
    }

    [Fact]
    public void Double_Notifications()
    {
        RunManagedNotificationsTests(o => o.DoubleDictionary, DoubleTestValues().Last());
    }

    [Fact]
    public void NullableDouble_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableDoubleDictionary, NullableDoubleTestValues().Last());
    }

    #endregion

    #region Decimal

    public static IEnumerable<TestCaseData<decimal>> DecimalTestValues()
    {
        yield return new TestCaseData<decimal>(11.11m);
        yield return new TestCaseData<decimal>(11.11m, ("123", 123.123m));
        yield return new TestCaseData<decimal>(11.11m, ("123", -123.456m));
        yield return new TestCaseData<decimal>(11.11m, ("a", 1.1m), ("b", 1.1m), ("c", 1.1m));
        yield return new TestCaseData<decimal>(11.11m, ("a", 1), ("b", 2.2m), ("c", 3.3m));
        yield return new TestCaseData<decimal>(11.11m, ("a", 1), ("b", 2.2m), ("c", 3.3m), ("d", 43859489538793438693486934869.238436346943634634634634634634634634634593285932859238952398m));
        yield return new TestCaseData<decimal>(11.11m, ("a", decimal.MinValue), ("z", decimal.MaxValue));
        yield return new TestCaseData<decimal>(11.11m, ("a", decimal.MinValue), ("zero", 0.0m), ("one", 1.1m), ("z", decimal.MaxValue));
    }

    public static IEnumerable<TestCaseData<decimal?>> NullableDecimalTestValues()
    {
        yield return new TestCaseData<decimal?>(12.12m);
        yield return new TestCaseData<decimal?>(null, ("123", 123.123m));
        yield return new TestCaseData<decimal?>(12.12m, ("123", -123.456m));
        yield return new TestCaseData<decimal?>(12.12m, ("null", null));
        yield return new TestCaseData<decimal?>(12.12m, ("null1", null), ("null2", null));
        yield return new TestCaseData<decimal?>(12.12m, ("a", 1), ("b", null), ("c", 3.3m));
        yield return new TestCaseData<decimal?>(12.12m, ("a", 1), ("b", null), ("c", 3.3m), ("d", 43859489538793438693486934869.238436346943634634634634634634634634634593285932859238952398m));
        yield return new TestCaseData<decimal?>(12.12m, ("a", decimal.MinValue), ("m", null), ("z", decimal.MaxValue));
        yield return new TestCaseData<decimal?>(null, ("a", decimal.MinValue), ("zero", 0), ("null", null), ("one", 1.1m), ("z", decimal.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(DecimalTestValues))]
    public void Decimal_Unmanaged(TestCaseData<decimal> testData)
    {
        RunUnmanagedTests(o => o.DecimalDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDecimalTestValues))]
    public void NullableDecimal_Unmanaged(TestCaseData<decimal?> testData)
    {
        RunUnmanagedTests(o => o.NullableDecimalDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(DecimalTestValues))]
    public void Decimal_Managed(TestCaseData<decimal> testData)
    {
        RunManagedTests(o => o.DecimalDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDecimalTestValues))]
    public void NullableDecimal_Managed(TestCaseData<decimal?> testData)
    {
        RunManagedTests(o => o.NullableDecimalDictionary, testData);
    }

    [Fact]
    public void Decimal_Notifications()
    {
        RunManagedNotificationsTests(o => o.DecimalDictionary, DecimalTestValues().Last());
    }

    [Fact]
    public void NullableDecimal_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableDecimalDictionary, NullableDecimalTestValues().Last());
    }

    #endregion

    #region Decimal128

    public static IEnumerable<TestCaseData<Decimal128>> Decimal128TestValues()
    {
        yield return new TestCaseData<Decimal128>(1.5m);
        yield return new TestCaseData<Decimal128>(1.5m, ("123", 123.123m));
        yield return new TestCaseData<Decimal128>(1.5m, ("123", -123.456m));
        yield return new TestCaseData<Decimal128>(1.5m, ("a", 1.1m), ("b", 1.1m), ("c", 1.1m));
        yield return new TestCaseData<Decimal128>(1.5m, ("a", 1), ("b", 2.2m), ("c", 3.3m));
        yield return new TestCaseData<Decimal128>(1.5m, ("a", 1), ("b", 2.2m), ("c", 3.3m), ("d", 43859489538793438693486934869.238436346943634634634634634634634634634593285932859238952398m));
        yield return new TestCaseData<Decimal128>(1.5m, ("a", decimal.MinValue), ("a1", Decimal128.MinValue), ("z", decimal.MaxValue), ("z1", Decimal128.MaxValue));
        yield return new TestCaseData<Decimal128>(1.5m, ("a", Decimal128.MinValue), ("zero", 0.0m), ("one", 1.1m), ("z", Decimal128.MaxValue));
    }

    public static IEnumerable<TestCaseData<Decimal128?>> NullableDecimal128TestValues()
    {
        yield return new TestCaseData<Decimal128?>(-9.7m);
        yield return new TestCaseData<Decimal128?>(-9.7m, ("123", 123.123m));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("123", -123.456m));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("null", null));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("null1", null), ("null2", null));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("a", 1), ("b", null), ("c", 3.3m));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("a", 1), ("b", null), ("c", 3.3m), ("d", 43859489538793438693486934869.238436346943634634634634634634634634634593285932859238952398m));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("a", decimal.MinValue), ("a1", Decimal128.MinValue), ("m", null), ("z", decimal.MaxValue), ("z1", Decimal128.MaxValue));
        yield return new TestCaseData<Decimal128?>(-9.7m, ("a", Decimal128.MinValue), ("zero", 0), ("null", null), ("one", 1.1m), ("z", Decimal128.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(Decimal128TestValues))]
    public void Decimal128_Unmanaged(TestCaseData<Decimal128> testData)
    {
        RunUnmanagedTests(o => o.Decimal128Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDecimal128TestValues))]
    public void NullableDecimal128_Unmanaged(TestCaseData<Decimal128?> testData)
    {
        RunUnmanagedTests(o => o.NullableDecimal128Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(Decimal128TestValues))]
    public void Decimal128_Managed(TestCaseData<Decimal128> testData)
    {
        RunManagedTests(o => o.Decimal128Dictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDecimal128TestValues))]
    public void NullableDecimal128_Managed(TestCaseData<Decimal128?> testData)
    {
        RunManagedTests(o => o.NullableDecimal128Dictionary, testData);
    }

    [Fact]
    public void Decimal128_Notifications()
    {
        RunManagedNotificationsTests(o => o.Decimal128Dictionary, Decimal128TestValues().Last());
    }

    [Fact]
    public void NullableDecimal128_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableDecimal128Dictionary, NullableDecimal128TestValues().Last());
    }

    #endregion

    #region ObjectId

    private static readonly ObjectId ObjectId0 = TestHelpers.GenerateRepetitiveObjectId(0);
    private static readonly ObjectId ObjectId1 = TestHelpers.GenerateRepetitiveObjectId(1);
    private static readonly ObjectId ObjectId2 = TestHelpers.GenerateRepetitiveObjectId(2);
    private static readonly ObjectId ObjectIdMax = TestHelpers.GenerateRepetitiveObjectId(byte.MaxValue);

    public static IEnumerable<TestCaseData<ObjectId>> ObjectIdTestValues()
    {
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId());
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("123", ObjectId1));
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("123", ObjectId2));
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("a", ObjectId1), ("b", ObjectId1), ("c", ObjectId1));
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("a", ObjectId0), ("b", ObjectId1), ("c", ObjectId2));
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("a", ObjectId0), ("z", ObjectIdMax));
        yield return new TestCaseData<ObjectId>(ObjectId.GenerateNewId(), ("a", ObjectId0), ("zero", ObjectId1), ("one", ObjectId2), ("z", ObjectIdMax));
    }

    public static IEnumerable<TestCaseData<ObjectId?>> NullableObjectIdTestValues()
    {
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId());
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("123", ObjectId1));
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("123", ObjectId2));
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("null", null));
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("null1", null), ("null2", null));
        yield return new TestCaseData<ObjectId?>(null, ("a", ObjectId0), ("b", null), ("c", ObjectId2));
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("a", ObjectId2), ("b", null), ("c", ObjectId1), ("d", ObjectId0));
        yield return new TestCaseData<ObjectId?>(ObjectId.GenerateNewId(), ("a", ObjectId0), ("m", null), ("z", ObjectIdMax));
        yield return new TestCaseData<ObjectId?>(null, ("a", ObjectId0), ("zero", ObjectId1), ("null", null), ("one", ObjectId2), ("z", ObjectIdMax));
    }

    [Theory]
    [TestCaseSource(nameof(ObjectIdTestValues))]
    public void ObjectId_Unmanaged(TestCaseData<ObjectId> testData)
    {
        RunUnmanagedTests(o => o.ObjectIdDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableObjectIdTestValues))]
    public void NullableObjectId_Unmanaged(TestCaseData<ObjectId?> testData)
    {
        RunUnmanagedTests(o => o.NullableObjectIdDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(ObjectIdTestValues))]
    public void ObjectId_Managed(TestCaseData<ObjectId> testData)
    {
        RunManagedTests(o => o.ObjectIdDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableObjectIdTestValues))]
    public void NullableObjectId_Managed(TestCaseData<ObjectId?> testData)
    {
        RunManagedTests(o => o.NullableObjectIdDictionary, testData);
    }

    [Fact]
    public void ObjectId_Notifications()
    {
        RunManagedNotificationsTests(o => o.ObjectIdDictionary, ObjectIdTestValues().Last());
    }

    [Fact]
    public void NullableObjectId_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableObjectIdDictionary, NullableObjectIdTestValues().Last());
    }

    #endregion

    #region DateTimeOffset

    private static readonly DateTimeOffset Date0 = new(0, TimeSpan.Zero);
    private static readonly DateTimeOffset Date1 = new(1999, 3, 4, 5, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Date2 = new(2030, 1, 3, 9, 25, 34, TimeSpan.FromHours(3));

    public static IEnumerable<TestCaseData<DateTimeOffset>> DateTimeOffsetTestValues()
    {
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow);
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("123", Date1));
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("123", Date2));
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("a", Date1), ("b", Date1), ("c", Date1));
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("a", Date0), ("b", Date1), ("c", Date2));
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("a", DateTimeOffset.MinValue), ("z", DateTimeOffset.MaxValue));
        yield return new TestCaseData<DateTimeOffset>(DateTimeOffset.UtcNow, ("a", DateTimeOffset.MinValue), ("zero", Date1), ("one", Date2), ("z", DateTimeOffset.MaxValue));
    }

    public static IEnumerable<TestCaseData<DateTimeOffset?>> NullableDateTimeOffsetTestValues()
    {
        yield return new TestCaseData<DateTimeOffset?>(null);
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("123", Date1));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("123", Date2));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("null", null));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("null1", null), ("null2", null));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("a", Date0), ("b", null), ("c", Date2));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("a", Date2), ("b", null), ("c", Date1), ("d", Date0));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("a", DateTimeOffset.MinValue), ("m", null), ("z", DateTimeOffset.MaxValue));
        yield return new TestCaseData<DateTimeOffset?>(DateTimeOffset.UtcNow, ("a", DateTimeOffset.MinValue), ("zero", Date1), ("null", null), ("one", Date2), ("z", DateTimeOffset.MaxValue));
    }

    [Theory]
    [TestCaseSource(nameof(DateTimeOffsetTestValues))]
    public void DateTimeOffset_Unmanaged(TestCaseData<DateTimeOffset> testData)
    {
        RunUnmanagedTests(o => o.DateTimeOffsetDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDateTimeOffsetTestValues))]
    public void NullableDateTimeOffset_Unmanaged(TestCaseData<DateTimeOffset?> testData)
    {
        RunUnmanagedTests(o => o.NullableDateTimeOffsetDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(DateTimeOffsetTestValues))]
    public void DateTimeOffset_Managed(TestCaseData<DateTimeOffset> testData)
    {
        RunManagedTests(o => o.DateTimeOffsetDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableDateTimeOffsetTestValues))]
    public void NullableDateTimeOffset_Managed(TestCaseData<DateTimeOffset?> testData)
    {
        RunManagedTests(o => o.NullableDateTimeOffsetDictionary, testData);
    }

    [Fact]
    public void DateTimeOffset_Notifications()
    {
        RunManagedNotificationsTests(o => o.DateTimeOffsetDictionary, DateTimeOffsetTestValues().Last());
    }

    [Fact]
    public void NullableDateTimeOffset_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableDateTimeOffsetDictionary, NullableDateTimeOffsetTestValues().Last());
    }

    #endregion

    #region String

    public static IEnumerable<TestCaseData<string>> StringTestValues()
    {
        yield return new TestCaseData<string>(string.Empty);
        yield return new TestCaseData<string>(string.Empty, ("123", "abc"));
        yield return new TestCaseData<string>(string.Empty, ("123", "ced"));
        yield return new TestCaseData<string>(string.Empty, ("a", "AbCdEfG"), ("b", "HiJklMn"), ("c", "OpQrStU"));
        yield return new TestCaseData<string>(string.Empty, ("a", "vwxyz"), ("b", string.Empty), ("c", " "));
        yield return new TestCaseData<string>(string.Empty, ("a", string.Empty), ("z", "aa bb cc dd ee ff gg hh ii jj kk ll mm nn oo pp qq rr ss tt uu vv ww xx yy zz"));
        yield return new TestCaseData<string>(string.Empty, ("a", string.Empty), ("zero", "lorem ipsum"), ("one", "-1234567890"), ("z", "lololo"));
    }

    public static IEnumerable<TestCaseData<string?>> NullableStringTestValues()
    {
        yield return new TestCaseData<string?>(string.Empty);
        yield return new TestCaseData<string?>(null, ("123", "abc"));
        yield return new TestCaseData<string?>(string.Empty, ("123", "ced"));
        yield return new TestCaseData<string?>(string.Empty, ("null", null));
        yield return new TestCaseData<string?>(string.Empty, ("null1", null), ("null2", null));
        yield return new TestCaseData<string?>(string.Empty, ("a", "AbCdEfG"), ("b", null), ("c", "OpQrStU"));
        yield return new TestCaseData<string?>(null, ("a", "vwxyz"), ("b", null), ("c", string.Empty), ("d", " "));
        yield return new TestCaseData<string?>(string.Empty, ("a", string.Empty), ("m", null), ("z", "aa bb cc dd ee ff gg hh ii jj kk ll mm nn oo pp qq rr ss tt uu vv ww xx yy zz"));
        yield return new TestCaseData<string?>(string.Empty, ("a", string.Empty), ("zero", "lorem ipsum"), ("null", null), ("one", "-1234567890"), ("z", "lololo"));
    }

    [Theory]
    [TestCaseSource(nameof(StringTestValues))]
    public void String_Unmanaged(TestCaseData<string> testData)
    {
        RunUnmanagedTests(o => o.StringDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableStringTestValues))]
    public void NullableString_Unmanaged(TestCaseData<string?> testData)
    {
        RunUnmanagedTests(o => o.NullableStringDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(StringTestValues))]
    public void String_Managed(TestCaseData<string> testData)
    {
        RunManagedTests(o => o.StringDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableStringTestValues))]
    public void NullableString_Managed(TestCaseData<string?> testData)
    {
        RunManagedTests(o => o.NullableStringDictionary, testData);
    }

    [Fact]
    public void String_Notifications()
    {
        RunManagedNotificationsTests(o => o.StringDictionary, StringTestValues().Last());
    }

    [Fact]
    public void NullableString_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableStringDictionary, NullableStringTestValues().Last());
    }

    #endregion

    #region Binary

    public static IEnumerable<TestCaseData<byte[]>> BinaryTestValues()
    {
        yield return new TestCaseData<byte[]>(Array.Empty<byte>());
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("123", new byte[] { 1, 2, 3 }));
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("123", new byte[] { 4, 5, 6 }));
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("a", new byte[] { 2, 54, 98, 123 }), ("b", new byte[] { byte.MinValue, byte.MaxValue, 0 }), ("c", new byte[] { 1, 1, 1 }));
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("a", new byte[] { 1 }), ("b", Array.Empty<byte>()), ("c", new byte[] { 0 }));
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("a", Array.Empty<byte>()), ("z", new byte[] { 11, 22, 33, 44, 55, 66, 77, 88, 99 }));
        yield return new TestCaseData<byte[]>(Array.Empty<byte>(), ("a", Array.Empty<byte>()), ("zero", new byte[] { byte.MinValue }), ("one", new byte[] { byte.MaxValue }), ("z", new byte[] { 99, 77, 55, 33, 128 }));
    }

    public static IEnumerable<TestCaseData<byte[]?>> NullableBinaryTestValues()
    {
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>());
        yield return new TestCaseData<byte[]?>(null, ("123", new byte[] { 1, 2, 3 }));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("123", new byte[] { 4, 5, 6 }));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("null", null));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("null1", null), ("null2", null));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("a", new byte[] { byte.MinValue, byte.MaxValue, 0 }), ("b", null), ("c", new byte[] { 1, 1, 1 }));
        yield return new TestCaseData<byte[]?>(null, ("a", new byte[] { 1 }), ("b", null), ("c", Array.Empty<byte>()), ("d", new byte[] { 0 }));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("a", Array.Empty<byte>()), ("m", null), ("z", new byte[] { 11, 22, 33, 44, 55, 66, 77, 88, 99 }));
        yield return new TestCaseData<byte[]?>(Array.Empty<byte>(), ("a", Array.Empty<byte>()), ("zero", new byte[] { byte.MinValue }), ("null", null), ("one", new byte[] { byte.MaxValue }), ("z", new byte[] { 99, 77, 55, 33, 128 }));
    }

    [Theory]
    [TestCaseSource(nameof(BinaryTestValues))]
    public void Binary_Unmanaged(TestCaseData<byte[]> testData)
    {
        RunUnmanagedTests(o => o.BinaryDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableBinaryTestValues))]
    public void NullableBinary_Unmanaged(TestCaseData<byte[]?> testData)
    {
        RunUnmanagedTests(o => o.NullableBinaryDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(BinaryTestValues))]
    public void Binary_Managed(TestCaseData<byte[]> testData)
    {
        RunManagedTests(o => o.BinaryDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(NullableBinaryTestValues))]
    public void NullableBinary_Managed(TestCaseData<byte[]?> testData)
    {
        RunManagedTests(o => o.NullableBinaryDictionary, testData);
    }

    [Fact]
    public void Binary_Notifications()
    {
        RunManagedNotificationsTests(o => o.BinaryDictionary, BinaryTestValues().Last());
    }

    [Fact]
    public void NullableBinary_Notifications()
    {
        RunManagedNotificationsTests(o => o.NullableBinaryDictionary, NullableBinaryTestValues().Last());
    }

    #endregion

    #region Objects

    public static IEnumerable<TestCaseData<IntPropertyObject?>> ObjectTestValues()
    {
        yield return new TestCaseData<IntPropertyObject?>(null);
        yield return new TestCaseData<IntPropertyObject?>(obj => obj == null ? null : new IntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, null, ("123", new IntPropertyObject { Int = 1 }));
        yield return new TestCaseData<IntPropertyObject?>(obj => obj == null ? null : new IntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new IntPropertyObject(), ("123", new IntPropertyObject { Int = 1 }));
        yield return new TestCaseData<IntPropertyObject?>(obj => obj == null ? null : new IntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new IntPropertyObject(), ("null", null));
        yield return new TestCaseData<IntPropertyObject?>(obj => obj == null ? null : new IntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new IntPropertyObject(), ("null1", null), ("null2", null));

        var sameObject = new IntPropertyObject();
        yield return new TestCaseData<IntPropertyObject?>(obj => obj == null ? null : new IntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new IntPropertyObject(), ("a", sameObject), ("b", null), ("c", sameObject));
    }

    [Theory]
    [TestCaseSource(nameof(ObjectTestValues))]
    public void Object_Unmanaged(TestCaseData<IntPropertyObject?> testData)
    {
        RunUnmanagedTests(o => o.ObjectDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(ObjectTestValues))]
    public void Object_Managed(TestCaseData<IntPropertyObject?> testData)
    {
        RunManagedTests(o => o.ObjectDictionary, testData);
    }

    [Fact]
    public void Object_Notifications()
    {
        RunManagedNotificationsTests(o => o.ObjectDictionary, ObjectTestValues().Last());
    }

    #endregion

    #region Embedded Objects

    public static IEnumerable<TestCaseData<EmbeddedIntPropertyObject?>> EmbeddedObjectTestValues()
    {
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(null);
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(obj => obj == null ? null : new EmbeddedIntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, null, ("123", new EmbeddedIntPropertyObject { Int = 1 }));
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(obj => obj == null ? null : new EmbeddedIntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new EmbeddedIntPropertyObject(), ("123", new EmbeddedIntPropertyObject { Int = 1 }));
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(obj => obj == null ? null : new EmbeddedIntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new EmbeddedIntPropertyObject(), ("null", null));
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(obj => obj == null ? null : new EmbeddedIntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new EmbeddedIntPropertyObject(), ("null1", null), ("null2", null));
        yield return new TestCaseData<EmbeddedIntPropertyObject?>(obj => obj == null ? null : new EmbeddedIntPropertyObject { Int = obj.Int }, (x, y) => x?.Int == y?.Int, new EmbeddedIntPropertyObject(), ("a", new EmbeddedIntPropertyObject { Int = 1 }), ("b", null), ("c", new EmbeddedIntPropertyObject { Int = 2 }));
    }

    [Theory]
    [TestCaseSource(nameof(EmbeddedObjectTestValues))]
    public void EmbeddedObject_Unmanaged(TestCaseData<EmbeddedIntPropertyObject?> testData)
    {
        RunUnmanagedTests(o => o.EmbeddedObjectDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(EmbeddedObjectTestValues))]
    public void EmbeddedObject_Managed(TestCaseData<EmbeddedIntPropertyObject?> testData)
    {
        RunManagedTests(o => o.EmbeddedObjectDictionary, testData);
    }

    [Fact]
    public void EmbeddedObject_Notifications()
    {
        RunManagedNotificationsTests(o => o.EmbeddedObjectDictionary, EmbeddedObjectTestValues().Last());
    }

    #endregion

    #region RealmValue

    public static IEnumerable<TestCaseData<RealmValue>> RealmValueTestValues()
    {
        yield return new TestCaseData<RealmValue>(
            "sampleValue",
            ("nullKey", RealmValue.Null),
            ("intKey", RealmValue.Create(10, RealmValueType.Int)),
            ("boolKey", RealmValue.Create(true, RealmValueType.Bool)),
            ("stringKey", RealmValue.Create("abc", RealmValueType.String)),
            ("dataKey", RealmValue.Create(new byte[] { 0, 1, 2 }, RealmValueType.Data)),
            ("dateKey", RealmValue.Create(DateTimeOffset.FromUnixTimeSeconds(1616137641), RealmValueType.Date)),
            ("floatKey", RealmValue.Create(1.5f, RealmValueType.Float)),
            ("doubleKey", RealmValue.Create(2.5d, RealmValueType.Double)),
            ("decimalKey", RealmValue.Create(5m, RealmValueType.Decimal128)),
            ("objectIdKey", RealmValue.Create(new ObjectId("5f63e882536de46d71877979"), RealmValueType.ObjectId)),
            ("guidKey", RealmValue.Create(new Guid("{F2952191-A847-41C3-8362-497F92CB7D24}"), RealmValueType.Guid)),
            ("objectKey", RealmValue.Create(new IntPropertyObject { Int = 10 }, RealmValueType.Object)));
    }

    [Theory]
    [TestCaseSource(nameof(RealmValueTestValues))]
    public void RealmValue_Unmanaged(TestCaseData<RealmValue> testData)
    {
        RunUnmanagedTests(o => o.RealmValueDictionary, testData);
    }

    [Theory]
    [TestCaseSource(nameof(RealmValueTestValues))]
    public void RealmValue_Managed(TestCaseData<RealmValue> testData)
    {
        RunManagedTests(o => o.RealmValueDictionary, testData);
    }

    [Fact]
    public void RealmValue_Notifications()
    {
        RunManagedNotificationsTests(o => o.RealmValueDictionary, RealmValueTestValues().Last());
    }

    #endregion

    [Fact]
    public void CanBeQueried()
    {
        var first = new DictionariesObject();
        first.StringDictionary.Add("a", "b");
        first.StringDictionary.Add("c", "d");

        var second = new DictionariesObject();
        second.StringDictionary.Add("ab", "cd");

        _realm.Write(() =>
        {
            _realm.Add(first);
            _realm.Add(second);
        });

        var equals = _realm.All<DictionariesObject>().Filter($"{nameof(StringDictionary)}.@keys == 'a'");
        AssertEx.Equivalent(new[] { first }, equals);

        var valueContains = _realm.All<DictionariesObject>().Filter($"{nameof(StringDictionary)}.@values contains 'd'");
        AssertEx.Equivalent(new[] { first, second }, valueContains);

        var startsWith = _realm.All<DictionariesObject>().Filter($"{nameof(StringDictionary)}.@keys beginswith 'f'");
        Assert.Empty(startsWith);
    }

    [Theory]
    [InlineData(".", "contains '.'")]
    [InlineData("$", "starts with '$'")]
    [InlineData("$foo", "starts with '$'")]
    [InlineData("foo.bar", "contains '.'")]
    [InlineData("foo.", "contains '.'")]
    public void InvalidKeys_ThrowNotSupportedException(string key, string expectedErrorFragment)
    {
        _realm.Write(() =>
        {
            var dict = _realm.Add(new DictionariesObject()).StringDictionary;
            Assert.Contains(expectedErrorFragment, Assert.Throws<NotSupportedException>(() => dict[key] = "abc").Message, StringComparison.Ordinal);
            Assert.Contains(expectedErrorFragment, Assert.Throws<NotSupportedException>(() => dict.Add(key, "abc")).Message, StringComparison.Ordinal);
            Assert.Contains(expectedErrorFragment, Assert.Throws<NotSupportedException>(() => dict.Add(new KeyValuePair<string, string>(key, "abc"))).Message, StringComparison.Ordinal);

            var unmanaged = new DictionariesObject();
            unmanaged.StringDictionary[key] = "foo-bar";

            Assert.Contains(expectedErrorFragment, Assert.Throws<NotSupportedException>(() => _realm.Add(unmanaged)).Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void NullKey_ThrowsArgumentNullException()
    {
        _realm.Write(() =>
        {
            var dict = _realm.Add(new DictionariesObject()).StringDictionary;
            Assert.Throws<ArgumentNullException>(() => dict[null!] = "abc");
            Assert.Throws<ArgumentNullException>(() => dict.Add(null!, "abc"));
            Assert.Throws<ArgumentNullException>(() => dict.Add(new KeyValuePair<string, string>(null!, "abc")));
        });
    }

    [Theory]
    [InlineData("a$")]
    [InlineData("a$$$$$$$$$")]
    [InlineData("_$_$_")]
    public void Key_MayContainDollarSign(string key)
    {
        _realm.Write(() =>
        {
            var dict = _realm.Add(new DictionariesObject()).StringDictionary;
            dict[key] = "abc";
            dict.Clear();

            dict.Add(key, "abc");
            dict.Clear();

            dict.Add(new KeyValuePair<string, string>(key, "abc"));
        });
    }

    [Fact]
    public void ObjectFromAnotherRealm_ThrowsRealmException()
    {
        var realm2 = GetRealm(CreateConfiguration(Guid.NewGuid().ToString()));

        var item = new IntPropertyObject { Int = 5 };
        var embeddedItem = new EmbeddedIntPropertyObject { Int = 10 };

        var obj1 = _realm.Write(() =>
        {
            return _realm.Add(new DictionariesObject());
        });

        var obj2 = realm2.Write(() =>
        {
            return realm2.Add(new DictionariesObject());
        });

        _realm.Write(() =>
        {
            obj1.ObjectDictionary["foo"] = item;
            obj1.EmbeddedObjectDictionary["foo"] = embeddedItem;
        });

        Assert.Contains("object that is already in another realm", Assert.Throws<RealmException>(() => realm2.Write(() => obj2.ObjectDictionary["foo"] = item)).Message, StringComparison.Ordinal);
        Assert.Contains("embedded object that is already managed", Assert.Throws<RealmException>(() => realm2.Write(() => obj2.EmbeddedObjectDictionary["foo"] = embeddedItem)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryAsRealmQueryable_RaisesNotifications()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var oldDogs = joe.DictOfDogs.AsRealmQueryable().Where(d => d!.Age >= 5);

        var changeSets = new List<ChangeSet>();
        var token = oldDogs.SubscribeForNotifications((sender, changes) =>
        {
            if (changes != null)
            {
                changeSets.Add(changes);
            }
        });

        for (var i = 0; i < 10; i++)
        {
            _realm.Write(() => joe.DictOfDogs.Add("dog" + i, new Dog { Age = i }));
            _realm.Refresh();

            if (i >= 5)
            {
                Assert.Equal(i - 4, changeSets.Count);

                var insertionSet = changeSets.Last();
                Assert.Equal(1, insertionSet.InsertedIndices.Length);
                Assert.Empty(insertionSet.DeletedIndices);
                Assert.Empty(insertionSet.ModifiedIndices);

                Assert.Equal(i, oldDogs.ElementAt(insertionSet.InsertedIndices[0])!.Age);
            }
        }

        _realm.Write(() =>
        {
            // Direct insertion
            joe.DictOfDogs["dog10"] = new Dog { Age = 99 };

            // Indirect insertion: making age fit the filter
            joe.DictOfDogs["dog3"]!.Age = 8;

            // Direct deletion
            joe.DictOfDogs.Remove("dog9");

            // Indirect deletion: making age no longer fit the filter
            joe.DictOfDogs["dog8"]!.Age = 3;

            // Modification
            joe.DictOfDogs["dog7"]!.Name = "foo";
        });
        _realm.Refresh();

        var changeSet = changeSets.Last();
        Assert.Equal(2, changeSet.InsertedIndices.Length);
        Assert.Equal(2, changeSet.DeletedIndices.Length);
        Assert.Equal(1, changeSet.ModifiedIndices.Length);
        Assert.Equal("foo", oldDogs.ElementAt(changeSet.NewModifiedIndices[0])!.Name);
    }

    [Fact]
    public void DictionaryAsRealmQueryable_WhenNotRealmDictionary_Throws()
    {
        var dict = new DictionariesObject().ObjectDictionary;

        Assert.Contains("dictionary must be an instance of RealmDictionary<IntPropertyObject>", Assert.Throws<ArgumentException>(() => dict.AsRealmQueryable()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryFilter_ReturnsCorrectElementAtResult()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var oldDogs = joe.DictOfDogs.Filter("Age >= 5").OrderBy(d => d!.Age);

        _realm.Write(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                joe.DictOfDogs.Add("dog" + i, new Dog { Age = i });
            }
        });

        for (var i = 0; i < 5; i++)
        {
            var dog = oldDogs.ElementAt(i)!;
            Assert.Equal(i + 5, dog.Age);
        }
    }

    [Fact]
    public void DictionaryFilter_PassesArgumentsCorrectly()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var fiDogs = joe.DictOfDogs.Filter("Name BEGINSWITH[c] $0", "Fi");

        _realm.Write(() =>
        {
            joe.DictOfDogs.Add("ck", new Dog { Name = "Rick" });
            joe.DictOfDogs.Add("do", new Dog { Name = "Fido" });
            joe.DictOfDogs.Add("er", new Dog { Name = "Fester" });
            joe.DictOfDogs.Add("fi", new Dog { Name = "Fifi" });
            joe.DictOfDogs.Add("go", new Dog { Name = "Bango" });
        });

        Assert.Equal(2, fiDogs.Count());
        AssertEx.Equivalent(new[] { "Fido", "Fifi" }, fiDogs.ToArray().Select(d => d!.Name));
    }

    [Fact]
    public void DictionaryFilter_CanSortResults()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var fiDogs = joe.DictOfDogs.Filter("Name BEGINSWITH[c] $0 SORT(Name desc)", "Fi");

        _realm.Write(() =>
        {
            joe.DictOfDogs.Add("ck", new Dog { Name = "Rick" });
            joe.DictOfDogs.Add("do", new Dog { Name = "Fido" });
            joe.DictOfDogs.Add("fi", new Dog { Name = "Fifi" });
            joe.DictOfDogs.Add("go", new Dog { Name = "Bango" });
        });

        Assert.Equal(2, fiDogs.Count());
        Assert.Equal("Fifi", fiDogs.ElementAt(0)!.Name);
        Assert.Equal("Fido", fiDogs.ElementAt(1)!.Name);
    }

    [Fact]
    public void DictionaryFilter_CanBeFilteredWithLinq()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var rDogs = joe.DictOfDogs.Filter("Name BEGINSWITH[c] $0 SORT(Name desc)", "R");

        _realm.Write(() =>
        {
            joe.DictOfDogs.Add("fi", new Dog { Name = "Fifi", Vaccinated = false, Age = 7 });
            joe.DictOfDogs.Add("ck", new Dog { Name = "Rick", Vaccinated = true, Age = 9 });
            joe.DictOfDogs.Add("rt", new Dog { Name = "Robert", Vaccinated = true, Age = 3 });
            joe.DictOfDogs.Add("xy", new Dog { Name = "Roxy", Vaccinated = false, Age = 12 });
            joe.DictOfDogs.Add("ry", new Dog { Name = "Rory", Vaccinated = true, Age = 5 });
            joe.DictOfDogs.Add("go", new Dog { Name = "Bango", Vaccinated = true, Age = 1 });
        });

        Assert.Equal(4, rDogs.Count());

        rDogs = rDogs.Where(d => d!.Vaccinated).OrderBy(d => d!.Age);

        Assert.Equal(3, rDogs.Count());
        Assert.Equal("Robert", rDogs.ElementAt(0)!.Name);
        Assert.Equal("Rory", rDogs.ElementAt(1)!.Name);
        Assert.Equal("Rick", rDogs.ElementAt(2)!.Name);
    }

    [Fact]
    public void DictionaryFilter_CanBeFilteredWithStringPredicate()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        var rDogs = joe.DictOfDogs.Filter("Name BEGINSWITH[c] $0 SORT(Name desc)", "R");

        _realm.Write(() =>
        {
            joe.DictOfDogs.Add("fi", new Dog { Name = "Fifi", Vaccinated = false, Age = 7 });
            joe.DictOfDogs.Add("ck", new Dog { Name = "Rick", Vaccinated = true, Age = 9 });
            joe.DictOfDogs.Add("rt", new Dog { Name = "Robert", Vaccinated = true, Age = 3 });
            joe.DictOfDogs.Add("xy", new Dog { Name = "Roxy", Vaccinated = false, Age = 12 });
            joe.DictOfDogs.Add("ry", new Dog { Name = "Rory", Vaccinated = true, Age = 5 });
            joe.DictOfDogs.Add("go", new Dog { Name = "Bango", Vaccinated = true, Age = 1 });
        });

        Assert.Equal(4, rDogs.Count());

        rDogs = rDogs.Filter("Vaccinated = true SORT(Age asc)");

        Assert.Equal(3, rDogs.Count());
        Assert.Equal("Robert", rDogs.ElementAt(0)!.Name);
        Assert.Equal("Rory", rDogs.ElementAt(1)!.Name);
        Assert.Equal("Rick", rDogs.ElementAt(2)!.Name);
    }

    [Fact]
    public void DictionaryFilter_WhenNotRealmList_Throws()
    {
        var dict = new Dictionary<string, Dog?>();

        Assert.Contains("dictionary must be an instance of RealmDictionary<Dog>", Assert.Throws<ArgumentException>(() => dict.Filter(string.Empty)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryFilter_InvalidPredicate_Throws()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        Assert.Contains("Invalid predicate", Assert.Throws<ArgumentException>(() => joe.DictOfDogs.Filter(string.Empty)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryFilter_NoArguments_Throws()
    {
        var joe = _realm.Write(() =>
        {
            return _realm.Add(new Owner { Name = "Joe" });
        });

        Assert.Contains("Request for argument at index 0 but no arguments are provided", Assert.Throws<ArgumentException>(() => joe.DictOfDogs.Filter("Name = $0")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DictionaryFilter_SupportsCollectionIndexes()
    {
        var joe = new Owner
        {
            Name = "Joe",
            DictOfDogs =
            {
                { "a", new Dog { Name = "Fluffy" } },
                { "b", new Dog { Name = "Plumpy" } },
            }
        };

        var mark = new Owner
        {
            Name = "Mark",
            DictOfDogs =
            {
                { "a", new Dog { Name = "Plumpy" } },
                { "b", new Dog { Name = "Cuddly" } },
                { "c", new Dog { Name = "Fluffy" } },
            }
        };

        var anton = new Owner
        {
            Name = "Anton",
        };

        _realm.Write(() =>
        {
            _realm.Add(joe);
            _realm.Add(mark);
            _realm.Add(anton);
        });

        var owners = _realm.All<Owner>();

        var query = owners.Filter("DictOfDogs[SIZE] = $0", 0);
        Assert.Equal(1, query.Count());
        Assert.Equal(anton.Name, query.Single().Name);

        query = owners.Filter("DictOfDogs[SIZE] = $0", 3);
        Assert.Equal(1, query.Count());
        Assert.Equal(mark.Name, query.Single().Name);

        query = owners.Filter("DictOfDogs[*].Name = $0", "Fluffy");
        Assert.Equal(2, query.Count());
        Assert.Equal(new[] { joe.Name, mark.Name }, query.ToArray().Select(p => p.Name).OrderBy(p => p));

        Assert.Contains("[FIRST] not expected", Assert.Throws<ArgumentException>(() => owners.Filter("DictOfDogs[FIRST].Name = $0", "Fluffy")).Message, StringComparison.Ordinal);

        Assert.Contains("[LAST] not expected", Assert.Throws<ArgumentException>(() => owners.Filter("DictOfDogs[LAST].Name = $0", "Fluffy")).Message, StringComparison.Ordinal);

        Assert.Contains("[2] not expected", Assert.Throws<ArgumentException>(() => owners.Filter("DictOfDogs[2].Name = $0", "Fluffy")).Message, StringComparison.Ordinal);
    }

    private static void RunUnmanagedTests<T>(Func<DictionariesObject, IDictionary<string, T>> accessor, TestCaseData<T> testData)
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var testObject = new DictionariesObject();
            var dictionary = accessor(testObject);

            testData.Seed(dictionary);

            await RunTestsCore(testData, dictionary);
        });
    }

    private void RunManagedTests<T>(Func<DictionariesObject, IDictionary<string, T>> accessor, TestCaseData<T> testData)
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var testObject = new DictionariesObject();
            var dictionary = accessor(testObject);

            testData.Seed(dictionary);

            _realm.Write(() =>
            {
                _realm.Add(testObject);
            });

            var managedDictionary = accessor(testObject);
            Assert.NotSame(managedDictionary, dictionary);

            await RunTestsCore(testData, managedDictionary);
            await testData.AssertThreadSafeReference(managedDictionary);

            testData.AssertNullKeys(managedDictionary);
        });
    }

    private void RunManagedNotificationsTests<T>(Func<DictionariesObject, IDictionary<string, T>> accessor, TestCaseData<T> testData)
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var testObject = new DictionariesObject();
            var dictionary = accessor(testObject);

            testData.Seed(dictionary);

            _realm.Write(() =>
            {
                _realm.Add(testObject);
            });

            var managedDictionary = accessor(testObject);
            Assert.NotSame(managedDictionary, dictionary);

            await testData.AssertNotifications_Realm(managedDictionary);
            await testData.AssertNotifications_CollectionChanged(managedDictionary);
            await testData.AssertKeyNotifications(managedDictionary);
        });
    }

    private static async Task RunTestsCore<T>(TestCaseData<T> testData, IDictionary<string, T> dictionary)
    {
        testData.AssertCount(dictionary);
        testData.AssertContainsKey(dictionary);
        testData.AssertKeys(dictionary);
        testData.AssertValues(dictionary);
        testData.AssertIterator(dictionary);
        testData.AssertTryGetValue(dictionary);
        testData.AssertAccessor(dictionary);
        testData.AssertSet(dictionary);
        testData.AssertAdd(dictionary);
        testData.AssertRemove(dictionary);
        await testData.AssertFreeze(dictionary);
    }

    private static TestCaseData<RealmInteger<T>> ToInteger<T>(TestCaseData<T> data)
        where T : struct, IComparable<T>, IFormattable, IConvertible, IEquatable<T>
    {
        return new TestCaseData<RealmInteger<T>>(data.SampleValue, data.InitialValues.ToIntegerTuple());
    }

    private static TestCaseData<RealmInteger<T>?> ToInteger<T>(TestCaseData<T?> data)
        where T : struct, IComparable<T>, IFormattable, IConvertible, IEquatable<T>
    {
        return new TestCaseData<RealmInteger<T>?>(data.SampleValue, data.InitialValues.ToIntegerTuple());
    }

    public class TestCaseData<T>
    {
        private readonly Func<T, T> _cloneFunc;
        private readonly Func<T, T, bool>? _equalityFunc;

        private T _sampleValue;

        public T SampleValue => _cloneFunc(_sampleValue);

        private (string Key, T Value)[] _initialValues;

        public (string Key, T Value)[] InitialValues => _initialValues.Select(kvp => (kvp.Key, _cloneFunc(kvp.Value))).ToArray();

        public TestCaseData(T sampleValue, params (string Key, T Value)[] initialValues)
            : this(x => x, null, sampleValue, initialValues)
        {
        }

        public TestCaseData(Func<T, T> cloneFunc, Func<T, T, bool>? equalityFunc, T sampleValue, params (string Key, T Value)[] initialValues)
        {
            _cloneFunc = cloneFunc;
            _equalityFunc = equalityFunc;

            _sampleValue = sampleValue;

            _initialValues = initialValues.ToArray();
        }

        public override string? ToString()
        {
            if (typeof(T) == typeof(byte[]))
            {
                return string.Join(", ", _initialValues.Select(kvp => $"{kvp.Key}-{TestHelpers.ByteArrayToTestDescription(kvp.Value)}"));
            }

            return string.Join(", ", _initialValues.Select(kvp => $"{kvp.Key}-{kvp.Value}"));
        }

        public void AssertCount(IDictionary<string, T> target)
        {
            var reference = GetReferenceDictionary();

            Assert.Equal(reference.Count, target.Count);
            AssertEquivalent(reference, target);
        }

        public void AssertContainsKey(IDictionary<string, T> target)
        {
            foreach (var (key, _) in InitialValues)
            {
                Assert.True(target.ContainsKey(key));
            }

            Assert.False(target.ContainsKey(Guid.NewGuid().ToString()));
        }

        public void AssertAccessor(IDictionary<string, T> target)
        {
            foreach (var (key, value) in InitialValues)
            {
                AssertEqual(value, target[key]);
            }

            T val;
            var missingKey = Guid.NewGuid().ToString();
            Assert.Throws<KeyNotFoundException>(() => val = target[missingKey]);
        }

        public void AssertKeys(IDictionary<string, T> target)
        {
            AssertEx.Equivalent(InitialValues.Select(x => x.Key), target.Keys);
        }

        public void AssertValues(IDictionary<string, T> target)
        {
            AssertEquivalent(InitialValues.Select(x => x.Value), target.Values);
        }

        public void AssertTryGetValue(IDictionary<string, T> target)
        {
            foreach (var (key, value) in InitialValues)
            {
                var hasKey = target.TryGetValue(key, out var storedValue);
                Assert.True(hasKey);
                AssertEqual(value, storedValue!);
            }
        }

        public void AssertAdd(IDictionary<string, T> target)
        {
            var expectedCount = target.Count;

            var key1 = Guid.NewGuid().ToString();
            var value1 = SampleValue;

            WriteIfNecessary(target, () =>
            {
                target.Add(key1, value1);
            });

            expectedCount++;

            Assert.Equal(expectedCount, target.Count);
            AssertEqual(value1, target[key1]);

            var key2 = Guid.NewGuid().ToString();
            var value2 = _cloneFunc(target.First().Value);
            WriteIfNecessary(target, () =>
            {
                target.Add(key2, value2);
            });

            expectedCount++;

            Assert.Equal(expectedCount, target.Count);
            AssertEqual(value2, target[key2]);

            Assert.Throws<ArgumentException>(() =>
            {
                WriteIfNecessary(target, () =>
                {
                    target.Add(key2, SampleValue);
                });
            });
        }

        public void AssertRemove(IDictionary<string, T> target)
        {
            Seed(target);

            var expectedCount = target.Count;

            if (target.Any())
            {
                if (TryGetDifferentValue(target, SampleValue, out var result))
                {
                    // Removing a KVP with existing key but the wrong value should return false
                    var didRemoveWrongValue = WriteIfNecessary(target, () =>
                    {
                        return target.Remove(new KeyValuePair<string, T>(result.Key, SampleValue));
                    });

                    Assert.False(didRemoveWrongValue);
                    Assert.True(target.ContainsKey(result.Key));
                    Assert.Equal(expectedCount, target.Count);
                }

                var kvp = target.Last();
                var didRemoveExisting = WriteIfNecessary(target, () =>
                {
                    return target.Remove(new KeyValuePair<string, T>(kvp.Key, kvp.Value));
                });

                expectedCount--;

                Assert.True(didRemoveExisting);
                Assert.False(target.ContainsKey(kvp.Key));
                Assert.Equal(expectedCount, target.Count);
            }

            if (target.Any())
            {
                var key = target.First().Key;
                var didRemoveExisting = WriteIfNecessary(target, () =>
                {
                    return target.Remove(key);
                });

                expectedCount--;

                Assert.True(didRemoveExisting);
                Assert.False(target.ContainsKey(key));
                Assert.Equal(expectedCount, target.Count);
            }

            var newKey = Guid.NewGuid().ToString();
            var didRemoveNonExisting = WriteIfNecessary(target, () =>
            {
                return target.Remove(newKey);
            });

            Assert.False(didRemoveNonExisting);
            Assert.False(target.ContainsKey(newKey));
            Assert.Equal(expectedCount, target.Count);

            didRemoveNonExisting = WriteIfNecessary(target, () =>
            {
                return target.Remove(new KeyValuePair<string, T>(newKey, SampleValue));
            });

            Assert.False(didRemoveNonExisting);
            Assert.False(target.ContainsKey(newKey));
            Assert.Equal(expectedCount, target.Count);
        }

        public void AssertSet(IDictionary<string, T> target)
        {
            var expectedCount = target.Count;

            if (target.Any())
            {
                var key = target.First().Key;
                WriteIfNecessary(target, () =>
                {
                    target[key] = SampleValue;
                });

                Assert.True(target.ContainsKey(key));
                AssertEqual(SampleValue, target[key]);
                Assert.Equal(expectedCount, target.Count);
            }

            var newKey = Guid.NewGuid().ToString();
            WriteIfNecessary(target, () =>
            {
                target[newKey] = SampleValue;
            });

            expectedCount++;

            Assert.True(target.ContainsKey(newKey));
            AssertEqual(SampleValue, target[newKey]);
            Assert.Equal(expectedCount, target.Count);
        }

        public void AssertIterator(IDictionary<string, T> target)
        {
            var referenceDict = GetReferenceDictionary();

            foreach (var kvp in target)
            {
                Assert.True(referenceDict.ContainsKey(kvp.Key));
                AssertEqual(kvp.Value, referenceDict[kvp.Key]);

                referenceDict.Remove(kvp.Key);
            }

            Assert.Empty(referenceDict);
        }

        public async Task AssertKeyNotifications(IDictionary<string, T> target)
        {
            Assert.IsType<RealmDictionary<T>>(target);

            Seed(target);

            target.AsRealmCollection().Realm.Refresh();

            var callbacks = new List<DictionaryChangeSet>();
            using var token = target.SubscribeForKeyNotifications((collection, changes) =>
            {
                if (changes != null)
                {
                    callbacks.Add(changes);
                }
            });

            var newKey = Guid.NewGuid().ToString();
            WriteIfNecessary(target, () =>
            {
                target.Add(newKey, SampleValue);
            });

            var changes = await EnsureRefreshed(callbacks, 1);

            Assert.Equal(0, changes.DeletedKeys.Length);
            Assert.Equal(1, changes.InsertedKeys.Length);
            Assert.Equal(0, changes.ModifiedKeys.Length);

            Assert.Equal(newKey, changes.InsertedKeys.Single());
            AssertEqual(SampleValue, target[changes.InsertedKeys.Single()]);

            if (!TryGetDifferentValue(target, SampleValue, out var result))
            {
                Assert.Fail("Couldn't find a unique value to replace - fix the test!");
            }

            var keyToUpdate = result.Key;
            WriteIfNecessary(target, () =>
            {
                target[keyToUpdate] = SampleValue;
            });

            changes = await EnsureRefreshed(callbacks, 2);

            Assert.Equal(0, changes.DeletedKeys.Length);
            Assert.Equal(0, changes.InsertedKeys.Length);
            Assert.Equal(1, changes.ModifiedKeys.Length);

            Assert.Equal(keyToUpdate, changes.ModifiedKeys.Single());
            AssertEqual(SampleValue, target[changes.ModifiedKeys.Single()]);

            var keyToDelete = result.Key;
            WriteIfNecessary(target, () =>
            {
                target.Remove(keyToDelete);
            });

            changes = await EnsureRefreshed(callbacks, 3);

            Assert.Equal(1, changes.DeletedKeys.Length);
            Assert.Equal(0, changes.InsertedKeys.Length);
            Assert.Equal(0, changes.ModifiedKeys.Length);

            Assert.Equal(keyToDelete, changes.DeletedKeys.Single());
            Assert.False(target.ContainsKey(keyToDelete));

            // Verify we stop receiving notifications after we dispose of the token
            token.Dispose();

            WriteIfNecessary(target, () =>
            {
                target.Add(Guid.NewGuid().ToString(), SampleValue);
            });

            target.AsRealmCollection().Realm.Refresh();

            Assert.Equal(3, callbacks.Count);
        }

        public async Task AssertNotifications_Realm(IDictionary<string, T> target)
        {
            Assert.IsType<RealmDictionary<T>>(target);

            Seed(target);
            target.AsRealmCollection().Realm.Refresh();

            var callbacks = new List<ChangeSet>();
            using var token = target.SubscribeForNotifications((collection, changes) =>
            {
                if (changes != null)
                {
                    callbacks.Add(changes);
                }
            });

            await AssertNotificationsCore(target, callbacks, changes =>
            {
                Assert.Equal(1, changes.InsertedIndices.Length);
                Assert.Empty(changes.ModifiedIndices);
                Assert.Empty(changes.NewModifiedIndices);
                Assert.Empty(changes.DeletedIndices);
                Assert.Empty(changes.Moves);

                return changes.InsertedIndices[0];
            }, changes =>
            {
                Assert.Empty(changes.InsertedIndices);
                Assert.Empty(changes.ModifiedIndices);
                Assert.Empty(changes.NewModifiedIndices);
                Assert.Equal(1, changes.DeletedIndices.Length);
                Assert.Empty(changes.Moves);

                return changes.DeletedIndices[0];
            }, changes =>
            {
                Assert.Equal(1, changes.ModifiedIndices.Length);
                Assert.Equal(1, changes.NewModifiedIndices.Length);
                Assert.Empty(changes.InsertedIndices);
                Assert.Empty(changes.DeletedIndices);
                Assert.Empty(changes.Moves);

                return (changes.ModifiedIndices[0], changes.NewModifiedIndices[0]);
            });
        }

        public async Task AssertNotifications_CollectionChanged(IDictionary<string, T> target)
        {
            Assert.IsType<RealmDictionary<T>>(target);

            Seed(target);

            target.AsRealmCollection().Realm.Refresh();

            var callbacks = new List<NotifyCollectionChangedEventArgs>();
            target.AsRealmCollection().CollectionChanged += HandleCollectionChanged;

            // CollectionChangedEventArgs don't communicate object modifications.
            await AssertNotificationsCore(target, callbacks, changes =>
            {
                Assert.Equal(NotifyCollectionChangedAction.Add, changes.Action);
                Assert.Equal(1, changes.NewItems!.Count);

                return changes.NewStartingIndex;
            }, changes =>
            {
                Assert.Equal(NotifyCollectionChangedAction.Remove, changes.Action);
                Assert.Equal(1, changes.OldItems!.Count);

                return changes.OldStartingIndex;
            }, assertModification: null);

            target.AsRealmCollection().CollectionChanged -= HandleCollectionChanged;

            void HandleCollectionChanged(object? sender, NotifyCollectionChangedEventArgs? e)
            {
                Assert.Equal(target, sender);

                callbacks.Add(e!);
            }
        }

        private async Task AssertNotificationsCore<TArgs>(
            IDictionary<string, T> target,
            List<TArgs> callbacks,
            Func<TArgs, int> assertInsertion,
            Func<TArgs, int> assertDeletion,
            Func<TArgs, (int OldIndex, int NewIndex)>? assertModification)
        {
            var newKey = Guid.NewGuid().ToString();
            WriteIfNecessary(target, () =>
            {
                target.Add(newKey, SampleValue);
            });

            var changes = await EnsureRefreshed(callbacks, 1);
            var insertedIndex = assertInsertion(changes);

            Assert.Equal(newKey, target.ElementAt(insertedIndex).Key);
            AssertEqual(SampleValue, target.ElementAt(insertedIndex).Value);

            Assert.Equal(newKey, target.AsRealmCollection()[insertedIndex].Key);
            AssertEqual(SampleValue, target.AsRealmCollection()[insertedIndex].Value);

            WriteIfNecessary(target, () =>
            {
                target.Remove(newKey);
            });

            changes = await EnsureRefreshed(callbacks, 2);

            var deletedIndex = assertDeletion(changes);
            Assert.Equal(insertedIndex, deletedIndex);

            if (assertModification == null)
            {
                // INotifyCollectionChanged doesn't communicate object modifications, so let's stop the test
                // if the caller didn't provide modification assertion callback.
                return;
            }

            if (!TryGetDifferentValue(target, SampleValue, out var result))
            {
                Assert.Fail("Couldn't find a unique value to replace - fix the test!");
            }

            var keyToUpdate = result.Key;
            WriteIfNecessary(target, () =>
            {
                target[keyToUpdate] = SampleValue;
            });

            changes = await EnsureRefreshed(callbacks, 3);

            var (oldIndex, newIndex) = assertModification(changes);

            Assert.Equal(result.Index, oldIndex);
            Assert.Equal(keyToUpdate, target.ElementAt(newIndex).Key);
            AssertEqual(SampleValue, target.ElementAt(newIndex).Value);

            Assert.Equal(keyToUpdate, target.AsRealmCollection()[newIndex].Key);
            AssertEqual(SampleValue, target.AsRealmCollection()[newIndex].Value);
        }

        public async Task AssertFreeze(IDictionary<string, T> target)
        {
            Seed(target);

            if (target is RealmDictionary<T>)
            {
                var frozenDict = target.Freeze();
                var referenceDict = GetReferenceDictionary();

                AssertEquivalent(referenceDict, frozenDict);
                Assert.IsType<RealmDictionary<T>>(frozenDict);

                var frozenCollection = frozenDict.AsRealmCollection();
                Assert.True(frozenCollection.IsValid);
                Assert.True(frozenCollection.IsFrozen);

                Assert.Throws<RealmFrozenException>(() =>
                {
                    WriteIfNecessary(frozenDict, () =>
                    {
                        frozenDict.Add(Guid.NewGuid().ToString(), SampleValue);
                    });
                });

                await Task.Run(() =>
                {
                    // Ensure the frozen collection can be passed between threads
                    AssertEquivalent(referenceDict, frozenDict);
                });

                var newKey = Guid.NewGuid().ToString();
                WriteIfNecessary(target, () =>
                {
                    target.Add(newKey, SampleValue);
                });

                Assert.False(frozenDict.ContainsKey(newKey));
                Assert.Equal(target.Count - 1, frozenDict.Count);

                WriteIfNecessary(target, () =>
                {
                    target.Remove(newKey);
                });

                frozenDict.AsRealmCollection().Realm.Dispose();
            }
            else
            {
                // We can't freeze unmanaged dictionaries.
                Assert.Throws<RealmException>(() => target.Freeze());
            }
        }

        public async Task AssertThreadSafeReference(IDictionary<string, T> target)
        {
            Assert.IsType<RealmDictionary<T>>(target);

            Seed(target);

            var tsr = ThreadSafeReference.Create(target);
            var originalThreadId = Environment.CurrentManagedThreadId;

            await Task.Run(() =>
            {
                Assert.NotEqual(originalThreadId, Environment.CurrentManagedThreadId);

                using var bgRealm = Realm.GetInstance(target.AsRealmCollection().Realm.Config);
                var bgDict = bgRealm.ResolveReference(tsr);

                AssertEquivalent(GetReferenceDictionary(), bgDict);
            });
        }

        public void AssertNullKeys(IDictionary<string, T> target)
        {
            Assert.IsType<RealmDictionary<T>>(target);

            Assert.Throws<KeyNotFoundException>(() => _ = target[null!]);
            Assert.Throws<ArgumentNullException>(() => target[null!] = SampleValue);
            Assert.Throws<ArgumentNullException>(() => target.Add(null!, SampleValue));
            Assert.Throws<ArgumentNullException>(() => target.Add(new KeyValuePair<string, T>(null!, SampleValue)));

            Assert.False(target.ContainsKey(null!));
            Assert.False(target.Remove(null!));
            Assert.False(target.Remove(new KeyValuePair<string, T>(null!, SampleValue)));

            var hasKey = target.TryGetValue(null!, out var foundValue);
            Assert.False(hasKey);
            Assert.Equal(default(T), foundValue);
        }

        public void Seed(IDictionary<string, T> target, IEnumerable<(string Key, T Value)>? values = null)
        {
            WriteIfNecessary(target, () =>
            {
                target.Clear();
                foreach (var (key, value) in values ?? InitialValues)
                {
                    target.Add(key, value);
                }
            });
        }

        private void AssertEqual(T expected, T actual)
        {
            if (_equalityFunc == null)
            {
                Assert.Equal(expected, actual);
            }
            else
            {
                Assert.True(_equalityFunc(actual, expected), $"Expected {expected} but was {actual}");
            }
        }

        private void AssertEquivalent(IDictionary<string, T> expected, IEnumerable<KeyValuePair<string, T>>? actual)
        {
            if (_equalityFunc == null)
            {
                AssertEx.Equivalent(expected, actual);
            }
            else
            {
                AssertEx.Equivalent(expected, actual, (first, second) => first.Key == second.Key && _equalityFunc(second.Value, first.Value));
            }
        }

        private void AssertEquivalent(IEnumerable<T> expected, IEnumerable<T>? actual)
        {
            if (_equalityFunc == null)
            {
                AssertEx.Equivalent(expected, actual);
            }
            else
            {
                AssertEx.Equivalent(expected, actual, (e, a) => _equalityFunc(a, e));
            }
        }

        private static void WriteIfNecessary(IDictionary<string, T> collection, Action writeAction)
        {
            Transaction? transaction = null;
            try
            {
                if (collection is RealmDictionary<T> realmDictionary)
                {
                    transaction = realmDictionary.Realm.BeginWrite();
                }

                writeAction();

                transaction?.Commit();
            }
            catch
            {
                transaction?.Rollback();
                throw;
            }
        }

        private static TResult WriteIfNecessary<TResult>(IDictionary<string, T> collection, Func<TResult> writeFunc)
        {
            Transaction? transaction = null;

            try
            {
                if (collection is RealmDictionary<T> realmDictionary)
                {
                    transaction = realmDictionary.Realm.BeginWrite();
                }

                var result = writeFunc();

                transaction?.Commit();

                return result;
            }
            catch
            {
                transaction?.Rollback();
                throw;
            }
        }

        private static bool AreValuesEqual(T first, T second)
        {
            if (Equals(first, second))
            {
                return true;
            }

            if (first is byte[] firstArr && second is byte[] secondArr)
            {
                return Enumerable.SequenceEqual(firstArr, secondArr);
            }

            return false;
        }

        private static bool TryGetDifferentValue(IDictionary<string, T> collection, T valueToCompare, out (int Index, string Key, T Value) result)
        {
            var index = 0;
            foreach (var kvp in collection)
            {
                if (!AreValuesEqual(kvp.Value, valueToCompare))
                {
                    result = (index, kvp.Key, kvp.Value);
                    return true;
                }

                index++;
            }

            result = default;
            return false;
        }

        private static async Task<TArgs> EnsureRefreshed<TArgs>(IList<TArgs> callbacks, int expectedCallbackCount)
        {
            await TestHelpers.WaitForConditionAsync(() => callbacks.Count == expectedCallbackCount);

            Assert.Equal(expectedCallbackCount, callbacks.Count);

            return callbacks[expectedCallbackCount - 1];
        }

        public IDictionary<string, T> GetReferenceDictionary() => InitialValues.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }
}
