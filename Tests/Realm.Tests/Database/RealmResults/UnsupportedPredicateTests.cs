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
using System.Linq.Expressions;
using Xunit;

#pragma warning disable CS0183 // 'is' expression is always true: the shape is the point of the test

namespace Realms.Tests.Database;

/// <summary>
/// Predicates the LINQ translator cannot express must throw, never drop the condition and return the wrong rows.
/// Each case is checked through both translation paths: scalar operators (Execute) and enumeration (results handle).
/// </summary>
[Preserve(AllMembers = true)]
public class UnsupportedPredicateTests : RealmInstanceTest
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            var rex = _realm.Add(new Dog { Name = "Rex", Age = 1 });
            var fido = _realm.Add(new Dog { Name = "Fido", Age = 5 });
            var spot = _realm.Add(new Dog { Name = "Spot", Age = 9 });

            // Dog.Owners backlinks: Rex <- Alice, Bob; Fido <- Bob; Spot <- none.
            // An owner named "Fido" makes a condition applied to the wrong table (Dog.Name) visible.
            var alice = _realm.Add(new Owner { Name = "Alice", TopDog = rex });
            alice.ListOfDogs.Add(rex);
            var bob = _realm.Add(new Owner { Name = "Bob" });
            bob.ListOfDogs.Add(rex);
            bob.ListOfDogs.Add(fido);
            _realm.Add(new Owner { Name = "Fido", TopDog = spot });

            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, NullableInt32Property = 5 });
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });
        });
    }

    private void AssertUnsupported<T>(Expression<Func<T, bool>> predicate, string message)
        where T : IRealmObject
    {
        var query = _realm.All<T>();
        Assert.Contains(message, Assert.Throws<NotSupportedException>(() => query.Count(predicate)).Message);
        Assert.Contains(message, Assert.Throws<NotSupportedException>(() => query.Where(predicate).ToList()).Message);
    }

    private static string[] Names(IQueryable<Dog> dogs) => dogs.ToArray().Select(d => d.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    [Fact]
    public void QueryableOperatorOnBacklinks_Throws()
    {
        const string message = "is not supported inside a query predicate";

        AssertUnsupported<Dog>(d => d.Owners.Any(), "Filter(\"Owners.@count > 0\")");
        AssertUnsupported<Dog>(d => d.Owners.Any(o => o.Name == "Fido"), message);
        AssertUnsupported<Dog>(d => d.Owners.Where(o => o.Name == "Bob").Any(), message);
        AssertUnsupported<Dog>(d => d.Owners.Any() && d.Age > 3, message);

        // Used to leave a dangling Not in the native query and crash.
        AssertUnsupported<Dog>(d => !d.Owners.Any() || d.Age == 5, message);
        AssertUnsupported<Dog>(d => d.Age > 3 && !d.Owners.Any(), message);
    }

    [Fact]
    public void QueryableOperatorOnCapturedQuery_Throws()
    {
        var noOwners = _realm.All<Owner>().Where(o => o.Name == "Nobody");

        AssertUnsupported<Dog>(d => noOwners.Any() || d.Age == 5, "'Any' is not supported inside a query predicate");
    }

    [Fact]
    public void TypeCheck_Throws()
    {
        AssertUnsupported<Owner>(o => o.TopDog is Dog, "compare it with null instead");
        AssertUnsupported<Owner>(o => o.Name == "Bob" || o is Owner, "The type check");
        AssertUnsupported<AllTypesObject>(a => a.NullableInt32Property is int, "The type check");
    }

    [Fact]
    public void InvokedDelegate_Throws()
    {
        Func<Owner, bool> isBob = o => o.Name == "Bob";
        Expression<Func<Owner, bool>> isBobExpression = o => o.Name == "Bob";

        AssertUnsupported<Owner>(o => isBob(o), "Invoking a delegate");
        AssertUnsupported<Owner>(o => !isBob(o), "Invoking a delegate");
        AssertUnsupported<Owner>(o => isBobExpression.Compile()(o), "Invoking a delegate");
    }

    [Fact]
    public void SuggestedWorkarounds_ReturnTheExpectedRows()
    {
        var dogs = _realm.All<Dog>();
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Filter("Owners.@count > 0")));
        Assert.Equal(new[] { "Spot" }, Names(dogs.Filter("Owners.@count == 0")));
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Filter("ANY Owners.Name == $0", "Bob")));
        Assert.Empty(Names(dogs.Filter("ANY Owners.Name == $0", "Fido")));

        Assert.Equal(2, _realm.All<Owner>().Count(o => o.TopDog != null));
        Assert.Equal(1, _realm.All<AllTypesObject>().Count(a => a.NullableInt32Property != null));

        Expression<Func<Owner, bool>> isBob = o => o.Name == "Bob";
        Assert.Equal("Bob", _realm.All<Owner>().Where(isBob).Single().Name);
    }

    [Fact]
    public void UnsupportedOperators_ThrowAndTheDocumentedWorkaroundsReturnTheExpectedRows()
    {
        var dogs = _realm.All<Dog>();
        var owners = _realm.All<Owner>();

        // Predicate over a linked property: LINQ throws, the query string reaches through the link.
        Assert.Throws<NotSupportedException>(() => owners.Where(o => o.TopDog!.Name == "Rex").ToList());
        Assert.Equal(new[] { "Alice" }, OwnerNames(owners.Filter("TopDog.Name == 'Rex'")));

        // Aggregates: LINQ throws, the query string aggregates a collection property, and LINQ to objects
        // handles the rest after materializing.
        Assert.Throws<NotSupportedException>(() => dogs.Sum(d => d.Age));
        Assert.Equal(15, dogs.AsEnumerable().Sum(d => d.Age));
        Assert.Equal(new[] { "Bob" }, OwnerNames(owners.Filter("ListOfDogs.@max.Age > 4")));
        Assert.Equal(new[] { "Bob" }, OwnerNames(owners.Filter("ListOfDogs.@sum.Age == 6")));

        // Any over a list of objects.
        Assert.Throws<NotSupportedException>(() => owners.Where(o => o.ListOfDogs.Any(d => d.Age > 4)).ToList());
        Assert.Equal(new[] { "Bob" }, OwnerNames(owners.Filter("ANY ListOfDogs.Age > 4")));

        // Take: LINQ throws, LIMIT in the query string applies after the sort.
        Assert.Throws<NotSupportedException>(() => dogs.OrderBy(d => d.Age).Take(2).ToList());
        Assert.Equal(new[] { "Fido", "Rex" }, Names(dogs.Filter("TRUEPREDICATE SORT(Age ASC) LIMIT(2)")));

        // Flipped operands: put the property on the left.
        Assert.Throws<NotSupportedException>(() => dogs.Where(d => 4 < d.Age).ToList());
        Assert.Equal(new[] { "Fido", "Spot" }, Names(dogs.Where(d => d.Age > 4)));

        // Contains(obj) on a query: use the collection wrapper instead.
        var fido = dogs.Single(d => d.Name == "Fido");
        var olderThanTwo = dogs.Where(d => d.Age > 2);
        Assert.Throws<NotSupportedException>(() => olderThanTwo.Contains(fido));
        Assert.True(olderThanTwo.AsRealmCollection().Contains(fido));
        Assert.False(dogs.Where(d => d.Age > 6).AsRealmCollection().Contains(fido));
    }

    private static string[] OwnerNames(IQueryable<Owner> owners) => owners.ToArray().Select(o => o.Name!).OrderBy(n => n, StringComparer.Ordinal).ToArray();
}
