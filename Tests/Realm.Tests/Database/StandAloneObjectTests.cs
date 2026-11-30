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

using System.Collections.Generic;
using System.Linq;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class StandAloneObjectTests : RealmTest
{
    private Person _person = null!;

    protected override void CustomSetUp()
    {
        _person = new Person();
        base.CustomSetUp();
    }

    [Fact]
    public void PropertyGet()
    {
        string? firstName = null;
        Assert.Null(Record.Exception(() => firstName = _person.FirstName));
        Assert.True(string.IsNullOrEmpty(firstName));
    }

    [Fact]
    public void PropertySet()
    {
        const string Name = "John";
        Assert.Null(Record.Exception(() => _person.FirstName = Name));
        Assert.Equal(Name, _person.FirstName);
    }

    [Fact]
    public void AddToRealm()
    {
        _person.FirstName = "Arthur";
        _person.LastName = "Dent";
        _person.IsInteresting = true;

        using var realm = GetRealm();
        realm.Write(() =>
        {
            realm.Add(_person);
        });

        Assert.True(_person.IsManaged);

        var p = realm.All<Person>().Single();
        Assert.Equal("Arthur", p.FirstName);
        Assert.Equal("Dent", p.LastName);
        Assert.True(p.IsInteresting);
    }

    [Fact]
    public void RealmObject_WhenStandalone_ShouldHaveDefaultEqualsImplementation()
    {
        var otherPerson = new Person();

        Assert.Null(Record.Exception(() => _person.Equals(otherPerson)));
    }

    [Fact]
    public void RealmObject_WhenManaged_ShouldNotThrow()
    {
        // This is a test to ensure that our weaver is generating valid IL regardless of property configurations
        using var realm = GetRealm();
        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new NoListProperties());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new OnlyListProperties());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new MixedProperties1());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new MixedProperties2());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new OneNonListProperty());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new OneListProperty());
        })));

        Assert.Null(Record.Exception(() => realm.Write(() =>
        {
            realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });
        })));
    }
}

public partial class NoListProperties : TestRealmObject
{
    public partial string? Name { get; set; }

    public partial int Age { get; set; }
}

public partial class OnlyListProperties : TestRealmObject
{
    public partial IList<Person> Friends { get; }

    public partial IList<Person> Enemies { get; }
}

public partial class MixedProperties1 : TestRealmObject
{
    public partial string? Name { get; set; }

    public partial IList<Person> Friends { get; }

    public partial int Age { get; set; }

    public partial IList<Person> Enemies { get; }
}

public partial class MixedProperties2 : TestRealmObject
{
    public partial IList<Person> Friends { get; }

    public partial int Age { get; set; }

    public partial IList<Person> Enemies { get; }

    public partial string? Name { get; set; }
}

public partial class OneNonListProperty : TestRealmObject
{
    public partial string? Name { get; set; }
}

public partial class OneListProperty : TestRealmObject
{
    public partial IList<Person> People { get; }
}
