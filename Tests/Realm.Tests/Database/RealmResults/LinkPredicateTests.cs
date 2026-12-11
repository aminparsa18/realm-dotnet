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
/// Predicates on properties of linked objects, and comparisons with the constant on the left.
/// </summary>
[Preserve(AllMembers = true)]
public class LinkPredicateTests : RealmInstanceTest
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            var rex = _realm.Add(new Dog { Name = "Rex", Age = 1 });
            var fido = _realm.Add(new Dog { Name = "Fido", Age = 5 });
            var spot = _realm.Add(new Dog { Name = "Spot", Age = 9 });

            var alice = _realm.Add(new Owner { Name = "Alice", TopDog = rex });
            alice.ListOfDogs.Add(rex);
            var bob = _realm.Add(new Owner { Name = "Bob", TopDog = fido });
            bob.ListOfDogs.Add(fido);
            bob.ListOfDogs.Add(spot);
            _realm.Add(new Owner { Name = "Carl", TopDog = spot });
            _realm.Add(new Owner { Name = "Nobody" });
        });
    }

    private static string[] Names(IQueryable<Owner> owners) => owners.ToArray().Select(o => o.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    private static string[] Names(IQueryable<Dog> dogs) => dogs.ToArray().Select(d => d.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    [Fact]
    public void LinkedProperty_Comparisons()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(new[] { "Alice" }, Names(owners.Where(o => o.TopDog!.Name == "Rex")));
        Assert.Equal(new[] { "Bob", "Carl" }, Names(owners.Where(o => o.TopDog!.Age > 3)));
        Assert.Equal(new[] { "Alice", "Bob" }, Names(owners.Where(o => o.TopDog!.Age <= 5)));
        Assert.Equal(new[] { "Alice", "Bob" }, Names(owners.Where(o => o.TopDog != null && o.TopDog.Name != "Spot")));
    }

    [Fact]
    public void LinkedProperty_StringOperators()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.TopDog!.Name!.StartsWith("Fi"))));
        Assert.Equal(new[] { "Alice", "Bob" }, Names(owners.Where(o => o.TopDog!.Name!.Contains("E", StringComparison.OrdinalIgnoreCase) || o.TopDog.Name.EndsWith("do"))));
    }

    [Fact]
    public void LinkedProperty_InAnd_WithOtherConditionsAndCollections()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.TopDog!.Age > 3 && o.ListOfDogs.Count == 2)));
        Assert.Equal(new[] { "Alice", "Carl" }, Names(owners.Where(o => o.TopDog!.Name == "Rex" || o.Name == "Carl")));
        Assert.Equal(new[] { "Alice", "Nobody" }, Names(owners.Where(o => !(o.TopDog!.Age > 3))));
    }

    [Fact]
    public void LinkedProperty_InsideCollectionPredicate()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Rex" }, Names(dogs.Where(d => d.Owners.Any(o => o.TopDog!.Name == "Rex"))));
        // Bob owns both Fido and Spot, and his top dog is Fido.
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => d.Owners.Any(o => o.TopDog!.Name == "Fido"))));
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => d.Owners.Any(o => o.TopDog!.Age > 3))));
    }

    [Fact]
    public void LinkedProperty_WithScalarOperatorsAndOrdering()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(2, owners.Count(o => o.TopDog!.Age > 3));
        Assert.True(owners.Any(o => o.TopDog!.Name == "Rex"));
        Assert.Equal("Alice", owners.First(o => o.TopDog!.Age < 2).Name);
        Assert.Equal(new[] { "Carl", "Bob" }, owners.Where(o => o.TopDog!.Age > 3).OrderByDescending(o => o.Name).ToArray().Select(o => o.Name));
    }

    [Fact]
    public void ConstantOnTheLeft_IsEquivalentToConstantOnTheRight()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(Names(dogs.Where(d => d.Age > 4)), Names(dogs.Where(d => 4 < d.Age)));
        Assert.Equal(Names(dogs.Where(d => d.Age >= 5)), Names(dogs.Where(d => 5 <= d.Age)));
        Assert.Equal(Names(dogs.Where(d => d.Age < 5)), Names(dogs.Where(d => 5 > d.Age)));
        Assert.Equal(Names(dogs.Where(d => d.Age <= 5)), Names(dogs.Where(d => 5 >= d.Age)));
        Assert.Equal(new[] { "Rex" }, Names(dogs.Where(d => "Rex" == d.Name)));
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => "Rex" != d.Name && 1 != d.Age)));
        Assert.Equal(new[] { "Alice", "Bob", "Carl" }, Names(_realm.All<Owner>().Where(o => null != o.TopDog)));
        Assert.Equal(2, dogs.Count(d => 4 < d.Age));
    }

    [Fact]
    public void ConstantOnTheLeft_WithCapturedValuesAndLinks()
    {
        var min = 4;
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => min < d.Age)));
        Assert.Equal(new[] { "Bob", "Carl" }, Names(_realm.All<Owner>().Where(o => min < o.TopDog!.Age)));
    }
}
