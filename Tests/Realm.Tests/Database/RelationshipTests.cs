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
using Xunit;
using TestRealmObject = Realms.IRealmObject;

// NOTE some of the following data comes from Tim's data used in the Browser screenshot in the Mac app store
// unlike the Cocoa definitions, we use Pascal casing for properties
namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RelationshipTests : RealmInstanceTest
{
    protected override void CustomSetUp()
    {
        base.CustomSetUp();
        _realm.Write(() =>
        {
            var o1 = _realm.Add(new Owner { Name = "Tim" });

            var d1 = _realm.Add(new Dog
            {
                Name = "Bilbo Fleabaggins",
                Color = "Black"
            });

            o1.TopDog = d1;  // set a one-one relationship
            o1.ListOfDogs.Add(d1);

            var d2 = _realm.Add(new Dog
            {
                Name = "Earl Yippington III",
                Color = "White"
            });

            o1.ListOfDogs.Add(d2);

            // lonely people and dogs
            _realm.Add(new Owner
            {
                Name = "Dani" // the dog-less
            });

            _realm.Add(new Dog // will remain unassigned
            {
                Name = "Maggie Mongrel",
                Color = "Grey"
            });
        });
    }

    [Fact]
    public void TimHasATopDog()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        Assert.Equal("Bilbo Fleabaggins", tim.TopDog!.Name);
    }

    [Fact]
    public void TimHasTwoIterableDogs()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        var dogNames = new List<string?>();

        // using foreach here is deliberately testing that syntax
        foreach (var dog in tim.ListOfDogs)
        {
            dogNames.Add(dog.Name);
        }

        AssertEx.Equivalent(new[] { "Bilbo Fleabaggins", "Earl Yippington III" }, dogNames);
    }

    /// <summary>
    /// Check if ToList can be invoked on a related RealmResults.
    /// </summary>
    [Fact]
    public void TimHasTwoIterableDogsListed()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        var dogNames = new List<string?>();
        var dogList = tim.ListOfDogs.ToList();  // this used to crash - issue 299
        foreach (var dog in dogList)
        {
            dogNames.Add(dog.Name);
        }

        AssertEx.Equivalent(new[] { "Bilbo Fleabaggins", "Earl Yippington III" }, dogNames);
    }

    [Fact]
    public void TimsIterableDogsThrowExceptions()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        Assert.Throws<ArgumentNullException>(() => tim.ListOfDogs.CopyTo(null!, 0));
        var copiedDogs = new Dog[2];
        Assert.Throws<ArgumentOutOfRangeException>(() => tim.ListOfDogs.CopyTo(copiedDogs, -1));
        Assert.Throws<ArgumentException>(() => tim.ListOfDogs.CopyTo(copiedDogs, 1)); // insufficient room
    }

    [Fact]
    public void TimRetiredHisTopDog()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        using (var trans = _realm.BeginWrite())
        {
            tim.TopDog = null;
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().First(p => p.Name == "Tim");
        Assert.Null(tim2.TopDog);  // the dog departure was saved
    }

    [Fact]
    public void TimAddsADogLater()
    {
        var tim = _realm.All<Owner>().First(p => p.Name == "Tim");
        Assert.Equal(2, tim.ListOfDogs.Count);
        using (var trans = _realm.BeginWrite())
        {
            var dog3 = _realm.All<Dog>().Where(p => p.Name == "Maggie Mongrel").First();
            tim.ListOfDogs.Add(dog3);
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().First(p => p.Name == "Tim");
        Assert.Equal(3, tim2.ListOfDogs.Count);
        Assert.Equal("Maggie Mongrel", tim2.ListOfDogs[2].Name);
    }

    [Fact]
    public void TimAddsADogByInsert()
    {
        var tim = _realm.All<Owner>().Single(p => p.Name == "Tim");  // use Single for a change
        Assert.Equal(2, tim.ListOfDogs.Count);
        using (var trans = _realm.BeginWrite())
        {
            var dog3 = _realm.All<Dog>().First(p => p.Name == "Maggie Mongrel");
            tim.ListOfDogs.Insert(1, dog3);
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(3, tim2.ListOfDogs.Count);
        Assert.Equal("Maggie Mongrel", tim2.ListOfDogs[1].Name);
        Assert.Equal("Earl Yippington III", tim2.ListOfDogs[2].Name);
    }

    [Fact]
    public void TimLosesHisDogsByOrder()
    {
        var tim = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(2, tim.ListOfDogs.Count);
        using (var trans = _realm.BeginWrite())
        {
            tim.ListOfDogs.RemoveAt(0);
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(1, tim2.ListOfDogs.Count);
        Assert.Equal("Earl Yippington III", tim2.ListOfDogs[0].Name);
        using (var trans = _realm.BeginWrite())
        {
            tim.ListOfDogs.RemoveAt(0);
            trans.Commit();
        }

        var tim3 = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(0, tim2.ListOfDogs.Count);
        Assert.Equal(0, tim3.ListOfDogs.Count); // reloaded object has same empty related set
    }

    [Fact]
    public void TimLosesHisDogsInOneClear()
    {
        var tim = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(2, tim.ListOfDogs.Count);
        using (var trans = _realm.BeginWrite())
        {
            tim.ListOfDogs.Clear();
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(0, tim2.ListOfDogs.Count);
    }

    [Fact]
    public void TimLosesBilbo()
    {
        var bilbo = _realm.All<Dog>().First(p => p.Name == "Bilbo Fleabaggins");
        var tim = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(2, tim.ListOfDogs.Count);
        using (var trans = _realm.BeginWrite())
        {
            tim.ListOfDogs.Remove(bilbo);
            trans.Commit();
        }

        var tim2 = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Equal(1, tim2.ListOfDogs.Count);
        Assert.Equal("Earl Yippington III", tim2.ListOfDogs[0].Name);
    }

    [Fact]
    public void DaniHasNoTopDog()
    {
        var dani = _realm.All<Owner>().Where(p => p.Name == "Dani").First();
        Assert.Null(dani.TopDog);
    }

    [Fact]
    public void DaniHasNoDogs()
    {
        var dani = _realm.All<Owner>().Where(p => p.Name == "Dani").Single();
        Assert.Equal(0, dani.ListOfDogs.Count);  // ToMany relationships always return a _realmList
        var dogsIterated = 0;
        foreach (var d in dani.ListOfDogs)
        {
            dogsIterated++;
        }

        Assert.Equal(0, dogsIterated);
    }

    [Fact]
    public void TestExceptionsFromEmptyListOutOfRange()
    {
        var dani = _realm.All<Owner>().Where(p => p.Name == "Dani").First();
        Assert.Throws<ArgumentOutOfRangeException>(() => dani.ListOfDogs.RemoveAt(0));
        var bilbo = _realm.All<Dog>().Single(p => p.Name == "Bilbo Fleabaggins");
        Dog scratch;  // for assignment in following getters
        Assert.Throws<ArgumentOutOfRangeException>(() => dani.ListOfDogs.Insert(-1, bilbo));
        Assert.Throws<ArgumentOutOfRangeException>(() => dani.ListOfDogs.Insert(1, bilbo));
        Assert.Throws<ArgumentOutOfRangeException>(() => scratch = dani.ListOfDogs[0]);
    }

    [Fact]
    public void TestExceptionsFromIteratingEmptyList()
    {
        var dani = _realm.All<Owner>().Where(p => p.Name == "Dani").Single();
        var iter = dani.ListOfDogs.GetEnumerator();
        Assert.NotNull(iter);
        var movedOnToFirstItem = iter.MoveNext();
        Assert.False(movedOnToFirstItem);
        Dog currentDog;
        Assert.Throws<ArgumentOutOfRangeException>(() => currentDog = iter.Current);
    }

    [Fact]
    public void TestExceptionsFromTimsDogsOutOfRange()
    {
        var tim = _realm.All<Owner>().Single(p => p.Name == "Tim");
        Assert.Throws<ArgumentOutOfRangeException>(() => tim.ListOfDogs.RemoveAt(4));
        var bilbo = _realm.All<Dog>().Single(p => p.Name == "Bilbo Fleabaggins");
        Dog scratch;  // for assignment in following getters
        Assert.Throws<ArgumentOutOfRangeException>(() => tim.ListOfDogs.Insert(-1, bilbo));
        Assert.Throws<ArgumentOutOfRangeException>(() => tim.ListOfDogs.Insert(3, bilbo));
        Assert.Throws<ArgumentOutOfRangeException>(() => scratch = tim.ListOfDogs[99]);
    }

    [Fact]
    public void TestSettingStandAloneObjectToRelationship()
    {
        var owner = _realm.All<Owner>().First();
        var dog = new Dog { Name = "Astro" };

        using (var trans = _realm.BeginWrite())
        {
            owner.TopDog = dog;
            trans.Commit();
        }

        var dogAgain = _realm.All<Dog>().Single(d => d.Name == "Astro");
        Assert.NotNull(dogAgain);
        Assert.True(dog.IsManaged);
    }

    [Fact]
    public void TestAddingStandAloneObjectToToManyRelationship()
    {
        var owner = _realm.All<Owner>().First();
        var dog = new Dog { Name = "Astro" };

        using (var trans = _realm.BeginWrite())
        {
            owner.ListOfDogs.Add(dog);
            trans.Commit();
        }

        var dogAgain = _realm.All<Dog>().Single(d => d.Name == "Astro");
        Assert.NotNull(dogAgain);
        Assert.True(dog.IsManaged);
    }

    [Fact]
    public void TestManagingStandaloneTwoLevelRelationship()
    {
        var person = new Person
        {
            FullName = "Jack Thorne",
            Friends = // see NoteOnListInit above
            {
                new Person { FullName = "Christian Molehound" },
                new Person { FullName = "Frederick Van Whatnot" }
            }
        };

        Assert.True(person.Friends is List<Person>);

        using (var trans = _realm.BeginWrite())
        {
            _realm.Add(person);
            trans.Commit();
        }

        Assert.True(person.Friends is RealmList<Person>);
        AssertEx.Equivalent(new[] { "Jack", "Christian", "Frederick" }, _realm.All<Person>().ToList().Select(p => p.FirstName));
    }

    [Fact]
    public void TestManagingStandaloneThreeLevelRelationship()
    {
        var sally = new Person
        {
            FullName = "Sally",
            Friends = // see NoteOnListInit above
            {
                new Person { FullName = "Alice" },
                new Person
                {
                    FullName = "Joan",
                    Friends = // see NoteOnListInit above
                    {
                        new Person
                        {
                            FullName = "Krystal",
                            Friends = { new Person { FullName = "Sally" } } // Manages a second Sally
                        }
                    }
                }
            }
        };

        using (var trans = _realm.BeginWrite())
        {
            _realm.Add(sally); // top person Manages entire tree
            trans.Commit();
        }

        AssertEx.Equivalent(new[] { "Alice", "Joan", "Krystal", "Sally", "Sally" }, _realm.All<Person>().ToList().Select(p => p.FirstName));
    }

    [Fact]
    public void TestCircularRelationshipsFromStandaloneTwoStage()
    {
        var sally = new Person
        {
            FullName = "Sally",
            Friends =
            {
                new Person { FullName = "Alice" },
                new Person { FullName = "Joan" }
            }
        };
        var joanFriend = new Person
        {
            FullName = "Krystal",
            Friends = { sally }
        };

        using (var trans = _realm.BeginWrite())
        {
            _realm.Add(sally); // top person Manages entire tree
            sally.Friends[1].Friends.Add(joanFriend);

            trans.Commit();
        }

        AssertEx.Equivalent(new[] { "Alice", "Joan", "Krystal", "Sally" }, _realm.All<Person>().ToList().Select(p => p.FirstName));
    }

    [Fact]
    public void Backlinks_SanityCheck()
    {
        var tim = _realm.All<Owner>().Single(o => o.Name == "Tim");
        foreach (var dog in tim.ListOfDogs)
        {
            AssertEx.Equivalent(new[] { tim }, dog.Owners);
        }

        var dani = _realm.All<Owner>().Single(o => o.Name == "Dani");
        var maggie = _realm.All<Dog>().Single(d => d.Name == "Maggie Mongrel");
        Assert.Empty(maggie.Owners);

        _realm.Write(() => dani.ListOfDogs.Add(maggie));
        AssertEx.Equivalent(new[] { dani }, maggie.Owners);
    }

    [Fact]
    public void Backlinks_WhenTargetsDifferentClass_ShouldReturnOnlyRelatedData()
    {
        var john = new Owner
        {
            Name = "John"
        };

        var doggy = new Dog
        {
            Name = "Doggy"
        };

        _realm.Write(() =>
        {
            _realm.Add(doggy);
            _realm.Add(john);
        });

        // We check both Count() and FirstOrDefault() due to a bug we had with queries
        Assert.Equal(0, doggy.Owners.Count());
        Assert.Null(doggy.Owners.FirstOrDefault());

        var sally = new Owner
        {
            Name = "Sally"
        };

        _realm.Write(() =>
        {
            _realm.Add(sally);

            john.ListOfDogs.Add(doggy);
        });

        Assert.Equal(1, doggy.Owners.Count());
        Assert.Equal(john, doggy.Owners.Single());

        _realm.Write(() =>
        {
            sally.ListOfDogs.Add(doggy);
        });

        Assert.Equal(2, doggy.Owners.Count());

        var alphabeticalOwners = doggy.Owners.OrderBy(o => o.Name);
        var reverseAlphabeticalOwners = doggy.Owners.OrderByDescending(o => o.Name);

        Assert.Equal(john, alphabeticalOwners.ElementAt(0));
        Assert.Equal(john, reverseAlphabeticalOwners.ElementAt(1));

        Assert.Equal(sally, reverseAlphabeticalOwners.ElementAt(0));
        Assert.Equal(sally, alphabeticalOwners.ElementAt(1));
    }

    [Fact]
    public void Backlinks_WhenTargetsSameClass_ShouldReturnOnlyRelatedData()
    {
        var child1 = new RecursiveBacklinksObject
        {
            Id = 1
        };

        var parent = new RecursiveBacklinksObject
        {
            Id = 100
        };

        _realm.Write(() =>
        {
            _realm.Add(child1);
            _realm.Add(parent);
        });

        Assert.Equal(0, parent.Children.Count());
        Assert.Null(parent.Children.FirstOrDefault());

        var child2 = new RecursiveBacklinksObject
        {
            Id = 2
        };

        _realm.Write(() =>
        {
            _realm.Add(child2);

            child1.Parent = parent;
        });

        Assert.Equal(1, parent.Children.Count());
        Assert.Equal(child1, parent.Children.Single());

        _realm.Write(() =>
        {
            child2.Parent = parent;
        });

        var orderedChildren = parent.Children.OrderBy(o => o.Id);
        var reverseOrderedChildren = parent.Children.OrderByDescending(o => o.Id);

        Assert.Equal(child1, orderedChildren.ElementAt(0));
        Assert.Equal(child1, reverseOrderedChildren.ElementAt(1));

        Assert.Equal(child2, reverseOrderedChildren.ElementAt(0));
        Assert.Equal(child2, orderedChildren.ElementAt(1));
    }

    [Fact]
    public void GetBacklinkCount_WhenUnmanaged_ReturnsZero()
    {
        var owner = new Owner
        {
            TopDog = new Dog(),
        };

        owner.ListOfDogs.Add(new Dog());
        Assert.Equal(0, owner.BacklinksCount);
        Assert.Equal(0, owner.TopDog.BacklinksCount);
        Assert.Equal(0, owner.ListOfDogs[0].BacklinksCount);
    }

    [Fact]
    public void GetBacklinkCount_WhenReferredByList()
    {
        var doggo = new Dog();
        _realm.Write(() => _realm.Add(doggo));

        // Nobody refers to doggo yet
        Assert.Equal(0, doggo.BacklinksCount);

        var firstOwner = new Owner();
        firstOwner.ListOfDogs.Add(doggo);
        _realm.Write(() => _realm.Add(firstOwner));

        // Just firstOwner
        Assert.Equal(1, doggo.BacklinksCount);

        var secondOwner = new Owner();
        secondOwner.ListOfDogs.Add(doggo);
        _realm.Write(() => _realm.Add(secondOwner));

        // firstOwner and secondOwner
        Assert.Equal(2, doggo.BacklinksCount);

        _realm.Write(() => _realm.Remove(secondOwner));

        // Just firstOwner
        Assert.Equal(1, doggo.BacklinksCount);

        _realm.Write(() => firstOwner.ListOfDogs.Remove(doggo));

        // Nobody refers to doggo anymore
        Assert.Equal(0, doggo.BacklinksCount);
    }

    [Fact]
    public void GetBacklinkCount_WhenReferredByObject()
    {
        var doggo = new Dog();
        _realm.Write(() => _realm.Add(doggo));

        // Nobody refers to doggo yet
        Assert.Equal(0, doggo.BacklinksCount);

        var firstOwner = new Owner
        {
            TopDog = doggo
        };
        _realm.Write(() => _realm.Add(firstOwner));

        // Just firstOwner
        Assert.Equal(1, doggo.BacklinksCount);

        var secondOwner = new Owner
        {
            TopDog = doggo
        };
        _realm.Write(() => _realm.Add(secondOwner));

        // firstOwner and secondOwner
        Assert.Equal(2, doggo.BacklinksCount);

        _realm.Write(() => _realm.Remove(secondOwner));

        // Just firstOwner
        Assert.Equal(1, doggo.BacklinksCount);

        _realm.Write(() => firstOwner.TopDog = null);

        // Nobody refers to doggo anymore
        Assert.Equal(0, doggo.BacklinksCount);
    }

    [Fact]
    public void GetBacklinkCount_WhenReferredByObjectAndList()
    {
        var doggo = new Dog();
        _realm.Write(() => _realm.Add(doggo));

        // Nobody refers to doggo yet
        Assert.Equal(0, doggo.BacklinksCount);

        var firstOwner = new Owner
        {
            TopDog = doggo
        };
        firstOwner.ListOfDogs.Add(doggo);

        _realm.Write(() => _realm.Add(firstOwner));

        // FirstOwner via TopDog and Dogs
        Assert.Equal(2, doggo.BacklinksCount);

        var secondOwner = new Owner
        {
            TopDog = doggo
        };
        _realm.Write(() => _realm.Add(secondOwner));

        // firstOwner via TopDog and Dogs and secondOwner via TopDog
        Assert.Equal(3, doggo.BacklinksCount);

        _realm.Write(() => secondOwner.ListOfDogs.Add(doggo));

        // firstOwner via TopDog and Dogs and secondOwner via TopDog and Dogs
        Assert.Equal(4, doggo.BacklinksCount);

        _realm.Write(() => _realm.Remove(firstOwner));

        // secondOwner via TopDog and Dogs
        Assert.Equal(2, doggo.BacklinksCount);

        _realm.Write(() => secondOwner.TopDog = null);

        // secondOwner via Dogs
        Assert.Equal(1, doggo.BacklinksCount);

        _realm.Write(() => secondOwner.ListOfDogs.Clear());

        // Nobody refers to doggo anymore
        Assert.Equal(0, doggo.BacklinksCount);
    }

    [Fact]
    public void GetBacklinkCount_WhenReferredByDifferentObjectTypes()
    {
        var doggo = new Dog();
        _realm.Write(() => _realm.Add(doggo));

        // Nobody refers to doggo yet
        Assert.Equal(0, doggo.BacklinksCount);

        var owner = new Owner
        {
            TopDog = doggo
        };
        owner.ListOfDogs.Add(doggo);

        _realm.Write(() => _realm.Add(owner));

        // owner via TopDog and Dogs
        Assert.Equal(2, doggo.BacklinksCount);

        var walker = new Walker
        {
            TopDog = doggo
        };
        _realm.Write(() => _realm.Add(walker));

        // owner via TopDog and Dogs and walker via TopDog
        Assert.Equal(3, doggo.BacklinksCount);

        _realm.Write(() => walker.ListOfDogs.Add(doggo));

        // owner via TopDog and Dogs and walker via TopDog and Dogs
        Assert.Equal(4, doggo.BacklinksCount);

        _realm.Write(() => _realm.Remove(owner));

        // walker via TopDog and Dogs
        Assert.Equal(2, doggo.BacklinksCount);

        _realm.Write(() => walker.TopDog = null);

        // walker via Dogs
        Assert.Equal(1, doggo.BacklinksCount);

        _realm.Write(() => walker.ListOfDogs.Clear());

        // Nobody refers to doggo anymore
        Assert.Equal(0, doggo.BacklinksCount);
    }

    #region DeleteRelated

    // from http://stackoverflow.com/questions/37819634/best-method-to-remove-managed-child-lists-one-to-many-parent-child-relationsh
    // shows a workaround for our lack of cascading delete
    [Fact]
    public void TestDeleteChildren()
    {
        // Arrange - setup some hierarchies
        _realm.Write(() =>
        {
            for (var pid = 1; pid <= 4; ++pid)
            {
                var p = _realm.Add(new Product
                {
                    Id = pid,
                    Name = $"Product {pid}"
                });

                for (var rid = 1; rid <= 5; ++rid)
                {
                    var r = _realm.Add(new Report
                    {
                        Id = rid + (pid * 1000),
                        Ref = $"Report {pid}:{rid}"
                    });

                    p.Reports.Add(r);
                }
            }
        });

        var delId = 1;
        var delP = _realm.All<Product>().First(p => p.Id == delId);
        Assert.NotNull(delP);
        Assert.Equal(5, delP.Reports.Count);

        _realm.Write(() =>
        {
            // use ToList to get static list so can remove items
            foreach (var r in delP.Reports.ToList())
            {
                _realm.Remove(r); // removes from the _realm, and updates delP.Reports so can't just iterate that
            }
        });

        Assert.Equal(0, delP.Reports.Count);
    }

    #endregion
}

public partial class Product : TestRealmObject
{
    public partial int Id { get; set; }

    public partial string? Name { get; set; }

    public partial string? Date { get; set; }

    public partial IList<Report> Reports { get; } // child objects
}

public partial class Report : TestRealmObject
{
    public partial int Id { get; set; }

    public partial string? Ref { get; set; }

    public partial string? Date { get; set; }

    public partial Product? Parent { get; set; } // Parent object reference
}
