////////////////////////////////////////////////////////////////////////////
//
// Copyright 2017 Realm Inc.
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

using System.Linq;
using Realms;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RealmIntegerQueryTests : RealmInstanceTest
{
    [Fact]
    public void RealmInteger_OfByte_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        byte dotnetZero = 0;
        RealmInteger<byte> realmZero = 0;
        byte dotnetOne = 1;
        RealmInteger<byte> realmOne = 1;

        var equality = _realm.All<CounterObject>().Where(o => o.ByteProperty == 0).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.ByteProperty == dotnetZero).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.ByteProperty == realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.ByteProperty != 0).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.ByteProperty != dotnetZero).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.ByteProperty != realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        var lessThan = _realm.All<CounterObject>().Where(o => o.ByteProperty < 1).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.ByteProperty < dotnetOne).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.ByteProperty < realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros }, lessThan);
        AssertEx.Equivalent(new[] { zeros }, dotnetLessThan);
        AssertEx.Equivalent(new[] { zeros }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.ByteProperty > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.ByteProperty > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.ByteProperty > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty >= 0).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty >= dotnetZero).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.ByteProperty >= realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfInt16_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        short dotnetZero = 0;
        RealmInteger<short> realmZero = 0;
        short dotnetOne = 1;
        RealmInteger<short> realmOne = 1;

        var equality = _realm.All<CounterObject>().Where(o => o.Int16Property == 0).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.Int16Property == dotnetZero).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.Int16Property == realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.Int16Property != 0).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.Int16Property != dotnetZero).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.Int16Property != realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        var lessThan = _realm.All<CounterObject>().Where(o => o.Int16Property < 1).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.Int16Property < dotnetOne).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.Int16Property < realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros }, lessThan);
        AssertEx.Equivalent(new[] { zeros }, dotnetLessThan);
        AssertEx.Equivalent(new[] { zeros }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.Int16Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.Int16Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.Int16Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property >= 0).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property >= dotnetZero).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int16Property >= realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfInt32_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        var dotnetZero = 0;
        RealmInteger<int> realmZero = 0;
        var dotnetOne = 1;
        RealmInteger<int> realmOne = 1;

        var equality = _realm.All<CounterObject>().Where(o => o.Int32Property == 0).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.Int32Property == dotnetZero).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.Int32Property == realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.Int32Property != 0).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.Int32Property != dotnetZero).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.Int32Property != realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        var lessThan = _realm.All<CounterObject>().Where(o => o.Int32Property < 1).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.Int32Property < dotnetOne).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.Int32Property < realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros }, lessThan);
        AssertEx.Equivalent(new[] { zeros }, dotnetLessThan);
        AssertEx.Equivalent(new[] { zeros }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.Int32Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.Int32Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.Int32Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property >= 0).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property >= dotnetZero).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int32Property >= realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfInt64_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        long dotnetZero = 0;
        RealmInteger<long> realmZero = 0;
        long dotnetOne = 1;
        RealmInteger<long> realmOne = 1;

        var equality = _realm.All<CounterObject>().Where(o => o.Int64Property == 0).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.Int64Property == dotnetZero).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.Int64Property == realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.Int64Property != 0).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.Int64Property != dotnetZero).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.Int64Property != realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        var lessThan = _realm.All<CounterObject>().Where(o => o.Int64Property < 1).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.Int64Property < dotnetOne).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.Int64Property < realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros }, lessThan);
        AssertEx.Equivalent(new[] { zeros }, dotnetLessThan);
        AssertEx.Equivalent(new[] { zeros }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.Int64Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.Int64Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.Int64Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property >= 0).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property >= dotnetZero).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.Int64Property >= realmZero).ToArray();

        AssertEx.Equivalent(new[] { zeros, ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { zeros, ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfNullableByte_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        byte? dotnetNull = null;
        RealmInteger<byte>? realmNull = null;
        byte? dotnetZero = 0;
        RealmInteger<byte>? realmZero = 0;
        byte? dotnetOne = 1;
        RealmInteger<byte>? realmOne = 1;
        byte? dotnetTwo = 2;
        RealmInteger<byte>? realmTwo = 2;

        var equality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty == null).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty == dotnetNull).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty == realmNull).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty != null).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty != dotnetNull).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.NullableByteProperty != realmNull).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        // In Realm Query language, null is not < 1
        var lessThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty < 2).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty < dotnetTwo).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty < realmTwo).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThan);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThan);
        AssertEx.Equivalent(new[] { ones }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableByteProperty > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty >= 1).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty >= dotnetOne).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableByteProperty >= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfNullableInt16_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        short? dotnetNull = null;
        RealmInteger<short>? realmNull = null;
        short? dotnetZero = 0;
        RealmInteger<short>? realmZero = 0;
        short? dotnetOne = 1;
        RealmInteger<short>? realmOne = 1;
        short? dotnetTwo = 2;
        RealmInteger<short>? realmTwo = 2;

        var equality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property == null).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property == dotnetNull).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property == realmNull).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property != null).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property != dotnetNull).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.NullableInt16Property != realmNull).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        // In Realm Query language, null is not < 1
        var lessThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property < 2).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property < dotnetTwo).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property < realmTwo).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThan);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThan);
        AssertEx.Equivalent(new[] { ones }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt16Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property >= 1).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property >= dotnetOne).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt16Property >= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfNullableInt32_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        int? dotnetNull = null;
        RealmInteger<int>? realmNull = null;
        int? dotnetZero = 0;
        RealmInteger<int>? realmZero = 0;
        int? dotnetOne = 1;
        RealmInteger<int>? realmOne = 1;
        int? dotnetTwo = 2;
        RealmInteger<int>? realmTwo = 2;

        var equality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property == null).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property == dotnetNull).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property == realmNull).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property != null).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property != dotnetNull).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.NullableInt32Property != realmNull).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        // In Realm Query language, null is not < 1
        var lessThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property < 2).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property < dotnetTwo).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property < realmTwo).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThan);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThan);
        AssertEx.Equivalent(new[] { ones }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt32Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property >= 1).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property >= dotnetOne).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt32Property >= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThanEqual);
    }

    [Fact]
    public void RealmInteger_OfNullableInt64_Tests()
    {
        AddCounterObjects(out var zeros, out var ones);

        long? dotnetNull = null;
        RealmInteger<long>? realmNull = null;
        long? dotnetZero = 0;
        RealmInteger<long>? realmZero = 0;
        long? dotnetOne = 1;
        RealmInteger<long>? realmOne = 1;
        long? dotnetTwo = 2;
        RealmInteger<long>? realmTwo = 2;

        var equality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property == null).ToArray();
        var dotnetEquality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property == dotnetNull).ToArray();
        var realmEquality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property == realmNull).ToArray();

        AssertEx.Equivalent(new[] { zeros }, equality);
        AssertEx.Equivalent(new[] { zeros }, dotnetEquality);
        AssertEx.Equivalent(new[] { zeros }, realmEquality);

        var inequality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property != null).ToArray();
        var dotnetInequality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property != dotnetNull).ToArray();
        var realmInequality = _realm.All<CounterObject>().Where(o => o.NullableInt64Property != realmNull).ToArray();

        AssertEx.Equivalent(new[] { ones }, inequality);
        AssertEx.Equivalent(new[] { ones }, dotnetInequality);
        AssertEx.Equivalent(new[] { ones }, realmInequality);

        // In Realm Query language, null is not < 1
        var lessThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property < 2).ToArray();
        var dotnetLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property < dotnetTwo).ToArray();
        var realmLessThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property < realmTwo).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThan);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThan);
        AssertEx.Equivalent(new[] { ones }, realmLessThan);

        var lessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property <= 1).ToArray();
        var dotnetLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property <= dotnetOne).ToArray();
        var realmLessThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property <= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, lessThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetLessThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmLessThanEqual);

        var greaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property > 0).ToArray();
        var dotnetGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property > dotnetZero).ToArray();
        var realmGreaterThan = _realm.All<CounterObject>().Where(o => o.NullableInt64Property > realmZero).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThan);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThan);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThan);

        var greaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property >= 1).ToArray();
        var dotnetGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property >= dotnetOne).ToArray();
        var realmGreaterThanEqual = _realm.All<CounterObject>().Where(o => o.NullableInt64Property >= realmOne).ToArray();

        AssertEx.Equivalent(new[] { ones }, greaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, dotnetGreaterThanEqual);
        AssertEx.Equivalent(new[] { ones }, realmGreaterThanEqual);
    }

    private void AddCounterObjects(out CounterObject zeros, out CounterObject ones)
    {
        var counter0 = new CounterObject
        {
            Id = 0
        };

        var counter1 = new CounterObject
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
        };

        _realm.Write(() =>
        {
            _realm.Add(counter0);
            _realm.Add(counter1);
        });

        zeros = counter0;
        ones = counter1;
    }
}
