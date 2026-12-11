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
/// Predicates that use operators on collection and backlink properties are translated to Realm's string query
/// language. Each expectation is what LINQ to Objects would return for the same data.
/// </summary>
[Preserve(AllMembers = true)]
public class CollectionPredicateTests : RealmInstanceTest
{
    private Dog _rex = null!;

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            _rex = _realm.Add(new Dog { Name = "Rex", Age = 1 });
            var fido = _realm.Add(new Dog { Name = "Fido", Age = 5 });
            _realm.Add(new Dog { Name = "Spot", Age = 9 });

            // Dog.Owners backlinks: Rex <- Alice, Bob; Fido <- Bob; Spot <- none.
            // An owner named "Fido" makes a condition applied to the wrong table (Dog.Name) visible.
            var alice = _realm.Add(new Owner { Name = "Alice" });
            alice.ListOfDogs.Add(_rex);
            var bob = _realm.Add(new Owner { Name = "Bob" });
            bob.ListOfDogs.Add(_rex);
            bob.ListOfDogs.Add(fido);
            _realm.Add(new Owner { Name = "Fido" });

            AddStrings("a", "b");
            AddStrings("c");
            AddStrings();
        });
    }

    private void AddStrings(params string[] values)
    {
        var obj = _realm.Add(new ObjectWithRequiredStringList());
        foreach (var value in values)
        {
            obj.Strings.Add(value);
        }
    }

    private static string[] Names(IQueryable<Dog> dogs) => dogs.ToArray().Select(d => d.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    private static string[] Names(IQueryable<Owner> owners) => owners.ToArray().Select(o => o.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    private int[] StringCounts(IQueryable<ObjectWithRequiredStringList> objects) => objects.ToArray().Select(o => o.Strings.Count).OrderBy(c => c).ToArray();

    [Fact]
    public void Backlinks_Any()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Where(d => d.Owners.Any())));
        Assert.Equal(new[] { "Spot" }, Names(dogs.Where(d => !d.Owners.Any())));
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Where(d => d.Owners.Any(o => o.Name == "Bob"))));

        // An owner is named "Fido"; the condition has to run against Owner.Name, not Dog.Name.
        Assert.Empty(Names(dogs.Where(d => d.Owners.Any(o => o.Name == "Fido"))));
    }

    [Fact]
    public void Backlinks_CombinedWithOtherConditions()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Fido" }, Names(dogs.Where(d => d.Owners.Any() && d.Age > 3)));
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => !d.Owners.Any() || d.Age == 5)));
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => d.Age > 3 && !d.Owners.Any(o => o.Name == "Alice"))));
    }

    [Fact]
    public void Backlinks_CountAndAll()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Rex" }, Names(dogs.Where(d => d.Owners.Count() == 2)));
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Where(d => d.Owners.Count(o => o.Name!.StartsWith("B")) == 1)));
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => d.Owners.All(o => o.Name != "Alice"))));
    }

    [Fact]
    public void Backlinks_NestedCollectionInsidePredicate()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Where(d => d.Owners.Any(o => o.Name == "Bob" && o.ListOfDogs.Count == 2))));
        Assert.Empty(Names(dogs.Where(d => d.Owners.Any(o => o.Name == "Alice" && o.ListOfDogs.Count == 2))));
    }

    [Fact]
    public void ListOfObjects_Predicates()
    {
        var owners = _realm.All<Owner>();
        var minAge = 4;
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.ListOfDogs.Any(d => d.Age > minAge))));
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.ListOfDogs.Any(d => d.Age > 4 && d.Age < 9))));
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.ListOfDogs.Any(d => d.Name!.Contains("o", StringComparison.OrdinalIgnoreCase)))));
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.ListOfDogs.Count == 2)));
        Assert.Equal(new[] { "Alice", "Bob" }, Names(owners.Where(o => o.ListOfDogs.Count > 0)));
        Assert.Equal(new[] { "Alice", "Bob" }, Names(owners.Where(o => o.ListOfDogs.Contains(_rex))));
        Assert.Equal(new[] { "Alice", "Fido" }, Names(owners.Where(o => o.ListOfDogs.All(d => d.Age < 2))));
    }

    [Fact]
    public void ListOfObjects_ConditionalOnProperty()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(new[] { "Bob", "Fido" }, Names(owners.Where(o => o.Name == "Bob" ? o.ListOfDogs.Count > 1 : o.ListOfDogs.Count == 0)));
    }

    [Fact]
    public void StringLength()
    {
        Assert.Equal(new[] { "Bob" }, Names(_realm.All<Owner>().Where(o => o.Name!.Length == 3 && o.ListOfDogs.Any())));
    }

    [Fact]
    public void ListOfPrimitives_Predicates()
    {
        var objects = _realm.All<ObjectWithRequiredStringList>();
        Assert.Equal(new[] { 2 }, StringCounts(objects.Where(o => o.Strings.Any(s => s == "a"))));
        Assert.Equal(new[] { 1 }, StringCounts(objects.Where(o => o.Strings.Any(s => s.StartsWith("c")))));
        Assert.Equal(new[] { 2 }, StringCounts(objects.Where(o => o.Strings.Contains("b"))));
        Assert.Equal(new[] { 0, 1 }, StringCounts(objects.Where(o => o.Strings.All(s => s != "a"))));
        Assert.Equal(new[] { 0 }, StringCounts(objects.Where(o => !o.Strings.Any())));
        Assert.Equal(new[] { 1, 2 }, StringCounts(objects.Where(o => o.Strings.Count > 0)));
    }

    [Fact]
    public void ListOfPrimitives_CompoundPredicateOnElement_Throws()
    {
        var objects = _realm.All<ObjectWithRequiredStringList>();
        var ex = Assert.Throws<NotSupportedException>(() => objects.Where(o => o.Strings.Any(s => s == "a" || s == "c")).ToList());
        Assert.Contains("single comparison", ex.Message);
    }

    [Fact]
    public void ScalarOperators_AndChainedWhere()
    {
        var owners = _realm.All<Owner>();
        Assert.Equal(2, owners.Count(o => o.ListOfDogs.Any()));
        Assert.True(owners.Any(o => o.ListOfDogs.Count == 2));
        Assert.False(owners.Any(o => o.ListOfDogs.Count == 3));
        Assert.Equal("Bob", owners.First(o => o.ListOfDogs.Count == 2).Name);
        Assert.Equal("Bob", owners.Single(o => o.ListOfDogs.Any(d => d.Name == "Fido")).Name);
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.Name != "Alice").Where(o => o.ListOfDogs.Any())));
        Assert.Equal(new[] { "Bob" }, Names(owners.Where(o => o.ListOfDogs.Any()).Where(o => o.Name != "Alice")));
        Assert.Equal(1, owners.Where(o => o.ListOfDogs.Any()).Count(o => o.Name == "Bob"));
    }

    [Fact]
    public void Ordering_IsPreserved()
    {
        var owners = _realm.All<Owner>().Where(o => o.ListOfDogs.Any()).OrderByDescending(o => o.Name).ToArray();
        Assert.Equal(new[] { "Bob", "Alice" }, owners.Select(o => o.Name));

        var sortedFirst = _realm.All<Owner>().OrderBy(o => o.Name).Where(o => o.ListOfDogs.Any()).ToArray();
        Assert.Equal(new[] { "Alice", "Bob" }, sortedFirst.Select(o => o.Name));
    }

    [Fact]
    public void Results_AreLive()
    {
        var withDogs = _realm.All<Owner>().Where(o => o.ListOfDogs.Any());
        Assert.Equal(2, withDogs.Count());

        _realm.Write(() => _realm.All<Owner>().Single(o => o.Name == "Fido").ListOfDogs.Add(_rex));

        Assert.Equal(3, withDogs.Count());
        Assert.Equal(3, withDogs.ToList().Count);
    }

    [Fact]
    public void UnmanagedObjectArgument_Throws()
    {
        var unmanaged = new Dog { Name = "Rex" };
        Assert.Throws<NotSupportedException>(() => _realm.All<Owner>().Where(o => o.ListOfDogs.Contains(unmanaged)).ToList());
    }
}
