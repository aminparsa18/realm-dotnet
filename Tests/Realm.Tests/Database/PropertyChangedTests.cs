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
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class PropertyChangedTests : RealmInstanceTest
{
    [Fact]
    public void UnmanagedObject()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            string? notifiedPropertyName = null;
            var person = new Person();

            var handler = new PropertyChangedEventHandler((sender, e) =>
            {
                notifiedPropertyName = e.PropertyName;
            });
            person.PropertyChanged += handler;

            // Subscribed - should trigger
            person.FirstName = "Peter";
            await Task.Yield();
            Assert.Equal(nameof(Person.FirstName), notifiedPropertyName);

            notifiedPropertyName = null;
            person.PropertyChanged -= handler;

            // Unsubscribed - should not trigger
            person.FirstName = "George";
            await Task.Yield();
            Assert.Null(notifiedPropertyName);
        });
    }

    [Fact]
    public void UnmanagedObject_AfterAdd_ShouldContinueTriggering()
    {
        var notifications = 0;
        var person = new Person();

        person.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(Person.FirstName))
            {
                notifications++;
            }
        };

        person.FirstName = "Peter";

        _realm.Refresh();
        Assert.Equal(1, notifications);

        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        _realm.Refresh();
        Assert.Equal(1, notifications);

        _realm.Write(() =>
        {
            person.FirstName = "George";
        });

        _realm.Refresh();
        Assert.Equal(2, notifications);
    }

    [Fact]
    public void ManagedObject_WhenSameInstanceChanged()
    {
        TestHelpers.RunAsyncTest(() =>
        {
            return TestManagedAsync((person, name) =>
            {
                _realm.Write(() =>
                {
                    person.FirstName = name;
                });
                return Task.CompletedTask;
            });
        });
    }

    [Fact]
    public void ManagedObject_WhenAnotherInstanceChanged()
    {
        TestHelpers.RunAsyncTest(() =>
        {
            return TestManagedAsync((_, name) =>
            {
                _realm.Write(() =>
                {
                    var otherPersonInstance = _realm.All<Person>().First();
                    otherPersonInstance.FirstName = name;
                });
                return Task.CompletedTask;
            });
        });
    }

    [Fact]
    public void ManagedObject_WhenAnotherThreadInstanceChanged()
    {
        TestHelpers.RunAsyncTest(() =>
        {
            return TestManagedAsync(async (_, name) =>
            {
                await Task.Run(() =>
                {
                    using var bgRealm = GetRealm(_realm.Config);
                    bgRealm.Write(() =>
                    {
                        var otherPersonInstance = bgRealm.All<Person>().First();
                        otherPersonInstance.FirstName = name;
                    });
                });
            });
        });
    }

    [Fact]
    public void ManagedObject_WhenSameInstanceTransactionRollback()
    {
        TestManagedRollback((person, name) =>
        {
            person.FirstName = name;
        }, _realm.BeginWrite);
    }

    [Fact]
    public void ManagedObject_WhenAnotherInstaceTransactionRollback()
    {
        TestManagedRollback((_, name) =>
        {
            var otherInstance = _realm.All<Person>().First();
            otherInstance.FirstName = name;
        }, _realm.BeginWrite);
    }

    [Fact]
    public void ManagedObject_WhenAnotherThreadInstanceTransactionRollback()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var notifiedPropertyNames = new List<string?>();
            var person = new Person();
            _realm.Write(() =>
            {
                _realm.Add(person);
            });

            person.PropertyChanged += (sender, e) =>
            {
                notifiedPropertyNames.Add(e.PropertyName);
            };

            await Task.Run(() =>
            {
                using var otherRealm = GetRealm(_realm.Config);
                using var transaction = otherRealm.BeginWrite();

                var otherInstance = otherRealm.All<Person>().First();
                otherInstance.FirstName = "Peter";

                Assert.Empty(notifiedPropertyNames);

                transaction.Rollback();
            });

            _realm.Refresh();
            Assert.Empty(notifiedPropertyNames);
        });
    }

    [Fact]
    public void ManagedObject_MultipleProperties()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        person.PropertyChanged += (sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            person.FirstName = "Peter";
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            person.LastName = "Smith";
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName), nameof(Person.LastName) }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            person.Score = 3.5f;
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName), nameof(Person.LastName), nameof(Person.Score) }, notifiedPropertyNames);
    }

    // Collection mutations are reported by the collection's own CollectionChanged. They must not also raise the parent's
    // PropertyChanged, otherwise a view bound to the collection through the parent resets instead of animating
    // the item changes (realm-dotnet#3115).
    private (List<string?> Parent, List<NotifyCollectionChangedAction> Collection) RunCollectionScenario(
        Func<CollectionParent, object> collection, Action<CollectionParent> setup, Action<CollectionParent> mutate)
    {
        var parent = new CollectionParent();
        _realm.Write(() =>
        {
            _realm.Add(parent);
            setup(parent);
        });
        _realm.Refresh();

        var parentEvents = new List<string?>();
        var collectionEvents = new List<NotifyCollectionChangedAction>();
        parent.PropertyChanged += (_, e) => parentEvents.Add(e.PropertyName);
        ((INotifyCollectionChanged)collection(parent)).CollectionChanged += (_, e) => collectionEvents.Add(e.Action);

        _realm.Write(() => mutate(parent));
        _realm.Refresh();
        return (parentEvents, collectionEvents);
    }

    private void AssertCollectionOnly(NotifyCollectionChangedAction expected, Func<CollectionParent, object> collection,
        Action<CollectionParent> setup, Action<CollectionParent> mutate)
    {
        var (parentEvents, collectionEvents) = RunCollectionScenario(collection, setup, mutate);
        Assert.Empty(parentEvents);
        Assert.Equal(new[] { expected }, collectionEvents);
    }

    private static IntPropertyObject NewObj(int i) => new() { Int = i };

    [Fact]
    public void ListMutations_DoNotRaiseParentPropertyChanged()
    {
        const NotifyCollectionChangedAction Add = NotifyCollectionChangedAction.Add;
        const NotifyCollectionChangedAction Remove = NotifyCollectionChangedAction.Remove;
        const NotifyCollectionChangedAction Reset = NotifyCollectionChangedAction.Reset;
        const NotifyCollectionChangedAction Replace = NotifyCollectionChangedAction.Replace;
        const NotifyCollectionChangedAction Move = NotifyCollectionChangedAction.Move;

        AssertCollectionOnly(Add, p => p.Ints, p => p.Ints.Add(1), p => p.Ints.Add(2));
        AssertCollectionOnly(Remove, p => p.Ints, p => p.Ints.Add(1), p => p.Ints.RemoveAt(0));
        AssertCollectionOnly(Reset, p => p.Ints, p => p.Ints.Add(1), p => p.Ints.Clear());
        AssertCollectionOnly(Replace, p => p.Ints, p => p.Ints.Add(1), p => p.Ints[0] = 5);
        AssertCollectionOnly(Move, p => p.Ints, p => { p.Ints.Add(1); p.Ints.Add(2); }, p => p.Ints.Move(0, 1));

        AssertCollectionOnly(Add, p => p.Objects, p => p.Objects.Add(NewObj(1)), p => p.Objects.Add(NewObj(2)));
        AssertCollectionOnly(Remove, p => p.Objects, p => p.Objects.Add(NewObj(1)), p => p.Objects.RemoveAt(0));
        AssertCollectionOnly(Reset, p => p.Objects, p => p.Objects.Add(NewObj(1)), p => p.Objects.Clear());
        AssertCollectionOnly(Replace, p => p.Objects, p => p.Objects.Add(NewObj(1)), p => p.Objects[0] = NewObj(9));
        AssertCollectionOnly(Move, p => p.Objects, p => { p.Objects.Add(NewObj(1)); p.Objects.Add(NewObj(2)); }, p => p.Objects.Move(0, 1));
    }

    [Fact]
    public void SetMutations_DoNotRaiseParentPropertyChanged()
    {
        AssertCollectionOnly(NotifyCollectionChangedAction.Add, p => p.IntSet, p => p.IntSet.Add(1), p => p.IntSet.Add(2));
        AssertCollectionOnly(NotifyCollectionChangedAction.Remove, p => p.IntSet, p => p.IntSet.Add(1), p => p.IntSet.Remove(1));
        AssertCollectionOnly(NotifyCollectionChangedAction.Reset, p => p.IntSet, p => p.IntSet.Add(1), p => p.IntSet.Clear());

        AssertCollectionOnly(NotifyCollectionChangedAction.Add, p => p.ObjectSet, p => p.ObjectSet.Add(NewObj(1)), p => p.ObjectSet.Add(NewObj(2)));
        AssertCollectionOnly(NotifyCollectionChangedAction.Remove, p => p.ObjectSet, p => p.ObjectSet.Add(NewObj(1)), p => p.ObjectSet.Remove(p.ObjectSet.First()));
        AssertCollectionOnly(NotifyCollectionChangedAction.Reset, p => p.ObjectSet, p => p.ObjectSet.Add(NewObj(1)), p => p.ObjectSet.Clear());
    }

    [Fact]
    public void DictionaryMutations_DoNotRaiseParentPropertyChanged()
    {
        AssertCollectionOnly(NotifyCollectionChangedAction.Add, p => p.IntDict, p => p.IntDict["a"] = 1, p => p.IntDict["b"] = 2);
        AssertCollectionOnly(NotifyCollectionChangedAction.Remove, p => p.IntDict, p => p.IntDict["a"] = 1, p => p.IntDict.Remove("a"));
        AssertCollectionOnly(NotifyCollectionChangedAction.Reset, p => p.IntDict, p => p.IntDict["a"] = 1, p => p.IntDict.Clear());
        AssertCollectionOnly(NotifyCollectionChangedAction.Replace, p => p.IntDict, p => p.IntDict["a"] = 1, p => p.IntDict["a"] = 5);

        AssertCollectionOnly(NotifyCollectionChangedAction.Add, p => p.ObjectDict, p => p.ObjectDict["a"] = NewObj(1), p => p.ObjectDict["b"] = NewObj(2));
        AssertCollectionOnly(NotifyCollectionChangedAction.Remove, p => p.ObjectDict, p => p.ObjectDict["a"] = NewObj(1), p => p.ObjectDict.Remove("a"));
        AssertCollectionOnly(NotifyCollectionChangedAction.Reset, p => p.ObjectDict, p => p.ObjectDict["a"] = NewObj(1), p => p.ObjectDict.Clear());
        AssertCollectionOnly(NotifyCollectionChangedAction.Replace, p => p.ObjectDict, p => p.ObjectDict["a"] = NewObj(1), p => p.ObjectDict["a"] = NewObj(9));
    }

    [Fact]
    public void ModifyingContainedObject_RaisesNeitherParentNorCollectionChanged()
    {
        var (listParent, listCollection) = RunCollectionScenario(p => p.Objects, p => p.Objects.Add(NewObj(1)), p => p.Objects[0].Int = 7);
        Assert.Empty(listParent);
        Assert.Empty(listCollection);

        var (setParent, setCollection) = RunCollectionScenario(p => p.ObjectSet, p => p.ObjectSet.Add(NewObj(1)), p => p.ObjectSet.First().Int = 7);
        Assert.Empty(setParent);
        Assert.Empty(setCollection);

        var (dictParent, dictCollection) = RunCollectionScenario(p => p.ObjectDict, p => p.ObjectDict["a"] = NewObj(1), p => p.ObjectDict["a"]!.Int = 7);
        Assert.Empty(dictParent);
        Assert.Empty(dictCollection);
    }

    [Fact]
    public void AddingItemsToChildCollection_RaisesNoParentPropertyChanged()
    {
        // The scenario from realm-dotnet#3115: a view bound to Objects through the parent must not see the parent
        // report a change for every item added, as that makes it redraw instead of animating the changes.
        var parent = new CollectionParent();
        _realm.Write(() => _realm.Add(parent));

        var parentEvents = 0;
        var collectionEvents = 0;
        parent.PropertyChanged += (_, _) => parentEvents++;
        ((INotifyCollectionChanged)parent.Objects).CollectionChanged += (_, _) => collectionEvents++;

        for (var i = 0; i < 3; i++)
        {
            _realm.Write(() => parent.Objects.Add(NewObj(i)));
            _realm.Refresh();
        }

        Assert.Equal(0, parentEvents);
        Assert.Equal(3, collectionEvents);
    }

    [Fact]
    public void NonCollectionPropertyChanges_StillRaiseParentPropertyChanged()
    {
        var (nameParent, _) = RunCollectionScenario(p => p.Ints, p => { }, p => p.Name = "x");
        Assert.Equal(new[] { nameof(CollectionParent.Name) }, nameParent);

        var (linkParent, _) = RunCollectionScenario(p => p.Ints, p => p.Link = NewObj(1), p => p.Link = NewObj(2));
        Assert.Equal(new[] { nameof(CollectionParent.Link) }, linkParent);
    }

    [Fact]
    public void RealmValueHoldingCollection_RaisesParentPropertyChanged()
    {
        // Documents current behavior: unlike list/set/dictionary properties, a RealmValue property that holds a collection
        // does raise the parent's PropertyChanged, both for in-place changes and for assigning a new collection.
        var (addParent, addCollection) = RunCollectionScenario(
            p => p.Value.AsList(),
            p => p.Value = RealmValue.List(new List<RealmValue> { 1 }),
            p => p.Value.AsList().Add(2));
        Assert.Equal(new[] { nameof(CollectionParent.Value) }, addParent);
        Assert.Equal(new[] { NotifyCollectionChangedAction.Add }, addCollection);

        var (dictParent, dictCollection) = RunCollectionScenario(
            p => p.Value.AsDictionary(),
            p => p.Value = RealmValue.Dictionary(new Dictionary<string, RealmValue> { ["a"] = 1 }),
            p => p.Value.AsDictionary()["b"] = 2);
        Assert.Equal(new[] { nameof(CollectionParent.Value) }, dictParent);
        Assert.Equal(new[] { NotifyCollectionChangedAction.Add }, dictCollection);

        var (assignParent, _) = RunCollectionScenario(
            p => p.Value.AsList(),
            p => p.Value = RealmValue.List(new List<RealmValue> { 1 }),
            p => p.Value = RealmValue.List(new List<RealmValue> { 3 }));
        Assert.Equal(new[] { nameof(CollectionParent.Value) }, assignParent);
    }

    [Fact]
    public void MultipleManagedObjects()
    {
        var firstNotifiedPropertyNames = new List<string?>();
        var secondNotifiedPropertyNames = new List<string?>();
        var first = new Person();
        var second = new Person();
        _realm.Write(() =>
        {
            _realm.Add(first);
            _realm.Add(second);
        });

        first.PropertyChanged += (sender, e) =>
        {
            firstNotifiedPropertyNames.Add(e.PropertyName);
        };

        second.PropertyChanged += (sender, e) =>
        {
            secondNotifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            first.IsAmbivalent = true;
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.IsAmbivalent) }, firstNotifiedPropertyNames);
        Assert.Empty(secondNotifiedPropertyNames);

        _realm.Write(() =>
        {
            second.Latitude = 4.6;
            second.Longitude = 5.6;
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.IsAmbivalent) }, firstNotifiedPropertyNames);
        AssertEx.Equivalent(new[] { nameof(Person.Latitude), nameof(Person.Longitude) }, secondNotifiedPropertyNames);
    }

    [Fact]
    public void ManagedObject_AfterSubscribe_CanRemove()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        person.PropertyChanged += (sender, e) =>
        {
            Assert.Equal(person, sender);
            notifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            person.FirstName = "Peter";
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

        _realm.Write(() =>
        {
            _realm.Remove(person);
        });

        Assert.Equal(0, _realm.All<Person>().Count());
    }

    [Fact]
    public void ManagedObject_MultipleSubscribers()
    {
        var subscriber1Properties = new List<string?>();
        var subscriber2Properties = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var handler1 = new PropertyChangedEventHandler((sender, e) =>
        {
            Assert.Equal(person, sender);
            subscriber1Properties.Add(e.PropertyName);
        });
        person.PropertyChanged += handler1;

        person.PropertyChanged += (sender, e) =>
        {
            Assert.Equal(person, sender);
            subscriber2Properties.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            person.Birthday = new DateTimeOffset(1985, 1, 5, 8, 2, 3, TimeSpan.FromHours(3));
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.Birthday) }, subscriber1Properties);
        AssertEx.Equivalent(new[] { nameof(Person.Birthday) }, subscriber2Properties);

        person.PropertyChanged -= handler1;

        _realm.Write(() =>
        {
            person.IsInteresting = true;
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.Birthday) }, subscriber1Properties);
        AssertEx.Equivalent(new[] { nameof(Person.Birthday), nameof(Person.IsInteresting) }, subscriber2Properties);
    }

    [Fact]
    public void ManagedObject_WhenMappedTo_ShouldUsePropertyName()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        person.PropertyChanged += (sender, e) =>
        {
            Assert.Equal(person, sender);
            notifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            person.Email = "peter@gmail.com";
        });

        _realm.Refresh();
        AssertEx.Equivalent(new[] { "Email_" }, notifiedPropertyNames);
    }

    [Fact]
    public void UnmanagedObject_WhenMappedTo_ShouldUsePropertyName()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();

        person.PropertyChanged += (sender, e) =>
        {
            Assert.Equal(person, sender);
            notifiedPropertyNames.Add(e.PropertyName);
        };

        person.Email = "peter@gmail.com";

        AssertEx.Equivalent(new[] { "Email_" }, notifiedPropertyNames);
    }

    [Fact]
    public void ManagedObject_WhenHandleIsReleased_ShouldNotReceiveNotifications()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var notifiedPropertyNames = new List<string?>();
            await TestHelpers.EnsureObjectsAreCollected(() =>
            {
                var person = _realm.Write(() => _realm.Add(new Person()));

                person.PropertyChanged += (sender, e) =>
                {
                    notifiedPropertyNames.Add(e.PropertyName);
                };

                _realm.Write(() => person.FirstName = "Peter");

                // Sanity check
                _realm.Refresh();
                AssertEx.Equivalent(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

                notifiedPropertyNames.Clear();

                return new[] { person };
            });

            _realm.Write(() =>
            {
                var peter = _realm.All<Person>().Single();
                Assert.Equal("Peter", peter.FirstName);
                peter.FirstName = "George";
            });

            // person was garbage collected, so we should not be notified and no exception should be thrown.
            _realm.Refresh();
            Assert.Empty(notifiedPropertyNames);
        });
    }

    [Fact]
    public void ManagedObject_WhenChanged_CallsOnPropertyChanged()
    {
        var item = new AgedObject
        {
            Birthday = DateTimeOffset.UtcNow.AddYears(-5)
        };

        _realm.Write(() => _realm.Add(item));

        var notifiedPropertyNames = new List<string?>();
        item.PropertyChanged += (sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            item.Birthday = DateTimeOffset.UtcNow.AddYears(-6);
        });

        _realm.Refresh();

        AssertEx.Equivalent(new[] { nameof(AgedObject.Birthday), nameof(AgedObject.Age) }, notifiedPropertyNames);
    }

    [Fact]
    public void ManagedObject_WhenChangedOnAnotherThread_CallsOnPropertyChanged()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var item = new AgedObject
            {
                Birthday = DateTimeOffset.UtcNow.AddYears(-5)
            };

            _realm.Write(() => _realm.Add(item));

            var notifiedPropertyNames = new List<string?>();
            item.PropertyChanged += (sender, e) =>
            {
                notifiedPropertyNames.Add(e.PropertyName);
            };

            await Task.Run(() =>
            {
                using var bgRealm = GetRealm(_realm.Config);
                bgRealm.Write(() =>
                {
                    var otherThreadInstance = bgRealm.All<AgedObject>().Single();
                    otherThreadInstance.Birthday = DateTimeOffset.UtcNow.AddYears(-6);
                });
            });

            _realm.Refresh();

            AssertEx.Equivalent(new[] { nameof(AgedObject.Birthday), nameof(AgedObject.Age) }, notifiedPropertyNames);
        });
    }

    [Fact]
    public void UnmanagedObject_WhenChanged_CallsOnPropertyChanged()
    {
        var item = new AgedObject
        {
            Birthday = DateTimeOffset.UtcNow.AddYears(-5)
        };

        var notifiedPropertyNames = new List<string?>();
        item.PropertyChanged += (sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        };

        item.Birthday = DateTimeOffset.UtcNow.AddYears(-6);

        AssertEx.Equivalent(new[] { nameof(AgedObject.Birthday), nameof(AgedObject.Age) }, notifiedPropertyNames);
    }

    [Fact]
    public void ManagedObject_WhenSubscribedDuringTransaction_AfterCommit_ShouldGetNotifications()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        _realm.Write(() =>
        {
            person.PropertyChanged += handler;
            person.FirstName = "Peter";
        });

        _realm.Refresh();

        // We miss notifications from this transaction because we're subscribing after the
        // transaction has been committed.
        Assert.Empty(notifiedPropertyNames);

        _realm.Write(() =>
        {
            person.FirstName = "John";
        });

        _realm.Refresh();

        // We should get subsequent notifications.
        Assert.Equal(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

        person.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenSubscribedDuringTransaction_AfterRollback_ShouldGetNotifications()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        using (var transaction = _realm.BeginWrite())
        {
            person.PropertyChanged += handler;
            person.FirstName = "Peter";
            transaction.Rollback();
        }

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);

        _realm.Write(() =>
        {
            person.FirstName = "John";
        });

        _realm.Refresh();

        // We should get subsequent notifications.
        Assert.Equal(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);
        person.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenSubscribedDuringCreation_AfterCommit_ShouldReceiveNotifications()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        _realm.Write(() =>
        {
            _realm.Add(person);
            person.PropertyChanged += handler;
        });

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);

        _realm.Write(() =>
        {
            person.FirstName = "John";
        });

        _realm.Refresh();
        Assert.Equal(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);
        person.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenSubscribedDuringCreation_AfterRollback_ShouldNotThrow()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        using (var transaction = _realm.BeginWrite())
        {
            _realm.Add(person);
            person.FirstName = "John";
            person.PropertyChanged += handler;

            transaction.Rollback();
        }

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);
        person.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenSubscribedDuringDeletion_AfterCommit_ShouldNotThrow()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        _realm.Write(() =>
        {
            person.PropertyChanged += handler;
            person.FirstName = "John";
            _realm.Remove(person);
        });

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);
        person.PropertyChanged -= handler;
    }

    [Fact(Skip = "After remove + rollback, the object handle is invalid - https://github.com/realm/realm-dotnet/issues/1332")]
    public void ManagedObject_WhenSubscribedDuringDeletion_AfterRollback_ShouldReceiveNotifications()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        using (var transaction = _realm.BeginWrite())
        {
            person.PropertyChanged += handler;
            person.FirstName = "John";
            _realm.Remove(person);
            transaction.Rollback();
        }

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);

        _realm.Write(() => person.FirstName = "John");

        _realm.Refresh();
        Assert.Equal(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

        person.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenPropertyIsAfterBacklinks()
    {
        var notifiedPropertyNames = new List<string?>();
        var obj = new BacklinkObject
        {
            AfterBacklinks = "a",
            BeforeBacklinks = "a"
        };
        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });

        obj.PropertyChanged += handler;

        _realm.Write(() =>
        {
            obj.BeforeBacklinks = "b";
            obj.AfterBacklinks = "b";
        });

        _realm.Refresh();

        var expected = new[]
        {
            nameof(BacklinkObject.BeforeBacklinks),
            nameof(BacklinkObject.AfterBacklinks)
        };
        AssertEx.Equivalent(expected, notifiedPropertyNames);
        obj.PropertyChanged -= handler;
    }

    [Fact]
    public void ManagedObject_WhenDeleted_NotifiesIsValidChanged()
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        person.PropertyChanged += (sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        };

        _realm.Write(() =>
        {
            _realm.Remove(person);
        });

        _realm.Refresh();

        Assert.Equal(1, notifiedPropertyNames.Count);
        Assert.Equal(nameof(IRealmObjectBase.IsValid), notifiedPropertyNames[0]);
        Assert.False(person.IsValid);
    }

    private async Task TestManagedAsync(Func<Person, string?, Task> writeFirstNameAction)
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });
        var handler = new PropertyChangedEventHandler((sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        });
        person.PropertyChanged += handler;

        // Subscribed - regular set should trigger
        await writeFirstNameAction(person, "Peter");

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName) }, notifiedPropertyNames);

        // Subscribed - setting the same value for the property should trigger again
        // This is different from .NET's usual behavior, but is a limitation due to the fact that we don't
        // check the previous value of the property before setting it.
        await writeFirstNameAction(person, "Peter");

        _realm.Refresh();
        AssertEx.Equivalent(new[] { nameof(Person.FirstName), nameof(Person.FirstName) }, notifiedPropertyNames);

        notifiedPropertyNames.Clear();
        person.PropertyChanged -= handler;

        // Unsubscribed - should not trigger
        await writeFirstNameAction(person, "George");

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);
    }

    private void TestManagedRollback(Action<Person, string?> writeFirstNameAction, Func<Transaction> transactionFactory)
    {
        var notifiedPropertyNames = new List<string?>();
        var person = new Person();
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        person.PropertyChanged += (sender, e) =>
        {
            notifiedPropertyNames.Add(e.PropertyName);
        };

        using (var transaction = transactionFactory())
        {
            writeFirstNameAction(person, "Peter");

            Assert.Empty(notifiedPropertyNames);
            transaction.Rollback();
        }

        _realm.Refresh();
        Assert.Empty(notifiedPropertyNames);
    }
}

