////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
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

/// <summary>
/// Take, DistinctBy, Distinct and Reverse. Expectations are computed with LINQ to Objects over the same rows.
/// </summary>
[Preserve(AllMembers = true)]
public class LimitDistinctReverseTests : RealmInstanceTest
{
    private static readonly (string Name, int Age)[] Data =
    {
        ("Rex", 1), ("Fido", 5), ("Spot", 9), ("Rover", 5), ("Max", 1), ("Bella", 9), ("Zed", 3),
    };

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            foreach (var (name, age) in Data)
            {
                _realm.Add(new Dog { Name = name, Age = age });
            }

            var bella = _realm.All<Dog>().Single(d => d.Name == "Bella");
            var rex = _realm.All<Dog>().Single(d => d.Name == "Rex");
            _realm.Add(new Owner { Name = "Alice" }).ListOfDogs.Add(rex);
            _realm.Add(new Owner { Name = "Bob" }).ListOfDogs.Add(bella);
            _realm.Add(new Owner { Name = "Carl" });
        });
    }

    private static string[] Names(IQueryable<Dog> dogs) => dogs.ToArray().Select(d => d.Name!).ToArray();

    private static (string Name, int Age)[] Sorted(Func<(string Name, int Age), bool>? where = null) =>
        Data.Where(where ?? (_ => true)).OrderBy(d => d.Age).ThenBy(d => d.Name, StringComparer.Ordinal).ToArray();

    [Fact]
    public void Take_AfterOrdering()
    {
        var dogs = _realm.All<Dog>().OrderBy(d => d.Age).ThenBy(d => d.Name);
        Assert.Equal(Sorted().Take(3).Select(d => d.Name), Names(dogs.Take(3)));
        Assert.Equal(Sorted().Take(1).Select(d => d.Name), Names(dogs.Take(1)));
        Assert.Empty(dogs.Take(0));
        Assert.Equal(Data.Length, dogs.Take(100).Count());

        var limit = 4;
        Assert.Equal(Sorted().Take(limit).Select(d => d.Name), Names(dogs.Take(limit)));
    }

    [Fact]
    public void Take_AfterWhere()
    {
        var dogs = _realm.All<Dog>().Where(d => d.Age > 2).OrderByDescending(d => d.Age).ThenBy(d => d.Name);
        var expected = Data.Where(d => d.Age > 2).OrderByDescending(d => d.Age).ThenBy(d => d.Name, StringComparer.Ordinal).Take(2).Select(d => d.Name);
        Assert.Equal(expected, Names(dogs.Take(2)));
    }

    [Fact]
    public void Take_WithScalarOperators()
    {
        var dogs = _realm.All<Dog>().OrderBy(d => d.Age).ThenBy(d => d.Name).Take(3);
        var expected = Sorted().Take(3).Select(d => d.Name).ToArray();

        Assert.Equal(3, dogs.Count());
        Assert.True(dogs.Any());
        Assert.False(_realm.All<Dog>().Take(0).Any());
        Assert.Equal(expected[0], dogs.First().Name);
        Assert.Equal(expected[2], dogs.Last().Name);
        Assert.Equal(expected[1], dogs.ElementAt(1).Name);
        Assert.Equal(expected, dogs.ToList().Select(d => d.Name));
    }

    [Fact]
    public void Take_WithCollectionPredicate()
    {
        var owners = _realm.All<Owner>().Where(o => o.ListOfDogs.Any()).OrderByDescending(o => o.Name).Take(1);
        Assert.Equal("Bob", Assert.Single(owners).Name);
    }

    [Fact]
    public void Take_IsLive()
    {
        var top = _realm.All<Dog>().OrderByDescending(d => d.Age).ThenBy(d => d.Name).Take(2);
        Assert.Equal(new[] { "Bella", "Spot" }, Names(top));

        _realm.Write(() => _realm.Add(new Dog { Name = "Ace", Age = 20 }));
        Assert.Equal(new[] { "Ace", "Bella" }, Names(top));
    }

    [Fact]
    public void FilterOrOrderAfterTake_Throws()
    {
        var limited = _realm.All<Dog>().OrderBy(d => d.Age).Take(2);
        Assert.Contains("after Take", Assert.Throws<NotSupportedException>(() => limited.Where(d => d.Age > 1).ToList()).Message);
        Assert.Contains("after Take", Assert.Throws<NotSupportedException>(() => limited.OrderBy(d => d.Name).ToList()).Message);
        Assert.Throws<NotSupportedException>(() => limited.Count(d => d.Age > 1));
        Assert.Throws<NotSupportedException>(() => limited.DistinctBy(d => d.Age).ToList());
        Assert.Throws<NotSupportedException>(() => limited.Reverse().ToList());
    }

    [Fact]
    public void DistinctBy_KeepsFirstRowOfEachKeyInSortOrder()
    {
        var dogs = _realm.All<Dog>().OrderBy(d => d.Name);
        var expected = Data.OrderBy(d => d.Name, StringComparer.Ordinal).DistinctBy(d => d.Age).Select(d => d.Name);
        Assert.Equal(expected, Names(dogs.DistinctBy(d => d.Age)));
        Assert.Equal(expected.Count(), dogs.DistinctBy(d => d.Age).Count());
    }

    [Fact]
    public void DistinctBy_CompositeKeyAndTake()
    {
        var dogs = _realm.All<Dog>().OrderBy(d => d.Age).ThenBy(d => d.Name);
        Assert.Equal(Data.Length, dogs.DistinctBy(d => new { d.Name, d.Age }).Count());

        var expected = Sorted().DistinctBy(d => d.Age).Take(2).Select(d => d.Name);
        Assert.Equal(expected, Names(dogs.DistinctBy(d => d.Age).Take(2)));
    }

    [Fact]
    public void DistinctBy_AfterWhere()
    {
        var dogs = _realm.All<Dog>().Where(d => d.Age < 9).OrderBy(d => d.Name);
        var expected = Data.Where(d => d.Age < 9).OrderBy(d => d.Name, StringComparer.Ordinal).DistinctBy(d => d.Age).Select(d => d.Name);
        Assert.Equal(expected, Names(dogs.DistinctBy(d => d.Age)));
    }

    [Fact]
    public void DistinctBy_UnsupportedKey_Throws()
    {
        Assert.Throws<NotSupportedException>(() => _realm.All<Dog>().DistinctBy(d => d.Age + 1).ToList());
        Assert.Throws<NotSupportedException>(() => _realm.All<Dog>().Take(2).DistinctBy(d => d.Age).ToList());
    }

    [Fact]
    public void Distinct_OnObjects_ReturnsEveryRow()
    {
        Assert.Equal(Data.Length, _realm.All<Dog>().Distinct().Count());
        Assert.Equal(2, _realm.All<Dog>().Where(d => d.Age > 5).Distinct().Count());
    }

    [Fact]
    public void Reverse_FlipsTheOrdering()
    {
        var expected = Sorted().Reverse().Select(d => d.Name);
        Assert.Equal(expected, Names(_realm.All<Dog>().OrderBy(d => d.Age).ThenBy(d => d.Name).Reverse()));

        Assert.Equal(Data.OrderByDescending(d => d.Name, StringComparer.Ordinal).Select(d => d.Name), Names(_realm.All<Dog>().OrderBy(d => d.Name).Reverse()));
        Assert.Equal(Data.OrderBy(d => d.Name, StringComparer.Ordinal).Select(d => d.Name), Names(_realm.All<Dog>().OrderBy(d => d.Name).Reverse().Reverse()));
    }

    [Fact]
    public void Reverse_WithWhereAndTake()
    {
        var dogs = _realm.All<Dog>().Where(d => d.Age != 5).OrderBy(d => d.Age).ThenBy(d => d.Name).Reverse().Take(2);
        var expected = Sorted(d => d.Age != 5).Reverse().Take(2).Select(d => d.Name);
        Assert.Equal(expected, Names(dogs));
    }

    [Fact]
    public void Reverse_WithoutOrdering_Throws()
    {
        var ex = Assert.Throws<NotSupportedException>(() => _realm.All<Dog>().Reverse().ToList());
        Assert.Contains("directly after OrderBy", ex.Message);
    }
}
