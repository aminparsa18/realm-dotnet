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
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class ObjectIntegrationTests : PeopleTestsBase
{
    // Test added to ensure there were no side-effects immedately after a Rollback
    [Fact]
    public void CreateObjectAfterRollbackTest()
    {
        using (var transaction = _realm.BeginWrite())
        {
            _realm.Add(new Person { FirstName = "No", LastName = "Body" });
            transaction.Rollback();
        }

        // one user bug report in 2016 led to a suspicion that a Rollback might leave a Realm in an unwritable state
        _realm.Write(() => _realm.Add(new Person { FirstName = "Some", LastName = "Body" }));

        // Assert
        Assert.Equal(1, _realm.All<Person>().Count());
    }

    [Fact]
    public void AccessObjectAfterDeleteRollback()
    {
        var person = new Person { FirstName = "Mike" };
        _realm.Write(() => _realm.Add(person));

        using (var transaction = _realm.BeginWrite())
        {
            _realm.Remove(person);
            transaction.Rollback();
        }

        Assert.Equal("Mike", person.FirstName);
    }

    [Fact]
    public void ReadAndWriteEqualityTest()
    {
        // Arrange
        MakeThreePeople();
        var p1 = _realm.All<Person>().First(p => p.Score >= 100);
        var p2 = _realm.All<Person>().First(p => p.Score >= 100);
        Assert.True(p1.Equals(p2));

        // Act
        _realm.Write(() =>
        {
            p1.Score = 99.0f;
            Assert.Equal(99.0f, p2.Score); // value propagates despite transaction not finished
            Assert.True(p1.Equals(p2)); // identity-based comparison holds
        });

        // Assert
        Assert.Equal(99.0f, p2.Score);  // value still holds after transaction finished
        Assert.True(p1.Equals(p2));  // identity-based comparison holds
    }

    [Fact]
    public void SetAndGetPropertyTest()
    {
        // Arrange
        _realm.Write(() =>
        {
            var p = _realm.Add(new Person());

            // Act
            p.FirstName = "John";
            p.IsInteresting = true;
            p.Score = -0.9907f;
            p.Latitude = 51.508530;
            p.Longitude = 0.076132;
        });

        var allPeople = _realm.All<Person>().ToList();
        var p2 = allPeople[0];  // pull it back out of the database otherwise can't tell if just a dumb property
        var receivedFirstName = p2.FirstName;
        var receivedIsInteresting = p2.IsInteresting;
        var receivedScore = p2.Score;
        var receivedLatitude = p2.Latitude;

        // Assert
        Assert.Equal("John", receivedFirstName);
        Assert.True(receivedIsInteresting);
        Assert.Equal(-0.9907f, receivedScore);
        Assert.Equal(51.508530, receivedLatitude);
    }

    [Fact]
    public void SetRemappedPropertyTest()
    {
        // Arrange
        var p = _realm.Write(() =>
        {
            var result = _realm.Add(new Person());

            // Act
            result.Email = "John@a.com";

            return result;
        });

        var receivedEmail = p.Email;

        // Assert
        Assert.Equal("John@a.com", receivedEmail);
    }

    [Fact]
    public void CreateObjectOutsideTransactionShouldFail()
    {
        // Arrange, act and assert
        Assert.Throws<RealmInvalidTransactionException>(() => _realm.Add(new Person()));
    }

    [Fact]
    public void AddOutsideTransactionShouldFail()
    {
        var obj = new Person();
        Assert.Throws<RealmInvalidTransactionException>(() => _realm.Add(obj));
    }

    [Fact]
    public void AddNullObjectShouldFail()
    {
        Assert.Throws<ArgumentNullException>(() => _realm.Add((null as Person)!));
    }

    [Fact]
    public void AddAnObjectFromAnotherRealmShouldFail()
    {
        var p = _realm.Write(() => _realm.Add(new Person()));

        var secondaryConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        using var otherRealm = GetRealm(secondaryConfig);
        Assert.Throws<RealmObjectManagedByAnotherRealmException>(() => otherRealm.Add(p));
    }

    [Fact]
    public void AddAnObject_WhenRealmIsDifferentInstanceOnSameThread_ShouldSucceed()
    {
        var firstObject = new IntPrimaryKeyWithValueObject();
        _realm.Write(() => _realm.Add(firstObject));

        using var realm2 = GetRealm(_realm.Config);
        Assert.True(firstObject.IsManaged);
        Assert.True(realm2.IsSameInstance(firstObject.Realm!));
        realm2.Write(() => realm2.Add(firstObject));
    }

    [Fact]
    public void SetPropertyOutsideTransactionShouldFail()
    {
        // Arrange
        var p = _realm.Write(() => _realm.Add(new Person()));

        // Act and assert
        Assert.Throws<RealmInvalidTransactionException>(() => p.FirstName = "John");
    }

    [Fact]
    public void NonAutomaticPropertiesShouldNotBeWoven()
    {
        Assert.Empty(typeof(Person).GetProperty("Nickname")!.GetCustomAttributes(typeof(WovenPropertyAttribute), false));
    }

    [Fact]
    public void NonAutomaticPropertiesShouldBeIgnored()
    {
        _realm.Write(() =>
        {
            _realm.Add(new Person
            {
                FirstName = "Vincent",
                LastName = "Adultman",
                Nickname = "Vinnie"
            });
        });

        var vinnie = _realm.All<Person>().ToList().Single();
        Assert.Equal("Vincent Adultman", vinnie.FullName);
        Assert.True(string.IsNullOrEmpty(vinnie.Nickname));
    }

    [Fact]
    public void CanSimplyCountAll()
    {
        MakeThreePeople();
        Assert.Equal(3, _realm.All<Person>().Count());
    }

    [Fact]
    public void IteratePeople()
    {
        MakeThreePeople();

        // primarily just testing we iterate through all the people in the realm
        var iterCount = 0;
        var emails = new[] { "john@smith.com", "john@doe.com", "peter@jameson.net" };
        foreach (var p in _realm.All<Person>())
        {
            Assert.Equal(emails[iterCount], p.Email);
            iterCount++;
        }

        Assert.Equal(3, iterCount);
    }

    [Fact]
    public void IsValidReturnsTrueWhenObjectIsAttached()
    {
        _realm.Write(() =>
        {
            var p1 = _realm.Add(new Person());
            Assert.True(p1.IsValid);

            _realm.Remove(p1);
            Assert.False(p1.IsValid);
        });

        // IsValid should always return true for standalone objects
        var p2 = new Person();
        Assert.True(p2.IsValid);
    }
}
