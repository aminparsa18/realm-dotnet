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
