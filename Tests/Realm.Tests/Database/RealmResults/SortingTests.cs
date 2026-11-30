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
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

internal partial class Cities : TestRealmObject
{
    public partial string? Name { get; set; }
}

[Preserve(AllMembers = true)]
public class SortingTests : PeopleTestsBase
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        MakeThreePeople();
        _realm.Write(() =>
        {
            // add an entry like John Doe but interesting
            _realm.Add(new Person
            {
                FullName = "John Jamez",
                IsInteresting = true,
                Email = "john@doe.com",
                Score = 100,
                Latitude = 40.7637286,
                Longitude = -73.9748113
            });
        });
    }

    [Fact]
    public void AllSortOneLevel()
    {
        var s0 = _realm.All<Person>().OrderBy(p => p.Score).ToList().Select(p => p.Score);
        Assert.Equal(new[] { -0.9907f, 42.42f, 100.0f, 100.0f }, s0);

        var s1 = _realm.All<Person>().OrderByDescending(p => p.Latitude).ToList().Select(p => p.Latitude);
        Assert.Equal(new[] { 51.508530, 40.7637286, 40.7637286, 37.7798657 }, s1);
    }

    [Fact]
    public void AllSortUpUp()
    {
        var sortAA = _realm.All<Person>()
            .OrderBy(p => p.FirstName)
            .ThenBy(p => p.Latitude).ToList();
        var sortAAname = sortAA.Select(p => p.FirstName);
        Assert.Equal(new[] { "John", "John", "John", "Peter" }, sortAAname);
        var sortAAlat = sortAA.Select(p => p.Latitude);
        Assert.Equal(new[] { 40.7637286, 40.7637286, 51.508530, 37.7798657 }, sortAAlat);
    }

    [Fact]
    public void AllSortDownUp()
    {
        var sortDA = _realm.All<Person>()
            .OrderByDescending(p => p.FirstName)
            .ThenBy(p => p.Latitude).ToList();
        var sortDAname = sortDA.Select(p => p.FirstName);
        Assert.Equal(new[] { "Peter", "John", "John", "John" }, sortDAname);
        var sortDAlat = sortDA.Select(p => p.Latitude);
        Assert.Equal(new[] { 37.7798657, 40.7637286, 40.7637286, 51.508530 }, sortDAlat);
    }

    [Fact]
    public void AllSortUpDown()
    {
        var sortAD = _realm.All<Person>()
            .OrderBy(p => p.FirstName)
            .ThenByDescending(p => p.Latitude).ToList();
        var sortADname = sortAD.Select(p => p.FirstName);
        Assert.Equal(new[] { "John", "John", "John", "Peter" }, sortADname);
        var sortADlat = sortAD.Select(p => p.Latitude);
        Assert.Equal(new[] { 51.508530, 40.7637286, 40.7637286, 37.7798657 }, sortADlat);
    }

    [Fact]
    public void AllSortDownDown()
    {
        var sortDD = _realm.All<Person>()
            .OrderByDescending(p => p.FirstName)
            .ThenByDescending(p => p.Latitude).ToList();
        var sortDDname = sortDD.Select(p => p.FirstName);
        Assert.Equal(new[] { "Peter", "John", "John", "John" }, sortDDname);
        var sortDDlat = sortDD.Select(p => p.Latitude);
        Assert.Equal(new[] { 37.7798657, 51.508530, 40.7637286, 40.7637286 }, sortDDlat);
    }

    [Fact]
    public void QuerySortOneLevelNumbers()
    {
        // use OrderByDescending because standard sample numbers happen to be created ascending
        var s0gen = _realm.All<Person>().Where(p => p.IsInteresting).OrderByDescending(p => p.Score).ToList();
        var s0 = s0gen.Select(p => p.Score);
        Assert.Equal(new[] { 100.0f, 42.42f, -0.9907f }, s0);

        var s1 = _realm.All<Person>().Where(p => p.IsInteresting).OrderBy(p => p.Latitude).ToList().Select(p => p.Latitude);
        Assert.Equal(new[] { 37.7798657, 40.7637286, 51.508530 }, s1);
    }

    [Fact]
    public void QuerySortOneLevelStrings()
    {
        var s0 = _realm.All<Person>().Where(p => p.IsInteresting).OrderBy(p => p.LastName).ToList().Select(p => p.LastName).ToList();
        Assert.Equal(new[] { "Jameson", "Jamez", "Smith" }, s0);
    }

    [Fact]
    public void QuerySortUpUp()
    {
        var sortAA = _realm.All<Person>().Where(p => p.IsInteresting)
            .OrderBy(p => p.FirstName)
            .ThenBy(p => p.Latitude).ToList();
        var sortAAname = sortAA.Select(p => p.FirstName);
        Assert.Equal(new[] { "John", "John", "Peter" }, sortAAname);
        var sortAAlat = sortAA.Select(p => p.Latitude);
        Assert.Equal(new[] { 40.7637286, 51.508530, 37.7798657 }, sortAAlat);
    }

    [Fact]
    public void QuerySortDownUp()
    {
        var sortDA = _realm.All<Person>().Where(p => p.IsInteresting)
            .OrderByDescending(p => p.FirstName)
            .ThenBy(p => p.Latitude).ToList();
        var sortDAname = sortDA.Select(p => p.FirstName);
        Assert.Equal(new[] { "Peter", "John", "John" }, sortDAname);
        var sortDAlat = sortDA.Select(p => p.Latitude);
        Assert.Equal(new[] { 37.7798657, 40.7637286, 51.508530 }, sortDAlat);
    }

    [Fact]
    public void QuerySortUpDown()
    {
        var sortAD = _realm.All<Person>().Where(p => p.IsInteresting)
            .OrderBy(p => p.FirstName)
            .ThenByDescending(p => p.Latitude).ToList();
        var sortADname = sortAD.Select(p => p.FirstName);
        Assert.Equal(new[] { "John", "John", "Peter" }, sortADname);
        var sortADlat = sortAD.Select(p => p.Latitude);
        Assert.Equal(new[] { 51.508530, 40.7637286, 37.7798657 }, sortADlat);
    }

    [Fact]
    public void QuerySortDownDown()
    {
        var sortDD = _realm.All<Person>().Where(p => p.IsInteresting)
            .OrderByDescending(p => p.FirstName)
            .ThenByDescending(p => p.Latitude).ToList();
        var sortDDname = sortDD.Select(p => p.FirstName);
        Assert.Equal(new[] { "Peter", "John", "John" }, sortDDname);
        var sortDDlat = sortDD.Select(p => p.Latitude);
        Assert.Equal(new[] { 37.7798657, 51.508530, 40.7637286 }, sortDDlat);
    }

    [Fact]
    public void OrderBy_OverAComplexExpression_Throws()
    {
        Assert.Throws<NotSupportedException>(() => _realm.All<Person>().OrderBy(p => p.Latitude > 100).ToList());
    }

    [Fact]
    public void OrderBy_WhenCalledConsequently_ReplacesOrdering()
    {
        var queryOrder = _realm.All<Person>()
            .Where(p => p.IsInteresting)
            .OrderBy(p => p.FirstName)
            .OrderBy(p => p.Latitude).ToArray();

        var queryOrderDesc = _realm.All<Person>()
            .Where(p => p.IsInteresting)
            .OrderByDescending(p => p.FirstName)
            .OrderBy(p => p.Latitude).ToArray();

        // This is executed by LINQ-to-objects so should be the source of truth.
        var expectedOrder = _realm.All<Person>()
            .ToArray()
            .Where(p => p.IsInteresting)
            .OrderBy(p => p.FirstName)
            .OrderBy(p => p.Latitude)
            .ToArray();

        for (var i = 0; i < expectedOrder.Length; i++)
        {
            Assert.Equal(expectedOrder[i], queryOrder[i]);
            Assert.Equal(expectedOrder[i], queryOrderDesc[i]);
        }
    }

    [Fact]
    public void All_OrderBy_OverLinks()
    {
        MakeThreeLinkingObjects("B", 3, 10000, "A", 1, 5000, "C", 2, 1000);

        var level1 = _realm.All<Level1>()
                           .OrderBy(l => l.StringValue)
                           .ToArray();

        Assert.Equal(new[] { "A", "B", "C" }, level1.Select(l => l.StringValue));

        var level2 = _realm.All<Level1>()
                           .OrderBy(l => l.Level2!.IntValue)
                           .ToArray();

        Assert.Equal(new[] { "A", "C", "B" }, level2.Select(l => l.StringValue));
        Assert.Equal(new[] { 1, 2, 3 }, level2.Select(l => l.Level2!.IntValue));

        var level3 = _realm.All<Level1>()
                           .OrderBy(l => l.Level2!.Level3!.DateValue)
                           .ToArray();

        Assert.Equal(new[] { "C", "A", "B" }, level3.Select(l => l.StringValue));
        Assert.Equal(new[] { 2, 1, 3 }, level3.Select(l => l.Level2!.IntValue));
        Assert.Equal(new[] { Date(1000), Date(5000), Date(10000) }, level3.Select(l => l.Level2!.Level3!.DateValue));
    }

    [Fact]
    public void All_OrderByDescending_OverLinks()
    {
        MakeThreeLinkingObjects("B", 3, 10000, "A", 1, 5000, "C", 2, 1000);

        var level1 = _realm.All<Level1>()
                           .OrderByDescending(l => l.StringValue)
                           .ToArray();

        Assert.Equal(new[] { "C", "B", "A" }, level1.Select(l => l.StringValue));

        var level2 = _realm.All<Level1>()
                           .OrderByDescending(l => l.Level2!.IntValue)
                           .ToArray();

        Assert.Equal(new[] { "B", "C", "A" }, level2.Select(l => l.StringValue));
        Assert.Equal(new[] { 3, 2, 1 }, level2.Select(l => l.Level2!.IntValue));

        var level3 = _realm.All<Level1>()
                           .OrderByDescending(l => l.Level2!.Level3!.DateValue)
                           .ToArray();

        Assert.Equal(new[] { "B", "A", "C" }, level3.Select(l => l.StringValue));
        Assert.Equal(new[] { 3, 1, 2 }, level3.Select(l => l.Level2!.IntValue));
        Assert.Equal(new[] { Date(10000), Date(5000), Date(1000) }, level3.Select(l => l.Level2!.Level3!.DateValue));
    }

    [Fact]
    public void All_OrderByThenByDescending_OverLinks()
    {
        MakeThreeLinkingObjects("A", 2, 10000, "B", 2, 5000, "C", 1, 10000);

        var items = _realm.All<Level1>()
                          .OrderBy(o => o.Level2!.IntValue)
                          .ThenByDescending(o => o.Level2!.Level3!.DateValue)
                          .ToArray();

        Assert.Equal(new[] { "C", "A", "B" }, items.Select(l => l.StringValue));
    }

    [Fact]
    public void All_OrderByDescendingThenBy_OverLinks()
    {
        MakeThreeLinkingObjects("A", 2, 10000, "B", 2, 5000, "C", 1, 10000);

        var items = _realm.All<Level1>()
                          .OrderByDescending(o => o.Level2!.IntValue)
                          .ThenBy(o => o.Level2!.Level3!.DateValue)
                          .ToArray();

        Assert.Equal(new[] { "B", "A", "C" }, items.Select(l => l.StringValue));
    }

    [Fact]
    public void FirstIsDifferentSorted()
    {
        var highestScore = _realm.All<Person>().OrderByDescending(p => p.Score).First();
        Assert.Equal("john@doe.com", highestScore.Email);

        var sortedFirstInteresting = _realm.All<Person>().OrderByDescending(p => p.FirstName).First(p => p.IsInteresting);
        Assert.Equal("peter@jameson.net", sortedFirstInteresting.Email);

        var sortedFirst = _realm.All<Person>()
            .Where(p => p.FirstName == "John")
            .OrderBy(p => p.Latitude)
            .First();
        Assert.Equal("john@doe.com", sortedFirst.Email);
    }

    [Fact]
    public void LastIsDifferentSorted()
    {
        var lowestScore = _realm.All<Person>().OrderByDescending(p => p.Score).Last();
        Assert.Equal("john@smith.com", lowestScore.Email);

        var sortedLastInteresting = _realm.All<Person>().OrderByDescending(p => p.LastName).Last(p => p.IsInteresting);
        Assert.Equal("peter@jameson.net", sortedLastInteresting.Email);

        var sortedLast = _realm.All<Person>()
                               .Where(p => p.FirstName == "John")
                               .OrderBy(p => p.Salary)
                               .Last();
        Assert.Equal("john@doe.com", sortedLast.Email);
    }

    [Fact]
    public void ElementAtSorted()
    {
        var lowestScore = _realm.All<Person>().OrderByDescending(p => p.Score).ElementAt(3);
        Assert.Equal("john@smith.com", lowestScore.Email);

        var sortedFirstInteresting = _realm.All<Person>().OrderByDescending(p => p.FirstName).Where(p => p.IsInteresting).ElementAt(0);
        Assert.Equal("peter@jameson.net", sortedFirstInteresting.Email);
    }

    [Fact]
    public void SortsByAcceptedOrder()
    {
        _realm.Write(() =>
        {
            foreach (var city in new[] { "Santo Domingo", "Åby", "Sydney", "São Paulo", "Shanghai", "A-Place", "A Place" })
            {
                _realm.Add(new Cities { Name = city });
            }
        });
        var sortedCities = _realm.All<Cities>().OrderBy(c => c.Name).ToList().Select(c => c.Name);
        Assert.Equal(new[] { "A Place", "A-Place", "Santo Domingo", "Shanghai", "Sydney", "São Paulo", "Åby" }, sortedCities);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SortsByDecimal(bool ascending)
    {
        var data = new[] { 1.23M, 9.123M, 5.323423M, -123.324M, 9.123M, decimal.MinValue, decimal.Zero, decimal.MaxValue };
        _realm.Write(() =>
        {
            foreach (var value in data)
            {
                _realm.Add(new DecimalsObject { DecimalValue = value });
            }
        });

        if (ascending)
        {
            var sortedDecimals = _realm.All<DecimalsObject>().OrderBy(d => d.DecimalValue).ToArray().Select(d => d.DecimalValue);
            Assert.Equal(data.OrderBy(d => d), sortedDecimals);
        }
        else
        {
            var sortedDecimals = _realm.All<DecimalsObject>().OrderByDescending(d => d.DecimalValue).ToArray().Select(d => d.DecimalValue);
            Assert.Equal(data.OrderByDescending(d => d), sortedDecimals);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SortsByDecimal128(bool ascending)
    {
        var data = new Decimal128[] { 1.23M, 1, 94, 9.123M, 5.323423M, Decimal128.MinValue, Decimal128.MaxValue, Decimal128.Zero, -123.324M, 9.123M, decimal.MinValue, decimal.Zero, decimal.MaxValue };
        _realm.Write(() =>
        {
            foreach (var value in data)
            {
                _realm.Add(new DecimalsObject { Decimal128Value = value });
            }
        });

        if (ascending)
        {
            var sortedDecimals = _realm.All<DecimalsObject>().OrderBy(d => d.Decimal128Value).ToArray().Select(d => d.Decimal128Value);
            Assert.Equal(data.OrderBy(d => d), sortedDecimals);
        }
        else
        {
            var sortedDecimals = _realm.All<DecimalsObject>().OrderByDescending(d => d.Decimal128Value).ToArray().Select(d => d.Decimal128Value);
            Assert.Equal(data.OrderByDescending(d => d), sortedDecimals);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SortsByObjectId(bool ascending)
    {
        var data = Enumerable.Range(0, 10).Select(_ => ObjectId.GenerateNewId()).ToArray();
        _realm.Write(() =>
        {
            foreach (var value in data)
            {
                _realm.Add(new AllTypesObject { ObjectIdProperty = value, RequiredStringProperty = string.Empty });
            }
        });

        if (ascending)
        {
            var sortedDecimals = _realm.All<AllTypesObject>().OrderBy(d => d.ObjectIdProperty).ToArray().Select(d => d.ObjectIdProperty);
            Assert.Equal(data.OrderBy(d => d), sortedDecimals);
        }
        else
        {
            var sortedDecimals = _realm.All<AllTypesObject>().OrderByDescending(d => d.ObjectIdProperty).ToArray().Select(d => d.ObjectIdProperty);
            Assert.Equal(data.OrderByDescending(d => d), sortedDecimals);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SortsByNullableObjectId(bool ascending)
    {
        var data = Enumerable.Range(0, 10).Select(_ => (ObjectId?)ObjectId.GenerateNewId()).ToArray();
        data[5] = null;
        data[3] = null;

        _realm.Write(() =>
        {
            foreach (var value in data)
            {
                _realm.Add(new AllTypesObject { NullableObjectIdProperty = value, RequiredStringProperty = string.Empty });
            }
        });

        if (ascending)
        {
            var sortedDecimals = _realm.All<AllTypesObject>().OrderBy(d => d.NullableObjectIdProperty).ToArray().Select(d => d.NullableObjectIdProperty);
            Assert.Equal(data.OrderBy(d => d), sortedDecimals);
        }
        else
        {
            var sortedDecimals = _realm.All<AllTypesObject>().OrderByDescending(d => d.NullableObjectIdProperty).ToArray().Select(d => d.NullableObjectIdProperty);
            Assert.Equal(data.OrderByDescending(d => d), sortedDecimals);
        }
    }

    private void MakeThreeLinkingObjects(
        string string1, int int1, long date1,
        string string2, int int2, long date2,
        string string3, int int3, long date3)
    {
        _realm.Write(() =>
        {
            _realm.Add(new Level1
            {
                StringValue = string1,
                Level2 = new Level2
                {
                    IntValue = int1,
                    Level3 = new Level3
                    {
                        DateValue = Date(date1)
                    }
                }
            });

            _realm.Add(new Level1
            {
                StringValue = string2,
                Level2 = new Level2
                {
                    IntValue = int2,
                    Level3 = new Level3
                    {
                        DateValue = Date(date2)
                    }
                }
            });

            _realm.Add(new Level1
            {
                StringValue = string3,
                Level2 = new Level2
                {
                    IntValue = int3,
                    Level3 = new Level3
                    {
                        DateValue = Date(date3)
                    }
                }
            });
        });
    }

    private static DateTimeOffset Date(long ticks)
    {
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}

public partial class Level1 : TestRealmObject
{
    public partial string? StringValue { get; set; }

    public partial Level2? Level2 { get; set; }
}

public partial class Level2 : TestRealmObject
{
    public partial int IntValue { get; set; }

    public partial Level3? Level3 { get; set; }
}

public partial class Level3 : TestRealmObject
{
    public partial DateTimeOffset DateValue { get; set; }
}