public partial class BacklinkObject : TestRealmObject
{
    public partial string? BeforeBacklinks { get; set; }

    [Backlink(nameof(SomeClass.BacklinkObject))]
    public partial IQueryable<SomeClass> Links { get; }

    public partial string? AfterBacklinks { get; set; }
}

public partial class SomeClass : TestRealmObject
{
    public partial BacklinkObject? BacklinkObject { get; set; }
}

public partial class AgedObject : TestRealmObject
{
    public partial DateTimeOffset Birthday { get; set; }

    public int Age
    {
        get
        {
            var now = DateTimeOffset.UtcNow;
            var age = now.Year - Birthday.Year;
            if (Birthday.AddYears(age) > now)
            {
                age--;
            }

            return age;
        }
    }

    partial void OnPropertyChanged(string? propertyName)
    {
        if (propertyName == nameof(Birthday))
        {
            RaisePropertyChanged(nameof(Age));
        }
    }
}

public partial class CollectionParent : TestRealmObject
{
    public partial string? Name { get; set; }

    public partial IntPropertyObject? Link { get; set; }

    public partial IList<int> Ints { get; }

    public partial IList<IntPropertyObject> Objects { get; }

    public partial ISet<int> IntSet { get; }

    public partial ISet<IntPropertyObject> ObjectSet { get; }

    public partial IDictionary<string, int> IntDict { get; }

    public partial IDictionary<string, IntPropertyObject?> ObjectDict { get; }

    public partial RealmValue Value { get; set; }
}
