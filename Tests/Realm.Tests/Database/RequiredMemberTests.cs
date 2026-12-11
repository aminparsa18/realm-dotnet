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

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RequiredMemberTests : RealmInstanceTest
{
    [Fact]
    public void RequiredMember_RoundTripsThroughRealm()
    {
        _realm.Write(() => _realm.Add(new RequiredMemberObject { Name = "Alice", Age = 30 }));

        var fromRealm = _realm.All<RequiredMemberObject>().Single();
        Assert.Equal("Alice", fromRealm.Name);
        Assert.Equal(30, fromRealm.Age);
        Assert.True(fromRealm.IsManaged);
    }

    [Fact]
    public void RequiredMember_CanBeQueriedAndUpdated()
    {
        _realm.Write(() =>
        {
            _realm.Add(new RequiredMemberObject { Name = "Alice", Age = 30 });
            _realm.Add(new RequiredMemberObject { Name = "Bob", Age = 40 });
        });

        var bob = _realm.All<RequiredMemberObject>().Single(o => o.Name == "Bob");
        _realm.Write(() => bob.Name = "Robert");

        Assert.Equal(new[] { "Alice", "Robert" }, _realm.All<RequiredMemberObject>().ToList().Select(o => o.Name).OrderBy(n => n));
    }

    [Fact]
    public void RequiredMember_RaisesPropertyChanged()
    {
        var obj = _realm.Write(() => _realm.Add(new RequiredMemberObject { Name = "Alice", Age = 30 }));
        var changed = new List<string?>();
        obj.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _realm.Write(() => obj.Name = "Alicia");
        _realm.Refresh();

        Assert.Contains("Name", changed);
    }

    [Fact]
    public void RequiredMember_UnmanagedObjectHasNoSideEffects()
    {
        var changed = new List<string?>();
        var obj = new RequiredMemberObject { Name = "Alice", Age = 30 };
        obj.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.Equal("Alice", obj.Name);
        Assert.Empty(changed);
    }
}

public partial class RequiredMemberObject : IRealmObject
{
    public required partial string Name { get; set; }

    public partial int Age { get; set; }
}
