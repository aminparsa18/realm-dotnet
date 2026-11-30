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
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class LINQvariableTests : PeopleTestsBase
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        MakeThreePeople();
    }

    [Theory]
    [InlineData("Peter", 1)]
    [InlineData("Zach", 0)]
    [InlineData("John", 2)]
    public void FirstNamesEqual(string matchName, int expectFound)
    {
        var c0 = _realm.All<Person>().Count(p => p.FirstName == matchName);
        Assert.Equal(expectFound, c0);

        var c1 = _realm.All<Person>().Count(p => p.FirstName!.StartsWith(matchName));
        Assert.Equal(expectFound, c1);

        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains(matchName));
        Assert.Equal(expectFound, c2);

        var c3 = _realm.All<Person>().Count(p => p.FirstName!.EndsWith(matchName));
        Assert.Equal(expectFound, c3);
    }

    [Theory]
    [InlineData("P", 1)]
    [InlineData("Z", 0)]
    [InlineData("J", 2)]
    public void SingleLetterStartSearch(string matchName, int expectFound)
    {
        var c1 = _realm.All<Person>().Count(p => p.FirstName!.StartsWith(matchName));
        Assert.Equal(expectFound, c1);

        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains(matchName));
        Assert.Equal(expectFound, c2);
    }

    [Theory]
    [InlineData("r", 1)]
    [InlineData("z", 0)]
    [InlineData("n", 2)]
    public void SingleLetterEndSearch(string matchName, int expectFound)
    {
        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains(matchName));
        Assert.Equal(expectFound, c2);

        var c3 = _realm.All<Person>().Count(p => p.FirstName!.EndsWith(matchName));
        Assert.Equal(expectFound, c3);
    }

    [Theory]
    [InlineData(0.0f, 200.0f, 2)]
    [InlineData(0.0f, 90.0f, 1)]
    [InlineData(0.0f, 30.0f, 0)]
    [InlineData(-1.0f, 0.0f, 1)]
    public void ScoreWithinRange(float minScore, float maxScore, int expectFound)
    {
        var c0 = _realm.All<Person>().Count(p => p.Score > minScore && p.Score <= maxScore);
        Assert.Equal(expectFound, c0);
    }

    [Theory]
    [TestCaseSource(nameof(DecimalTestData))]
    public void DecimalTests(decimal value, int expectGreater, int expectGreaterEqual, int expectLess, int expectLessEqual)
    {
        SeedDecimalData();

        var greater = _realm.All<DecimalsObject>().Count(d => d.DecimalValue > value);
        Assert.Equal(expectGreater, greater);

        var greaterEqual = _realm.All<DecimalsObject>().Count(d => d.DecimalValue >= value);
        Assert.Equal(expectGreaterEqual, greaterEqual);

        var less = _realm.All<DecimalsObject>().Count(d => d.DecimalValue < value);
        Assert.Equal(expectLess, less);

        var lessEqual = _realm.All<DecimalsObject>().Count(d => d.DecimalValue <= value);
        Assert.Equal(expectLessEqual, lessEqual);
    }

    [Theory]
    [TestCaseSource(nameof(Decimal128TestData))]
    public void Decimal128Tests(decimal value, int expectGreater, int expectGreaterEqual, int expectLess, int expectLessEqual)
    {
        SeedDecimal128Data();

        var greater = _realm.All<DecimalsObject>().Count(d => d.Decimal128Value > value);
        Assert.Equal(expectGreater, greater);

        var greaterEqual = _realm.All<DecimalsObject>().Count(d => d.Decimal128Value >= value);
        Assert.Equal(expectGreaterEqual, greaterEqual);

        var less = _realm.All<DecimalsObject>().Count(d => d.Decimal128Value < value);
        Assert.Equal(expectLess, less);

        var lessEqual = _realm.All<DecimalsObject>().Count(d => d.Decimal128Value <= value);
        Assert.Equal(expectLessEqual, lessEqual);
    }

    [Fact]
    public void ObjectId_Equals()
    {
        var id = ObjectId.GenerateNewId();
        _realm.Write(() =>
        {
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, ObjectIdProperty = id });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, ObjectIdProperty = ObjectId.GenerateNewId() });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, ObjectIdProperty = ObjectId.GenerateNewId() });
        });

        var matches = _realm.All<AllTypesObject>().Where(o => o.ObjectIdProperty == id);
        Assert.Equal(1, matches.Count());
        Assert.Equal(id, matches.Single().ObjectIdProperty);

        var nonMatches = _realm.All<AllTypesObject>().Where(o => o.ObjectIdProperty != id);
        Assert.Equal(2, nonMatches.Count());
        Assert.NotEqual(id, nonMatches.ElementAt(0).ObjectIdProperty);
        Assert.NotEqual(id, nonMatches.ElementAt(1).ObjectIdProperty);
    }

    [Fact]
    public void NullableObjectId_Equals()
    {
        var id = ObjectId.GenerateNewId();
        _realm.Write(() =>
        {
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableObjectIdProperty = id });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableObjectIdProperty = ObjectId.GenerateNewId() });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableObjectIdProperty = null });
        });

        var idMatches = _realm.All<AllTypesObject>().Where(o => o.NullableObjectIdProperty == id);
        Assert.Equal(1, idMatches.Count());
        Assert.Equal(id, idMatches.Single().NullableObjectIdProperty);

        var idNonMatches = _realm.All<AllTypesObject>().Where(o => o.NullableObjectIdProperty != id);
        Assert.Equal(2, idNonMatches.Count());
        Assert.NotEqual(id, idNonMatches.ElementAt(0).NullableObjectIdProperty);
        Assert.NotEqual(id, idNonMatches.ElementAt(1).NullableObjectIdProperty);

        var nullMatches = _realm.All<AllTypesObject>().Where(o => o.NullableObjectIdProperty == null);
        Assert.Equal(1, nullMatches.Count());
        Assert.Null(nullMatches.Single().NullableObjectIdProperty);

        var nullNonMatches = _realm.All<AllTypesObject>().Where(o => o.NullableObjectIdProperty != null);
        Assert.Equal(2, nullNonMatches.Count());
        Assert.NotNull(nullNonMatches.ElementAt(0).NullableObjectIdProperty);
        Assert.NotNull(nullNonMatches.ElementAt(1).NullableObjectIdProperty);
    }

    [Fact]
    public void Guid_Equals()
    {
        var id = Guid.NewGuid();
        _realm.Write(() =>
        {
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, GuidProperty = id });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, GuidProperty = Guid.NewGuid() });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, GuidProperty = Guid.NewGuid() });
        });

        var matches = _realm.All<AllTypesObject>().Where(o => o.GuidProperty == id);
        Assert.Equal(1, matches.Count());
        Assert.Equal(id, matches.Single().GuidProperty);

        var nonMatches = _realm.All<AllTypesObject>().Where(o => o.GuidProperty != id);
        Assert.Equal(2, nonMatches.Count());
        Assert.NotEqual(id, nonMatches.ElementAt(0).GuidProperty);
        Assert.NotEqual(id, nonMatches.ElementAt(1).GuidProperty);
    }

    [Fact]
    public void NullableGuid_Equals()
    {
        var id = Guid.NewGuid();
        _realm.Write(() =>
        {
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableGuidProperty = id });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableGuidProperty = Guid.NewGuid() });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableGuidProperty = null });
        });

        var idMatches = _realm.All<AllTypesObject>().Where(o => o.NullableGuidProperty == id);
        Assert.Equal(1, idMatches.Count());
        Assert.Equal(id, idMatches.Single().NullableGuidProperty);

        var idNonMatches = _realm.All<AllTypesObject>().Where(o => o.NullableGuidProperty != id);
        Assert.Equal(2, idNonMatches.Count());
        Assert.NotEqual(id, idNonMatches.ElementAt(0).NullableGuidProperty);
        Assert.NotEqual(id, idNonMatches.ElementAt(1).NullableGuidProperty);

        var nullMatches = _realm.All<AllTypesObject>().Where(o => o.NullableGuidProperty == null);
        Assert.Equal(1, nullMatches.Count());
        Assert.Null(nullMatches.Single().NullableGuidProperty);

        var nullNonMatches = _realm.All<AllTypesObject>().Where(o => o.NullableGuidProperty != null);
        Assert.Equal(2, nullNonMatches.Count());
        Assert.NotNull(nullNonMatches.ElementAt(0).NullableGuidProperty);
        Assert.NotNull(nullNonMatches.ElementAt(1).NullableGuidProperty);
    }

    // The following test cases exercise both Convert and Member RHS expressions
    [Theory]
    [InlineData("Peter", 1)]
    [InlineData("Zach", 0)]
    [InlineData("John", 2)]
    public void FirstNamesEqual_TestCaseData(string matchName, int expectFound)
    {
        object?[] data = { matchName, expectFound };

        var c0 = _realm.All<Person>().Count(p => p.FirstName == (string)data[0]!);
        Assert.Equal((int)data[1]!, c0);

        var c1 = _realm.All<Person>().Count(p => p.FirstName!.StartsWith((string)data[0]!));
        Assert.Equal((int)data[1]!, c1);

        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains((string)data[0]!));
        Assert.Equal((int)data[1]!, c2);

        var c3 = _realm.All<Person>().Count(p => p.FirstName!.EndsWith((string)data[0]!));
        Assert.Equal((int)data[1]!, c3);
    }

    [Theory]
    [InlineData("P", 1)]
    [InlineData("Z", 0)]
    [InlineData("J", 2)]
    public void SingleLetterStartSearch_TestCaseData(string matchName, int expectFound)
    {
        object?[] data = { matchName, expectFound };

        var c1 = _realm.All<Person>().Count(p => p.FirstName!.StartsWith((string)data[0]!));
        Assert.Equal((int)data[1]!, c1);

        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains((string)data[0]!));
        Assert.Equal((int)data[1]!, c2);
    }

    [Theory]
    [InlineData("r", 1)]
    [InlineData("z", 0)]
    [InlineData("n", 2)]
    public void SingleLetterEndSearch_TestCaseData(string matchName, int expectFound)
    {
        object?[] data = { matchName, expectFound };

        var c2 = _realm.All<Person>().Count(p => p.FirstName!.Contains((string)data[0]!));
        Assert.Equal((int)data[1]!, c2);

        var c3 = _realm.All<Person>().Count(p => p.FirstName!.EndsWith((string)data[0]!));
        Assert.Equal((int)data[1]!, c3);
    }

    [Theory]
    [InlineData(0.0f, 200.0f, 2)]
    [InlineData(0.0f, 90.0f, 1)]
    [InlineData(0.0f, 30.0f, 0)]
    [InlineData(-1.0f, 0.0f, 1)]
    public void ScoreWithinRange_TestCaseData(float minScore, float maxScore, int expectFound)
    {
        object?[] data = { minScore, maxScore, expectFound };

        var c0 = _realm.All<Person>().Count(p => p.Score > (float)data[0]! && p.Score <= (float)data[1]!);
        Assert.Equal((int)data[2]!, c0);
    }

    public static object[] DecimalTestData =
    {
        new object[] { decimal.MinValue, 4, 5, 0, 1 },
        new object[] { 3.5438693468936346437634743733M, 3, 3, 2, 2 },
        new object[] { 3.5438693468936346437634743734M, 2, 3, 2, 3 },
        new object[] { 3.5438693468936346437634743735M, 2, 2, 3, 3 },
        new object[] { decimal.MaxValue, 0, 1, 4, 5 },
    };

    public static object[] Decimal128TestData =
    {
        new object[] { decimal.MinValue, 6, 7, 0, 1 },
        new object[] { System.Convert.ToDecimal(decimal.MinValue), 5, 6, 1, 2 },
        new object[] { System.Convert.ToDecimal(3.5438693468936346437634743733M), 4, 4, 3, 3 },
        new object[] { System.Convert.ToDecimal(3.5438693468936346437634743734M), 3, 4, 3, 4 },
        new object[] { System.Convert.ToDecimal(3.5438693468936346437634743735M), 3, 3, 4, 4 },
        new object[] { System.Convert.ToDecimal(decimal.MaxValue), 1, 2, 5, 6 },
        new object[] { decimal.MaxValue, 0, 1, 6, 7 },
    };

    private void SeedDecimalData()
    {
        var decimalSeedData = new decimal[] { decimal.MinValue, 0, 3.5438693468936346437634743734M, 45, decimal.MaxValue };

        _realm.Write(() =>
        {
            foreach (var d in decimalSeedData)
            {
                _realm.Add(new DecimalsObject { DecimalValue = d });
            }
        });
    }

    private void SeedDecimal128Data()
    {
        var decimal128SeedData = new decimal[] { decimal.MinValue, decimal.MinValue, 0, 3.5438693468936346437634743734M, 45, decimal.MaxValue, decimal.MaxValue };

        _realm.Write(() =>
        {
            foreach (var d in decimal128SeedData)
            {
                _realm.Add(new DecimalsObject { Decimal128Value = d });
            }
        });
    }
}
