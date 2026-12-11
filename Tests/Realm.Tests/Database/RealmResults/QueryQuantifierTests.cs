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
/// All(predicate) and Contains(obj) called on the query itself. Expectations come from LINQ to Objects over the same rows.
/// </summary>
[Preserve(AllMembers = true)]
public class QueryQuantifierTests : RealmInstanceTest
{
    private Dog _rex = null!;
    private Dog _fido = null!;
    private Dog _spot = null!;

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            _rex = _realm.Add(new Dog { Name = "Rex", Age = 1 });
            _fido = _realm.Add(new Dog { Name = "Fido", Age = 5 });
            _spot = _realm.Add(new Dog { Name = "Spot", Age = 9 });
            _realm.Add(new Owner { Name = "Alice", TopDog = _rex }).ListOfDogs.Add(_rex);
            _realm.Add(new Owner { Name = "Bob", TopDog = _fido });
        });
    }

    [Fact]
    public void All_ReturnsWhetherEveryRowMatches()
    {
        var dogs = _realm.All<Dog>();
        var local = dogs.ToArray();

        Assert.Equal(local.All(d => d.Age > 0), dogs.All(d => d.Age > 0));
        Assert.Equal(local.All(d => d.Age > 1), dogs.All(d => d.Age > 1));
        Assert.Equal(local.All(d => d.Age > 1 && d.Name != "Zed"), dogs.All(d => d.Age > 1 && d.Name != "Zed"));
        Assert.Equal(local.All(d => d.Age > 5 || d.Name == "Rex" || d.Name == "Fido"), dogs.All(d => d.Age > 5 || d.Name == "Rex" || d.Name == "Fido"));
        Assert.Equal(local.All(d => !d.Name!.StartsWith("Z")), dogs.All(d => !d.Name!.StartsWith("Z")));
        Assert.True(dogs.All(d => d.Age > 0));
        Assert.False(dogs.All(d => d.Age > 1));
    }

    [Fact]
    public void All_OverFilteredAndEmptyQueries()
    {
        var dogs = _realm.All<Dog>();
        Assert.True(dogs.Where(d => d.Age > 4).All(d => d.Age > 4));
        Assert.False(dogs.Where(d => d.Age > 4).All(d => d.Age > 5));
        Assert.True(dogs.Where(d => d.Age > 100).All(d => d.Age < 0));
        Assert.True(dogs.OrderBy(d => d.Age).All(d => d.Age > 0));
    }

    [Fact]
    public void All_WithCollectionAndLinkPredicates()
    {
        var owners = _realm.All<Owner>();
        Assert.True(owners.All(o => o.TopDog!.Age < 9));
        Assert.False(owners.All(o => o.TopDog!.Age < 5));
        Assert.False(owners.All(o => o.ListOfDogs.Any()));
        Assert.True(owners.All(o => o.ListOfDogs.Count < 2));
        Assert.True(_realm.All<Dog>().All(d => d.Owners.Count() < 2));
    }

    [Fact]
    public void All_WithConstantPredicates()
    {
        var dogs = _realm.All<Dog>();
        var yes = true;
        var no = false;
        Assert.True(dogs.All(d => yes));
        Assert.False(dogs.All(d => no));
        Assert.True(dogs.All(d => yes || d.Age < 0));
        Assert.False(dogs.All(d => no && d.Age > 0));
    }

    [Fact]
    public void Contains_ReturnsWhetherTheObjectIsInTheResults()
    {
        var dogs = _realm.All<Dog>();
        Assert.True(dogs.Contains(_fido));
        Assert.True(dogs.Where(d => d.Age > 2).Contains(_fido));
        Assert.False(dogs.Where(d => d.Age > 6).Contains(_fido));
        Assert.True(dogs.Where(d => d.Age > 6).Contains(_spot));
        Assert.False(dogs.Where(d => d.Name == "Nobody").Contains(_spot));
    }

    [Fact]
    public void Contains_WithOrderingAndTake()
    {
        var oldest = _realm.All<Dog>().OrderByDescending(d => d.Age).Take(1);
        Assert.True(oldest.Contains(_spot));
        Assert.False(oldest.Contains(_rex));
    }

    [Fact]
    public void Contains_WithUnmanagedNullAndDeletedObjects_IsFalse()
    {
        var dogs = _realm.All<Dog>();
        Assert.False(dogs.Contains(new Dog { Name = "Rex", Age = 1 }));
        Assert.False(dogs.Contains(null!));

        var doomed = _realm.Write(() => _realm.Add(new Dog { Name = "Doomed", Age = 3 }));
        Assert.True(dogs.Contains(doomed));
        _realm.Write(() => _realm.Remove(doomed));
        Assert.False(dogs.Contains(doomed));
    }

    [Fact]
    public void Contains_AgreesWithTheCollectionWrapper()
    {
        var dogs = _realm.All<Dog>().Where(d => d.Age != 5);
        foreach (var dog in new[] { _rex, _fido, _spot })
        {
            Assert.Equal(dogs.AsRealmCollection().Contains(dog), dogs.Contains(dog));
        }
    }
}
