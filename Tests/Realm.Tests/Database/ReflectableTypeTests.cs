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
using System.Reflection;
using System.Threading.Tasks;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class ReflectableTypeTests : RealmInstanceTest
{
    private const string DogName = "Sharo";
    private const string OwnerName = "Peter";

    [Fact]
    public void ReflectableGetRelatedObject_WhenObjectIsValid_ShouldReturnObject()
    {
        var owner = AddDogAndOwner();

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var topDogProperty = typeInfo.GetProperty(nameof(Owner.TopDog))!;
        var getter = topDogProperty.GetMethod!;

        var topDog = getter.Invoke(owner, null) as Dog;
        Assert.NotNull(topDog);
        Assert.Equal(DogName, topDog!.Name);
    }

    [Fact]
    public void ReflectablePropertyGetValue_WhenObjectIsValid_ShouldReturnObject()
    {
        var owner = AddDogAndOwner();

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var topDogProperty = typeInfo.GetProperty(nameof(Owner.TopDog))!;

        var topDog = topDogProperty.GetValue(owner, null) as Dog;
        Assert.NotNull(topDog);
        Assert.Equal(DogName, topDog!.Name);
    }

    [Fact]
    public void RegularGetRelatedObject_WhenObjectIsValid_ShouldReturnObject()
    {
        var owner = AddDogAndOwner();
        var topDog = owner.TopDog;
        Assert.NotNull(topDog);
        Assert.Equal(DogName, topDog!.Name);
    }

    [Fact]
    public void ReflectableGetRelatedObject_WhenObjectIsRemoved_ShouldReturnNull()
    {
        var owner = AddDogAndOwner();

        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var topDogProperty = typeInfo.GetProperty(nameof(Owner.TopDog))!;
        var getter = topDogProperty.GetMethod!;

        var topDog = getter.Invoke(owner, null);
        Assert.Null(topDog);
    }

    [Fact]
    public void ReflectablePropertyGetValue_WhenObjectIsRemoved_ShouldReturnNull()
    {
        var owner = AddDogAndOwner();

        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var topDogProperty = typeInfo.GetProperty(nameof(Owner.TopDog))!;

        var topDog = topDogProperty.GetValue(owner, null);
        Assert.Null(topDog);
    }

    [Fact]
    public void RegularGetRelatedObject_WhenObjectIsRemoved_ShouldThrow()
    {
        var owner = AddDogAndOwner();
        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        Assert.Throws<RealmInvalidObjectException>(() =>
        {
            var topDog = owner.TopDog;
        });
    }

    [Fact]
    public void ReflectableGetTopLevelProperty_WhenObjectIsValid_ShouldReturnValue()
    {
        var owner = AddDogAndOwner();

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var nameGetter = typeInfo.GetProperty(nameof(Owner.Name))!.GetMethod!;

        var name = nameGetter.Invoke(owner, null);
        Assert.Equal(OwnerName, name);
    }

    [Fact]
    public void RegularGetTopLevelProperty_WhenObjectIsValid_ShouldReturnValue()
    {
        var owner = AddDogAndOwner();
        Assert.Equal(OwnerName, owner.Name);
    }

    [Fact]
    public void ReflectableGetTopLevelProperty_WhenObjectIsRemoved_ShouldReturnDefault()
    {
        var owner = AddDogAndOwner();
        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var nameGetter = typeInfo.GetProperty(nameof(Owner.Name))!.GetMethod!;

        var name = nameGetter.Invoke(owner, null);
        Assert.Equal(default(string), name);
    }

    [Fact]
    public void RegularGetTopLevelProperty_WhenObjectIsRemoved_ShouldReturnDefault()
    {
        var owner = AddDogAndOwner();
        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        Assert.Throws<RealmInvalidObjectException>(() =>
        {
            var name = owner.Name;
        });
    }

    [Fact]
    public void ReflectableSetter_WhenObjectIsValid_ShouldSetValue()
    {
        var owner = AddDogAndOwner();
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var nameSetter = typeInfo.GetProperty(nameof(Owner.Name))!.SetMethod!;

        _realm.Write(() =>
        {
            nameSetter.Invoke(owner, new[] { "John" });
        });

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableSetter_WhenNotInTransaction_ShouldCreateTransactionAndCommit()
    {
        var owner = AddDogAndOwner();
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var nameSetter = typeInfo.GetProperty(nameof(Owner.Name))!.SetMethod!;

        nameSetter.Invoke(owner, new[] { "John" });

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableSetValue_WhenObjectIsValid_ShouldSetValue()
    {
        var owner = AddDogAndOwner();
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var pi = typeInfo.GetProperty(nameof(Owner.Name))!;

        _realm.Write(() =>
        {
            pi.SetValue(owner, "John");
        });

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableSetValue_WhenNotInTransaction_ShouldCreateTransactionAndCommit()
    {
        var owner = AddDogAndOwner();
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var pi = typeInfo.GetProperty(nameof(Owner.Name))!;

        pi.SetValue(owner, "John");

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableSetValue_IfSameValue_ShouldDoNothing()
    {
        var owner = AddDogAndOwner();
        var dog = owner.TopDog;
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();

        string? propertyChanged = null;

        owner.PropertyChanged += (sender, e) =>
        {
            propertyChanged = e.PropertyName;
        };

        var namePi = typeInfo.GetProperty(nameof(Owner.Name))!;
        namePi.SetValue(owner, OwnerName);
        _realm.Refresh();

        Assert.Null(propertyChanged);

        var dogPi = typeInfo.GetProperty(nameof(Owner.TopDog))!;
        dogPi.SetValue(owner, dog);
        _realm.Refresh();

        Assert.Null(propertyChanged);
    }

    [Fact]
    public void ReflectableSetValue_IfSameNullValue_ShouldDoNothing()
    {
        var owner = new Owner();

        _realm.Write(() =>
        {
            _realm.Add(owner);
        });

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();

        string? propertyChanged = null;

        owner.PropertyChanged += (sender, e) =>
        {
            propertyChanged = e.PropertyName;
        };

        var namePi = typeInfo.GetProperty(nameof(Owner.Name))!;
        namePi.SetValue(owner, null);
        _realm.Refresh();

        Assert.Null(propertyChanged);

        var dogPi = typeInfo.GetProperty(nameof(Owner.TopDog))!;
        dogPi.SetValue(owner, null);
        _realm.Refresh();

        Assert.Null(propertyChanged);
    }

    [Fact]
    public void Setter_WhenNotInTransaction_ShouldThrow()
    {
        var owner = AddDogAndOwner();
        var setter = owner.GetType().GetProperty(nameof(Owner.Name))!.SetMethod!;

        Assert.IsType<RealmInvalidTransactionException>(Assert.ThrowsAny<Exception>(() =>
        {
            setter.Invoke(owner, new[] { "John" });
        }).InnerException);
    }

    [Fact]
    public void Setter_WhenInTransaction_ShouldSetValue()
    {
        var owner = AddDogAndOwner();
        var setter = owner.GetType().GetProperty(nameof(Owner.Name))!.SetMethod!;

        _realm.Write(() =>
        {
            setter.Invoke(owner, new[] { "John" });
        });

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void SetValue_WhenNotInTransaction_ShouldThrow()
    {
        var owner = AddDogAndOwner();
        var pi = owner.GetType().GetProperty(nameof(Owner.Name))!;

        Assert.IsType<RealmInvalidTransactionException>(Assert.ThrowsAny<Exception>(() =>
        {
            pi.SetValue(owner, "John");
        }).InnerException);
    }

    [Fact]
    public void SetValue_WhenInTransaction_ShouldSetValue()
    {
        var owner = AddDogAndOwner();
        var pi = owner.GetType().GetProperty(nameof(Owner.Name))!;

        _realm.Write(() =>
        {
            pi.SetValue(owner, "John");
        });

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableSetter_WhenObjectIsInvalid_ShouldThrow()
    {
        var owner = AddDogAndOwner();
        _realm.Write(() =>
        {
            _realm.Remove(owner);
        });

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var nameSetter = typeInfo.GetProperty(nameof(Owner.Name))!.SetMethod!;

        Assert.IsType<RealmInvalidObjectException>(Assert.ThrowsAny<Exception>(() =>
        {
            _realm.Write(() =>
            {
                nameSetter.Invoke(owner, new[] { "John" });
            });
        }).InnerException);
    }

    [Fact]
    public void ReflectableSetter_WhenObjectIsStandalone_ShouldSetValue()
    {
        var owner = AddDogAndOwner(add: false);

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var pi = typeInfo.GetProperty(nameof(Owner.Name))!;

        pi.SetValue(owner, "John");

        Assert.Equal("John", owner.Name);
    }

    [Fact]
    public void ReflectableGetter_WhenObjectIsStandalone_ShouldGetValue()
    {
        var owner = AddDogAndOwner(add: false);

        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var pi = typeInfo.GetProperty(nameof(Owner.Name))!;

        var name = pi.GetValue(owner);

        Assert.Equal(OwnerName, name);
    }

    [Fact]
    public void ReflectableGetProperty_ShouldReturnSameAsDeclaredProperty()
    {
        var owner = AddDogAndOwner();
        var typeInfo = ((IReflectableType)owner).GetTypeInfo();
        var propName = typeInfo.GetProperty(nameof(Owner.Name))!;
        var declaredPropName = typeInfo.GetDeclaredProperty(nameof(Owner.Name));
        Assert.Equal(declaredPropName, propName);
    }

    // realm-dotnet#2957: the reflectable setter wraps a binding's set in realm.Write. Beginning that write delivers the
    // previous commit's notifications synchronously, so a two-way binding mid-update would see the stale value.
    [Fact]
    public void ReflectableSetter_WhenItOpensTheWrite_DoesNotRaiseStaleNotificationForThatPropertyDuringTheSet()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var owner = AddDogAndOwner();
            var setter = ((IReflectableType)owner).GetTypeInfo().GetProperty(nameof(Owner.Name))!.SetMethod!;

            var insideSet = false;
            var raisedInsideSet = new List<string?>();
            var raised = new List<string?>();
            owner.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Owner.Name))
                {
                    raised.Add(owner.Name);
                    if (insideSet)
                    {
                        raisedInsideSet.Add(owner.Name);
                    }
                }
            };

            setter.Invoke(owner, new[] { "1" });

            insideSet = true;
            setter.Invoke(owner, new[] { "2" });
            insideSet = false;

            Assert.Empty(raisedInsideSet);

            // The notification is posted, not dropped: it arrives after the set and reads the committed value.
            await TestHelpers.WaitForConditionAsync(() => raised.Count >= 2);
            Assert.All(raised, value => Assert.Equal("2", value));
            Assert.Equal("2", owner.Name);
        });
    }

    [Fact]
    public void ReflectableSetter_TwoWayBindingSetTwice_DoesNotLoop()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var owner = AddDogAndOwner();
            var setter = ((IReflectableType)owner).GetTypeInfo().GetProperty(nameof(Owner.Name))!.SetMethod!;

            // A two-way binding target that, like MAUI's BindableObject, queues re-entrant sets and drains them in a loop.
            const int maxPushes = 50;
            var pending = new Queue<string?>();
            var draining = false;
            string? target = null;
            var pushes = 0;

            void SetTarget(string? value)
            {
                pending.Enqueue(value);
                if (draining)
                {
                    return;
                }

                draining = true;
                try
                {
                    while (pending.Count > 0 && pushes < maxPushes)
                    {
                        var next = pending.Dequeue();
                        if (next == target)
                        {
                            continue;
                        }

                        target = next;
                        pushes++;
                        setter.Invoke(owner, new[] { next });
                    }
                }
                finally
                {
                    draining = false;
                }
            }

            owner.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Owner.Name))
                {
                    SetTarget(owner.Name);
                }
            };

            SetTarget("1");
            SetTarget("2");

            Assert.Equal(2, pushes);

            await TestHelpers.WaitForConditionAsync(() => owner.Name == "2" && target == "2");
            await Task.Delay(200);
            Assert.Equal(2, pushes);
            Assert.Equal("2", target);
            Assert.Equal("2", owner.Name);
        });
    }

    private Owner AddDogAndOwner(bool add = true)
    {
        var owner = new Owner
        {
            TopDog = new Dog
            {
                Name = DogName
            },
            Name = OwnerName
        };

        if (add)
        {
            _realm.Write(() =>
            {
                _realm.Add(owner);
            });
        }

        return owner;
    }
}
