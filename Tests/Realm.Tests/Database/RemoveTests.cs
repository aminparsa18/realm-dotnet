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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RemoveTests : RealmInstanceTest
{
    [Fact]
    public void RemoveSucceedsTest()
    {
        // Arrange
        Person p1 = null!, p2 = null!, p3 = null!;
        _realm.Write(() =>
        {
            p1 = _realm.Add(new Person { FirstName = "A" });
            p2 = _realm.Add(new Person { FirstName = "B" });
            p3 = _realm.Add(new Person { FirstName = "C" });
        });

        // Act
        _realm.Write(() => _realm.Remove(p2));

        // Assert
        var allPeople = _realm.All<Person>().ToList();
        AssertEx.Equivalent(new List<Person> { p1, p3 }, allPeople);
    }

    [Fact]
    public void RemoveOutsideTransactionShouldFail()
    {
        // Arrange
        var p = _realm.Write(() => _realm.Add(new Person()));

        // Act and assert
        Assert.Throws<RealmInvalidTransactionException>(() => _realm.Remove(p));
    }

    [Fact]
    public void RemoveRangeCanRemoveSpecificObjects()
    {
        // Arrange
        _realm.Write(() =>
        {
            _realm.Add(new Person
            {
                FirstName = "deletable person #1",
                IsInteresting = false
            });

            _realm.Add(new Person
            {
                FirstName = "person to keep",
                IsInteresting = true
            });

            _realm.Add(new Person
            {
                FirstName = "deletable person #2",
                IsInteresting = false
            });
        });

        // Act
        _realm.Write(() => _realm.RemoveRange(_realm.All<Person>().Where(p => !p.IsInteresting)));

        // Assert
        Assert.Equal(new[] { "person to keep" }, _realm.All<Person>().ToList().Select(p => p.FirstName).ToArray());
    }

    [Fact]
    public void RemoveAll_WhenGeneric_RemovesAllObjectsOfAGivenType()
    {
        // Arrange
        _realm.Write(() =>
        {
            _realm.Add(new Person());
            _realm.Add(new Person());
            _realm.Add(new Person());
        });

        Assert.Equal(3, _realm.All<Person>().Count());

        // Act
        _realm.Write(() => _realm.RemoveAll<Person>());

        // Assert
        Assert.Equal(0, _realm.All<Person>().Count());
    }

    // Stress test for realm-dotnet#3701: realm-core asserted in array.cpp (dest_begin <= m_size)
    // during RemoveAll<T>() under concurrent access.
    [Fact]
    public async Task RemoveAll_UnderConcurrentWritersAndReaders_DoesNotCrash()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        using (var seed = GetRealm(config))
        {
            seed.Write(() => seed.Add(new Owner { Name = "seed" }));
        }

        var deadline = DateTime.UtcNow.AddSeconds(30);

        Task Writer(int id) => Task.Run(() =>
        {
            using var realm = Realm.GetInstance(config);
            var round = 0;
            while (DateTime.UtcNow < deadline)
            {
                realm.Write(() =>
                {
                    for (var i = 0; i < 200; i++)
                    {
                        var owner = realm.Add(new Owner { Name = $"{id}-{round}-{i}" });
                        var dog = realm.Add(new Dog { Name = $"d{i}" });
                        owner.TopDog = dog;
                        owner.ListOfDogs.Add(dog);
                        owner.SetOfDogs.Add(dog);
                        owner.DictOfDogs["k"] = dog;
                    }
                });

                realm.Write(() =>
                {
                    if (round % 2 == 0)
                    {
                        realm.RemoveAll<Dog>();
                    }
                    else
                    {
                        realm.RemoveAll<Owner>();
                    }
                });

                round++;
            }
        });

        Task Reader() => Task.Run(() =>
        {
            using var realm = Realm.GetInstance(config);
            var dogs = realm.All<Dog>();
            using var token = dogs.SubscribeForNotifications((_, _) => { });
            while (DateTime.UtcNow < deadline)
            {
                realm.Refresh();
                _ = dogs.Count();
                var seen = 0;
                foreach (var owner in realm.All<Owner>())
                {
                    _ = owner.ListOfDogs.Count;
                    _ = owner.TopDog?.Name;
                    if (++seen == 20)
                    {
                        break;
                    }
                }
            }
        });

        await Task.WhenAll(Writer(1), Writer(2), Writer(3), Reader(), Reader());

        Realm.DeleteRealm(config);
    }

    [Fact]
    public void RemoveAll_WhenDynamic_RemovesAllObjectsOfAGivenType()
    {
        // Arrange
        _realm.Write(() =>
        {
            _realm.Add(new Person());
            _realm.Add(new Person());
            _realm.Add(new Person());
        });

        Assert.Equal(3, _realm.All<Person>().Count());

        // Act
        _realm.Write(() => _realm.DynamicApi.RemoveAll(nameof(Person)));

        // Assert
        Assert.Equal(0, _realm.All<Person>().Count());
    }

    [Fact]
    public void RemoveAllObjectsShouldClearTheDatabase()
    {
        // Arrange
        _realm.Write(() =>
        {
            _realm.Add(new Person());
            _realm.Add(new Person());
            _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });

            Assert.Equal(2, _realm.All<Person>().Count());
            Assert.Equal(1, _realm.All<AllTypesObject>().Count());
        });

        // Act
        _realm.Write(() => _realm.RemoveAll());

        // Assert
        Assert.Equal(0, _realm.All<Person>().Count());
        Assert.Equal(0, _realm.All<AllTypesObject>().Count());
    }

    [Fact]
    public void RemoveAllObjectsShouldClearEntireDatabaseWithPartialSchema()
    {
        var c1 = new RealmConfiguration
        {
            Schema = new[] { typeof(Person), typeof(IntPrimaryKeyWithValueObject) }
        };
        var r1 = GetRealm(c1);
        r1.Write(() =>
        {
            r1.Add(new Person());
        });
        r1.Dispose();

        // Open with a subset of the schema
        var c2 = new RealmConfiguration
        {
            Schema = new[] { typeof(IntPrimaryKeyWithValueObject) }
        };
        var r2 = GetRealm(c2);
        r2.Write(() =>
        {
            r2.RemoveAll();
        });
        r2.Dispose();

        // Reopen with the complete schema
        r1 = GetRealm(c1);
        Assert.Empty(r1.All<Person>());
    }

    [Fact]
    public void RemoveObject_FromAnotherRealm_ShouldThrow()
    {
        PerformWithOtherRealm(null, other =>
        {
            var otherPerson = other.Write(() => other.Add(new Person()));

            Assert.Throws<RealmObjectManagedByAnotherRealmException>(() => _realm.Write(() => _realm.Remove(otherPerson)));
        });
    }

    [Fact]
    public void RemoveResults_FromAnotherRealm_ShouldThrow()
    {
        PerformWithOtherRealm(null, other =>
        {
            other.Write(() => other.Add(new Person()));

            var people = other.All<Person>();

            Assert.Throws<RealmObjectManagedByAnotherRealmException>(() => _realm.Write(() => _realm.RemoveRange(people)));
        });
    }

    [Fact]
    public void RemoveObject_WhenStandalone_ShouldThrow()
    {
        var person = new Person();

        Assert.Throws<ArgumentException>(() => _realm.Write(() => _realm.Remove(person)));
    }

    [Fact]
    public void RemoveObject_FromSameRealm_ShouldWork()
    {
        PerformWithOtherRealm(_realm.Config.DatabasePath, other =>
        {
            var otherPerson = other.Write(() => other.Add(new Person()));

            Assert.Null(Record.Exception(() => _realm.Write(() => _realm.Remove(otherPerson))));
        });
    }

    [Fact]
    public void RemoveResults_FromTheSameRealm_ShouldWork()
    {
        PerformWithOtherRealm(_realm.Config.DatabasePath, other =>
        {
            other.Write(() => other.Add(new Person()));

            var people = other.All<Person>();

            Assert.Null(Record.Exception(() => _realm.Write(() => _realm.RemoveRange(people))));
        });
    }

    private void PerformWithOtherRealm(string? path, Action<Realm> action)
    {
        Realm otherRealm;
        using (otherRealm = GetRealm(path ?? Guid.NewGuid().ToString()))
        {
            action(otherRealm);
        }

        if (path != _realm.Config.DatabasePath)
        {
            Realm.DeleteRealm(otherRealm.Config);
        }
    }
}
