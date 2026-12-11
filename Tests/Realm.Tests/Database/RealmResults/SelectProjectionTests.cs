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
/// Select of a persisted property, a link path or the object itself. Operators applied after the Select run in memory.
/// </summary>
[Preserve(AllMembers = true)]
public class SelectProjectionTests : RealmInstanceTest
{
    private static readonly (string Name, int Age)[] Data =
    {
        ("Rex", 1), ("Fido", 5), ("Spot", 9), ("Rover", 5), ("Max", 1),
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

            var dogs = _realm.All<Dog>();
            _realm.Add(new Owner { Name = "Alice", TopDog = dogs.Single(d => d.Name == "Rex") });
            _realm.Add(new Owner { Name = "Bob", TopDog = dogs.Single(d => d.Name == "Rex") });
            _realm.Add(new Owner { Name = "Carl", TopDog = dogs.Single(d => d.Name == "Spot") });
            _realm.Add(new Owner { Name = "Nobody" });
        });
    }

    [Fact]
    public void Select_Property_AfterFilterAndOrdering()
    {
        var names = _realm.All<Dog>().Where(d => d.Age > 2).OrderBy(d => d.Name).Select(d => d.Name).ToList();
        Assert.Equal(Data.Where(d => d.Age > 2).OrderBy(d => d.Name, StringComparer.Ordinal).Select(d => d.Name), names);

        var ages = _realm.All<Dog>().OrderByDescending(d => d.Age).ThenBy(d => d.Name).Select(d => d.Age).ToArray();
        Assert.Equal(Data.OrderByDescending(d => d.Age).ThenBy(d => d.Name, StringComparer.Ordinal).Select(d => d.Age), ages);
    }

    [Fact]
    public void Select_ThenOperatorsRunInMemory()
    {
        var ages = _realm.All<Dog>().Select(d => d.Age);
        Assert.Equal(new[] { 1, 5, 9 }, ages.Distinct().OrderBy(a => a).ToArray());
        Assert.Equal(Data.Sum(d => d.Age), ages.Sum());
        Assert.Equal(9, ages.Max());
        Assert.Equal(Data.Average(d => d.Age), ages.Average());
        Assert.Equal(Data.Length, ages.Count());
        Assert.True(ages.Any(a => a > 8));
        Assert.Equal(new[] { 1, 5 }, ages.OrderBy(a => a).Distinct().Take(2).ToArray());
        Assert.Equal(new[] { 5, 9 }, ages.Distinct().OrderBy(a => a).Skip(1).ToArray());
        Assert.Equal(Data.GroupBy(d => d.Age).Count(), ages.GroupBy(a => a).Count());
    }

    [Fact]
    public void Select_OverCollectionPredicateAndLinks()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(new[] { "Alice", "Bob", "Carl" }, owners.Where(o => o.TopDog != null).OrderBy(o => o.Name).Select(o => o.Name).ToArray());
        Assert.Equal(new[] { "Rex", "Rex", "Spot", null }, owners.OrderBy(o => o.Name).Select(o => o.TopDog!.Name).ToArray());
        Assert.Equal(new int?[] { 1, 1, 9, null }, owners.OrderBy(o => o.Name).Select(o => (int?)o.TopDog!.Age).ToArray());
    }

    [Fact]
    public void Select_ObjectProperty_ReturnsManagedObjects()
    {
        var topDogs = _realm.All<Owner>().Where(o => o.TopDog != null).Select(o => o.TopDog).Distinct().ToList();
        Assert.Equal(new[] { "Rex", "Spot" }, topDogs.Select(d => d!.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.All(topDogs, d => Assert.True(d!.IsManaged));
    }

    [Fact]
    public void Select_IsEvaluatedEachTimeItIsEnumerated()
    {
        var names = _realm.All<Dog>().Where(d => d.Age > 5).Select(d => d.Name);
        Assert.Equal(new[] { "Spot" }, names.ToArray());

        _realm.Write(() => _realm.Add(new Dog { Name = "Ace", Age = 20 }));
        Assert.Equal(new[] { "Ace", "Spot" }, names.OrderBy(n => n, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Select_Identity_KeepsALiveQuery()
    {
        var query = _realm.All<Dog>().Where(d => d.Age > 2).Select(d => d);
        Assert.IsAssignableFrom<IRealmCollection<Dog>>(query);
        Assert.Equal(3, query.Count());
        Assert.Equal(3, query.AsRealmCollection().Count);
    }

    [Fact]
    public void Select_QuerySyntax()
    {
        var names = (from d in _realm.All<Dog>() where d.Age > 4 orderby d.Name select d.Name).ToArray();
        Assert.Equal(new[] { "Fido", "Rover", "Spot" }, names);
    }

    [Fact]
    public void Select_UnsupportedProjections_Throw()
    {
        var dogs = _realm.All<Dog>();
        Assert.Contains("materialize", Assert.Throws<NotSupportedException>(() => dogs.Select(d => d.Age * 2).ToList()).Message);
        Assert.Throws<NotSupportedException>(() => dogs.Select(d => new { d.Name, d.Age }).ToList());
        Assert.Throws<NotSupportedException>(() => _realm.All<Owner>().Select(o => o.ListOfDogs).ToList());
        Assert.Throws<NotSupportedException>(() => dogs.Select((d, i) => d.Name).ToList());
        Assert.Throws<NotSupportedException>(() => dogs.Select(d => d.Name!.Length).ToList());
    }
}
