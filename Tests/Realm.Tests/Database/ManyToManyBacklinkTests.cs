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
using System.Collections.Generic;
using System.Linq;
using Realms.Schema;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Backlinks through list, set and dictionary links, including the many-to-many
/// User/ShoppingList scenario from realm-dotnet#2504.
/// </summary>
[Preserve(AllMembers = true)]
public class ManyToManyBacklinkTests : RealmInstanceTest
{
    public enum LinkKind
    {
        List,
        Set,
        Dictionary,
    }

    private static string KeyFor(ShoppingList list) => $"key-{list.Name}";

    private static void Link(User user, ShoppingList list, LinkKind kind)
    {
        switch (kind)
        {
            case LinkKind.List:
                user.ShoppingLists.Add(list);
                break;
            case LinkKind.Set:
                user.SharedLists.Add(list);
                break;
            case LinkKind.Dictionary:
                user.ListsByCategory[KeyFor(list)] = list;
                break;
        }
    }

    private static void Unlink(User user, ShoppingList list, LinkKind kind)
    {
        var removed = kind switch
        {
            LinkKind.List => user.ShoppingLists.Remove(list),
            LinkKind.Set => user.SharedLists.Remove(list),
            LinkKind.Dictionary => user.ListsByCategory.Remove(KeyFor(list)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        Assert.True(removed);
    }

    private static int LinkCount(User user, LinkKind kind) => kind switch
    {
        LinkKind.List => user.ShoppingLists.Count,
        LinkKind.Set => user.SharedLists.Count,
        LinkKind.Dictionary => user.ListsByCategory.Count,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static IQueryable<User> BacklinkQuery(ShoppingList list, LinkKind kind) => kind switch
    {
        LinkKind.List => list.Owners,
        LinkKind.Set => list.SharedWith,
        LinkKind.Dictionary => list.CategorizedBy,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static User[] Backlinks(ShoppingList list, LinkKind kind) => BacklinkQuery(list, kind).ToArray();

    private (User Ann, User Bob, ShoppingList Groceries, ShoppingList Hardware) AddFixture()
    {
        return _realm.Write(() => (
            _realm.Add(new User { Name = "Ann" }),
            _realm.Add(new User { Name = "Bob" }),
            _realm.Add(new ShoppingList { Name = "Groceries" }),
            _realm.Add(new ShoppingList { Name = "Hardware" })));
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_ReflectAdds(LinkKind kind)
    {
        var (ann, _, groceries, hardware) = AddFixture();

        Assert.Empty(Backlinks(groceries, kind));
        Assert.Equal(0, groceries.BacklinksCount);

        _realm.Write(() => Link(ann, groceries, kind));

        Assert.Equal(new[] { ann }, Backlinks(groceries, kind));
        Assert.Equal(1, groceries.BacklinksCount);
        Assert.Empty(Backlinks(hardware, kind));
        Assert.Equal(0, hardware.BacklinksCount);
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_ReflectRemovalsFromCollection(LinkKind kind)
    {
        var (ann, bob, groceries, _) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(bob, groceries, kind);
        });

        Assert.Equal(2, groceries.BacklinksCount);

        _realm.Write(() => Unlink(ann, groceries, kind));

        Assert.Equal(new[] { bob }, Backlinks(groceries, kind));
        Assert.Equal(1, groceries.BacklinksCount);

        _realm.Write(() => Unlink(bob, groceries, kind));

        Assert.Empty(Backlinks(groceries, kind));
        Assert.Equal(0, groceries.BacklinksCount);
    }

    [Fact]
    public void Backlinks_Dictionary_ReflectValueReplacedWithNull()
    {
        var (ann, _, groceries, _) = AddFixture();

        _realm.Write(() => Link(ann, groceries, LinkKind.Dictionary));
        Assert.Equal(1, groceries.BacklinksCount);

        _realm.Write(() => ann.ListsByCategory[KeyFor(groceries)] = null);

        Assert.Empty(Backlinks(groceries, LinkKind.Dictionary));
        Assert.Equal(0, groceries.BacklinksCount);
        Assert.True(ann.ListsByCategory.ContainsKey(KeyFor(groceries)));
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_TargetLinkedFromTwoParents_ShowsBothOwners(LinkKind kind)
    {
        var (ann, bob, groceries, hardware) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(ann, hardware, kind);
            Link(bob, groceries, kind);
        });

        AssertEx.Equivalent(new[] { ann, bob }, Backlinks(groceries, kind));
        Assert.Equal(2, groceries.BacklinksCount);

        Assert.Equal(new[] { ann }, Backlinks(hardware, kind));
        Assert.Equal(1, hardware.BacklinksCount);
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_WhenParentIsDeleted_RemovesItFromBacklinks(LinkKind kind)
    {
        var (ann, bob, groceries, hardware) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(ann, hardware, kind);
            Link(bob, groceries, kind);
        });

        _realm.Write(() => _realm.Remove(ann));

        Assert.Equal(new[] { bob }, Backlinks(groceries, kind));
        Assert.Equal(1, groceries.BacklinksCount);
        Assert.Empty(Backlinks(hardware, kind));
        Assert.Equal(0, hardware.BacklinksCount);
        Assert.Equal(2, _realm.All<ShoppingList>().Count());
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    public void Backlinks_WhenTargetIsDeleted_RemovesItFromParents(LinkKind kind)
    {
        var (ann, bob, groceries, hardware) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(ann, hardware, kind);
            Link(bob, groceries, kind);
        });

        _realm.Write(() => _realm.Remove(groceries));

        Assert.Equal(1, LinkCount(ann, kind));
        Assert.Equal(0, LinkCount(bob, kind));
        Assert.True(kind == LinkKind.List ? ann.ShoppingLists.Contains(hardware) : ann.SharedLists.Contains(hardware));

        Assert.Equal(new[] { ann }, Backlinks(hardware, kind));
        Assert.Equal(1, hardware.BacklinksCount);
        Assert.Equal(2, _realm.All<User>().Count());
    }

    [Fact]
    public void Backlinks_Dictionary_WhenTargetIsDeleted_KeepsKeyWithNullValue()
    {
        var (ann, bob, groceries, hardware) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, LinkKind.Dictionary);
            Link(ann, hardware, LinkKind.Dictionary);
            Link(bob, groceries, LinkKind.Dictionary);
        });

        var groceriesKey = KeyFor(groceries);
        _realm.Write(() => _realm.Remove(groceries));

        // A dictionary keeps the key of a deleted object and maps it to null.
        Assert.Equal(2, ann.ListsByCategory.Count);
        Assert.Null(ann.ListsByCategory[groceriesKey]);
        Assert.Equal(hardware, ann.ListsByCategory[KeyFor(hardware)]);
        Assert.Equal(1, bob.ListsByCategory.Count);
        Assert.Null(bob.ListsByCategory[groceriesKey]);

        Assert.Equal(new[] { ann }, Backlinks(hardware, LinkKind.Dictionary));
        Assert.Equal(1, hardware.BacklinksCount);
        Assert.Equal(2, _realm.All<User>().Count());
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_ComposeWithLinq(LinkKind kind)
    {
        var (ann, bob, groceries, _) = AddFixture();
        var carl = _realm.Write(() => _realm.Add(new User { Name = "Carl" }));

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(bob, groceries, kind);
            Link(carl, groceries, kind);
        });

        var owners = BacklinkQuery(groceries, kind);

        Assert.Equal(3, owners.Count());
        Assert.Equal(2, owners.Count(u => u.Name != "Bob"));
        Assert.Equal(new[] { ann, carl }, owners.Where(u => u.Name != "Bob").OrderBy(u => u.Name).ToArray());
        Assert.Equal(bob, owners.Single(u => u.Name == "Bob"));
        Assert.Equal(2, owners.Where(u => u.Name != "Carl").OrderByDescending(u => u.Name).Count());
        Assert.Empty(owners.Where(u => u.Name == "Nobody"));
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_MatchDynamicApi(LinkKind kind)
    {
        var (ann, bob, groceries, _) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(bob, groceries, kind);
        });

        var sourceProperty = kind switch
        {
            LinkKind.List => nameof(User.ShoppingLists),
            LinkKind.Set => nameof(User.SharedLists),
            _ => nameof(User.ListsByCategory),
        };
        var backlinkProperty = kind switch
        {
            LinkKind.List => nameof(ShoppingList.Owners),
            LinkKind.Set => nameof(ShoppingList.SharedWith),
            _ => nameof(ShoppingList.CategorizedBy),
        };

        var fromType = groceries.DynamicApi.GetBacklinksFromType(nameof(User), sourceProperty).ToArray().Cast<User>();
        var byName = groceries.DynamicApi.GetBacklinks(backlinkProperty).ToArray().Cast<User>();

        AssertEx.Equivalent(new[] { ann, bob }, fromType);
        AssertEx.Equivalent(new[] { ann, bob }, byName);
    }

    [Theory]
    [InlineData(LinkKind.List, "Owners.Name == 'Ann'")]
    [InlineData(LinkKind.Set, "SharedWith.Name == 'Ann'")]
    [InlineData(LinkKind.Dictionary, "CategorizedBy.Name == 'Ann'")]
    [InlineData(LinkKind.Dictionary, "@links.User.ListsByCategory.Name == 'Ann'")]
    public void Backlinks_CanBeQueriedFromTargetSide(LinkKind kind, string predicate)
    {
        var (ann, bob, groceries, hardware) = AddFixture();

        _realm.Write(() =>
        {
            Link(ann, groceries, kind);
            Link(ann, hardware, kind);
            Link(bob, groceries, kind);
        });

        var annsLists = _realm.All<ShoppingList>().Filter(predicate).OrderBy(l => l.Name).ToArray();
        Assert.Equal(new[] { groceries, hardware }, annsLists);
    }

    [Theory]
    [InlineData(LinkKind.List)]
    [InlineData(LinkKind.Set)]
    [InlineData(LinkKind.Dictionary)]
    public void Backlinks_SubscribeForNotifications_FiresWhenParentLinksTarget(LinkKind kind)
    {
        var (ann, bob, groceries, _) = AddFixture();
        var changes = new List<ChangeSet?>();

        using var token = BacklinkQuery(groceries, kind).SubscribeForNotifications((_, c) => changes.Add(c));

        _realm.Refresh();
        Assert.Single(changes);
        Assert.Null(changes[0]);

        _realm.Write(() => Link(ann, groceries, kind));
        _realm.Refresh();

        Assert.Equal(2, changes.Count);
        Assert.Equal(new[] { 0 }, changes[1]!.InsertedIndices);

        _realm.Write(() => Link(bob, groceries, kind));
        _realm.Refresh();

        Assert.Equal(3, changes.Count);
        Assert.Equal(new[] { 1 }, changes[2]!.InsertedIndices);

        _realm.Write(() => Unlink(ann, groceries, kind));
        _realm.Refresh();

        Assert.Equal(4, changes.Count);
        Assert.Equal(new[] { 0 }, changes[3]!.DeletedIndices);
    }

    // The many-to-many scenario from realm-dotnet#2504: users own several shopping lists and a shopping
    // list is owned by several users, both linked through User.ShoppingLists.
    [Fact]
    public void ManyToMany_UsersAndShoppingLists_ThroughList()
    {
        var (ann, bob, groceries, hardware) = AddFixture();
        var party = _realm.Write(() => _realm.Add(new ShoppingList { Name = "Party" }));

        _realm.Write(() =>
        {
            ann.ShoppingLists.Add(groceries);
            ann.ShoppingLists.Add(hardware);
            bob.ShoppingLists.Add(groceries);
            bob.ShoppingLists.Add(party);
        });

        // Forward: each user's lists.
        Assert.Equal(new[] { groceries, hardware }, ann.ShoppingLists);
        Assert.Equal(new[] { groceries, party }, bob.ShoppingLists);

        // Inverse: each list's owners.
        AssertEx.Equivalent(new[] { ann, bob }, groceries.Owners.ToArray());
        Assert.Equal(new[] { ann }, hardware.Owners.ToArray());
        Assert.Equal(new[] { bob }, party.Owners.ToArray());

        // Lists shared by more than one user, queried through the backlink.
        var shared = _realm.All<ShoppingList>().Filter("Owners.@count > 1").ToArray();
        Assert.Equal(new[] { groceries }, shared);

        // Users who share a list with Ann.
        var annsListIds = ann.ShoppingLists.ToArray().Select(l => l.Id).ToHashSet();
        var coOwners = annsListIds
            .SelectMany(id => _realm.Find<ShoppingList>(id)!.Owners.ToArray())
            .Where(u => u.Id != ann.Id)
            .Distinct()
            .ToArray();
        Assert.Equal(new[] { bob }, coOwners);

        // Removing Bob updates every list he owned.
        _realm.Write(() => _realm.Remove(bob));

        Assert.Equal(new[] { ann }, groceries.Owners.ToArray());
        Assert.Empty(party.Owners);
        Assert.Equal(0, party.BacklinksCount);
    }

    // A backlink to a dictionary declared in a schema built by hand (no generated models) works
    // like a list or set backlink.
    [Fact]
    public void Backlinks_DeclaredInManualSchema_WorkThroughDictionary()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new RealmSchema.Builder
            {
                new ObjectSchema.Builder("DictUser")
                {
                    Property.Primitive("Name", RealmValueType.String, isNullable: true),
                    Property.ObjectDictionary("Lists", "DictList"),
                },
                new ObjectSchema.Builder("DictList")
                {
                    Property.Primitive("Name", RealmValueType.String, isNullable: true),
                    Property.Backlinks("Owners", "DictUser", "Lists"),
                },
            }
        };

        using var realm = GetRealm(config);

        var list = realm.Write(() =>
        {
            var target = (IRealmObject)realm.DynamicApi.CreateObject("DictList");
            target.DynamicApi.Set("Name", "Groceries");

            foreach (var name in new[] { "Ann", "Bob" })
            {
                var user = realm.DynamicApi.CreateObject("DictUser");
                user.DynamicApi.Set("Name", name);
                user.DynamicApi.GetDictionary<IRealmObject>("Lists").Add("groceries", target);
            }

            return target;
        });

        var owners = list.DynamicApi.GetBacklinks("Owners");
        AssertEx.Equivalent(new[] { "Ann", "Bob" }, owners.ToArray().Select(o => o.DynamicApi.Get<string>("Name")));
        Assert.Equal(2, list.BacklinksCount);

        realm.Write(() => realm.DynamicApi.All("DictUser").Filter("Name == 'Ann'").Single().DynamicApi.GetDictionary<IRealmObject>("Lists").Remove("groceries"));

        Assert.Equal(new[] { "Bob" }, owners.ToArray().Select(o => o.DynamicApi.Get<string>("Name")));
        Assert.Equal(1, realm.DynamicApi.All("DictList").Filter("Owners.Name == 'Bob'").Count());
    }
}
