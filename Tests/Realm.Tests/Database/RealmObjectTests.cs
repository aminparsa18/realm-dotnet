////////////////////////////////////////////////////////////////////////////
//
// Copyright 2017 Realm Inc.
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
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Serialization;
using MongoDB.Bson;
using Realms.Exceptions;
using Realms.Helpers;
using Realms.Schema;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RealmObjectTests : RealmInstanceTest
{
    [Fact]
    public void Realm_Add_InvokesOnManaged()
    {
        var obj = new OnManagedTestClass
        {
            Id = 1
        };

        Assert.Equal(0, obj.OnManagedCalled);

        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        Assert.Equal(1, obj.OnManagedCalled);

        var updatedObj = new OnManagedTestClass
        {
            Id = 1
        };

        Assert.Equal(0, updatedObj.OnManagedCalled);

        _realm.Write(() =>
        {
            _realm.Add(updatedObj, update: true);
        });

        Assert.Equal(1, updatedObj.OnManagedCalled);
    }

    [Fact]
    public void RealmObject_SetRelatedObject_InvokesOnManaged()
    {
        var first = new OnManagedTestClass
        {
            Id = 1
        };

        _realm.Write(() =>
        {
            _realm.Add(first);
        });

        var second = new OnManagedTestClass
        {
            Id = 2
        };

        Assert.Equal(0, second.OnManagedCalled);

        _realm.Write(() =>
        {
            first.RelatedObject = second;
        });

        Assert.Equal(1, second.OnManagedCalled);
        Assert.Equal(1, first.RelatedObject!.OnManagedCalled);
    }

    [Fact]
    public void RealmObject_AddToRelatedList_InvokesOnManaged()
    {
        var first = new OnManagedTestClass
        {
            Id = 1
        };

        _realm.Write(() =>
        {
            _realm.Add(first);
        });

        var second = new OnManagedTestClass
        {
            Id = 2
        };

        Assert.Equal(0, second.OnManagedCalled);

        _realm.Write(() =>
        {
            first.RelatedCollection.Add(second);
        });

        Assert.Equal(1, second.OnManagedCalled);
        Assert.Equal(1, first.RelatedCollection[0].OnManagedCalled);
    }

    [Fact]
    public void RealmObject_ObjectSchema_ReturnsValueWhenManagedAndUnmanaged()
    {
        var person = new Person();

        Assert.NotNull(person.ObjectSchema);
        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        Assert.NotNull(person.ObjectSchema);

        Assert.True(person.ObjectSchema!.TryFindProperty(nameof(Person.FirstName), out var property));
        Assert.Equal(PropertyType.NullableString, property.Type);
    }

    [Fact]
    public void Realm_Find_InvokesOnManaged()
    {
        _realm.Write(() =>
        {
            _realm.Add(new OnManagedTestClass
            {
                Id = 1
            });
        });

        var obj = _realm.Find<OnManagedTestClass>(1)!;
        Assert.Equal(1, obj.OnManagedCalled);
    }

    [Fact]
    public void RealmResults_InvokesOnManaged()
    {
        _realm.Write(() =>
        {
            _realm.Add(new OnManagedTestClass
            {
                Id = 1
            });

            _realm.Add(new OnManagedTestClass
            {
                Id = 2
            });
        });

        foreach (var obj in _realm.All<OnManagedTestClass>())
        {
            Assert.Equal(1, obj.OnManagedCalled);
        }

        var elementAt = _realm.All<OnManagedTestClass>().ElementAt(0);

        Assert.Equal(1, elementAt.OnManagedCalled);

        var first = _realm.All<OnManagedTestClass>().First(o => o.Id == 2);

        Assert.Equal(1, first.OnManagedCalled);
    }

    [Fact]
    public void RealmObjectEqualsCheck_WhenDeleted_ReturnsFalse()
    {
        var george = new Person { FirstName = "George" };
        var peter = new Person { FirstName = "Peter" };
        _realm.Write(() =>
        {
            _realm.Add(george);
            _realm.Add(peter);
        });

        Assert.NotEqual(peter, george);

        _realm.Write(() => _realm.Remove(george));

        Assert.NotEqual(peter, george);
        Assert.NotEqual(george, peter);
    }

    [Fact]
    public void RealmObject_GetHashCode_ChangesAfterAddingToRealm()
    {
        var objA = new RequiredPrimaryKeyStringObject { Id = "a" };

        var unmanagedHash = objA.GetHashCode();

        Assert.True(objA.GetHashCode() == unmanagedHash, "The hash code of an unmanaged object should be stable");

        _realm.Write(() =>
        {
            _realm.Add(objA);
        });

        var managedHash = objA.GetHashCode();

        Assert.True(unmanagedHash != managedHash, "The hash code should change after the object is managed");
        Assert.True(objA.GetHashCode() == managedHash, "The hash code of a managed object should be stable");
    }

    [Fact]
    public void RealmObject_GetHashCode_IsDifferentForDifferentObjects()
    {
        var objA = new RequiredPrimaryKeyStringObject { Id = "a" };
        var objB = new RequiredPrimaryKeyStringObject { Id = "b" };

        Assert.True(objB.GetHashCode() != objA.GetHashCode(), "Different unmanaged objects should have different hash codes");

        _realm.Write(() =>
        {
            _realm.Add(objA);
            _realm.Add(objB);
        });

        Assert.True(objA.GetHashCode() != objB.GetHashCode(), "Different managed objects should have different hashes");
    }

    [Fact]
    public void RealmObject_GetHashCode_IsSameForEqualManagedObjects()
    {
        var obj = _realm.Write(() =>
        {
            return _realm.Add(new RequiredPrimaryKeyStringObject { Id = "a" });
        });

        var objAgain = _realm.Find<RequiredPrimaryKeyStringObject>("a")!;

        Assert.True(objAgain.GetHashCode() == obj.GetHashCode(), "The hash code of multiple managed objects pointing to the same row should be the same");
        Assert.Equal(obj, objAgain);
    }

    [Fact]
    public void RealmObject_GetHashCode_RemainsStableAfterDeletion()
    {
        var obj = _realm.Write(() =>
        {
            return _realm.Add(new RequiredPrimaryKeyStringObject { Id = "a" });
        });

        var managedHash = obj.GetHashCode();

        var objAgain = _realm.Find<RequiredPrimaryKeyStringObject>("a")!;

        _realm.Write(() =>
        {
            _realm.Remove(obj);
        });

        Assert.True(obj.GetHashCode() == managedHash, "Object that was just deleted shouldn't change its hash code");
        Assert.True(objAgain.GetHashCode() == managedHash, "Object that didn't hash its hash code and its row got deleted should still have the same hash code");
    }

    [Theory]
    [Combinatorial]
    public void RealmObject_WhenSerialized_WithMongoDBBson_ShouldSkipBaseProperties([Values(true, false)] bool managed)
    {
        TestSerialization(managed, obj => SerializationHelper.ToNativeJson(obj));
    }

    [Theory]
    [Combinatorial]
    public void RealmObject_WhenSerialized_Xml_ShouldSkipBaseProperties([Values(true, false)] bool managed)
    {
        TestSerialization(managed, obj =>
        {
            var serializer = new XmlSerializer(typeof(SerializedObject));
            using var stream = new MemoryStream();
            serializer.Serialize(stream, obj);
            return Encoding.UTF8.GetString(stream.ToArray());
        });
    }


    [Theory]
    [Combinatorial]
    public void RealmObject_WhenSerialized_NewtonsoftJson_ShouldSkipBaseProperties([Values(true, false)] bool managed)
    {
        TestSerialization(managed, obj => Newtonsoft.Json.JsonConvert.SerializeObject(obj), expectCollections: true);
    }


    private void TestSerialization(bool managed, Func<SerializedObject, string> serializationFunction, bool expectCollections = false)
    {
        var obj = new SerializedObject
        {
            IntValue = 123,
            Name = "abc"
        };

        obj.List.Add("list item");
        obj.Set.Add("set item");
        obj.Dict["foo"] = 987;

        if (managed)
        {
            _realm.Write(() => _realm.Add(obj));
        }

        var text = serializationFunction(obj);

        var realmTypes = new[] { typeof(IRealmObjectBase), typeof(RealmList<string>), typeof(RealmSet<string>), typeof(RealmDictionary<int>) };

        foreach (var field in realmTypes.SelectMany(t => t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)))
        {
            Assert.DoesNotContain(field.Name, text, StringComparison.Ordinal);
        }

        foreach (var prop in realmTypes.SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)))
        {
            Assert.DoesNotContain(prop.Name, text, StringComparison.Ordinal);
        }

        Assert.Contains(nameof(SerializedObject.IntValue), text, StringComparison.Ordinal);
        Assert.Contains(nameof(SerializedObject.Name), text, StringComparison.Ordinal);
        Assert.Contains(obj.Name, text, StringComparison.Ordinal);
        Assert.Contains(obj.IntValue.ToString(), text, StringComparison.Ordinal);

        if (expectCollections)
        {
            Assert.Contains(nameof(SerializedObject.Set), text, StringComparison.Ordinal);
            Assert.Contains(nameof(SerializedObject.Dict), text, StringComparison.Ordinal);
            Assert.Contains(nameof(SerializedObject.List), text, StringComparison.Ordinal);

            Assert.Contains(obj.Set.Single(), text, StringComparison.Ordinal);
            Assert.Contains(obj.List.Single(), text, StringComparison.Ordinal);
            Assert.Contains(obj.Dict.Keys.Single(), text, StringComparison.Ordinal);
            Assert.Contains(obj.Dict.Values.Single().ToString(), text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void FrozenObject_GetsGarbageCollected()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            await TestHelpers.EnsureObjectsAreCollected(() =>
            {
                using var realm = Realm.GetInstance(_configuration);
                var owner = realm.Write(() =>
                {
                    return realm.Add(new Owner());
                });

                var frozenOwner = owner.Freeze();
                var frozenRealm = frozenOwner.Realm!;

                return new object[] { frozenOwner, frozenRealm };
            });

            // This will throw on Windows if the Realm object wasn't really GC-ed and its Realm - closed
            Realm.DeleteRealm(_configuration);
        });
    }

    [Fact]
    public void RealmObject_Freeze_WhenObjectIsUnmanaged_Throws()
    {
        var owner = new Owner();
        Assert.Throws<RealmException>(() => Freeze(owner));
    }

    [Fact]
    public void RealmObject_Freeze_WhenFrozen_ReturnsSameInstance()
    {
        var obj = new Owner();
        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        var frozenObj = Freeze(obj);
        Assert.False(ReferenceEquals(frozenObj, obj));

        var deepFrozenObj = Freeze(frozenObj);
        Assert.True(ReferenceEquals(frozenObj, deepFrozenObj));
    }

    [Fact]
    public void RealmObject_Freeze_DoesntModifyOriginal()
    {
        var obj = new Owner();
        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        var frozenObj = Freeze(obj);
        Assert.True(frozenObj.IsFrozen);
        Assert.True(frozenObj.IsValid);
        Assert.False(obj.IsFrozen);
        Assert.True(obj.IsValid);
    }

    [Fact]
    public void RealmObject_WhenFrozen_FailsToSubscribeToNotifications()
    {
        var obj = new Owner();
        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        var frozenObj = Freeze(obj);

        Assert.Throws<RealmFrozenException>(() => frozenObj.PropertyChanged += (_, __) => { });
    }

    [Fact]
    public void FrozenObject_DoesntChange()
    {
        var livePeter = new Owner
        {
            Name = "Peter",
            TopDog = new Dog
            {
                Name = "Doggo"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(livePeter);
        });

        var frozenPeter = Freeze(livePeter);

        Assert.Equal("Peter", frozenPeter.Name);

        _realm.Write(() =>
        {
            livePeter.Name = "Peter II";
            livePeter.TopDog.Name = "Dogsimus";
        });

        Assert.Equal("Peter", frozenPeter.Name);
        Assert.Equal("Doggo", frozenPeter.TopDog!.Name);

        var frozenPeter2 = Freeze(livePeter);

        _realm.Write(() =>
        {
            livePeter.Name = "Peter III";
            livePeter.TopDog.Name = "Doggosaurus";
        });

        Assert.Equal("Peter", frozenPeter.Name);
        Assert.Equal("Doggo", frozenPeter.TopDog.Name);

        Assert.Equal("Peter II", frozenPeter2.Name);
        Assert.Equal("Dogsimus", frozenPeter2.TopDog!.Name);
    }

    [Fact]
    public void FrozenObject_DoesntGetDeleted()
    {
        var frozenPeter = Freeze(_realm.Write(() =>
        {
            return _realm.Add(new Owner
            {
                Name = "Peter"
            });
        }));

        _realm.Write(() =>
        {
            _realm.RemoveAll<Owner>();
        });

        Assert.Empty(_realm.All<Owner>());
        Assert.True(frozenPeter.IsValid);
        Assert.Equal("Peter", frozenPeter.Name);
    }

    [Fact]
    public void RealmObject_Equals_WhenOtherIsNull_ReturnsFalse()
    {
        var obj = new Person();
        Assert.False(obj.Equals(null));

        _realm.Write(() =>
        {
            _realm.Add(obj!);
        });

        Assert.False(obj!.Equals(null));
    }

    [Fact]
    public void RealmObject_InitializedFields_GetCorrectValues()
    {
        // This test ensures we only run the initialization instructions of Realm Object fields once.
        // i.e. where we have a class that has an ID field that gets incremented every time a new class
        // instance is created by incrementing an external variable and assigning it to the Id field.
        //
        // class FieldObject { Id: Generator.Id() } where Generator.Id = () => _currentId++;
        //
        // It could be that because of i.e. copying over initialization commands to the accessor
        // but not removing from the original constructor, the initialization of the field
        // would get repeated, thus leading to the _currentId being incremented twice.
        var obj0 = new InitializedFieldObject();
        var obj1 = new InitializedFieldObject();
        var obj2 = new InitializedFieldObject();

        Assert.Equal(0, obj0.Id);
        Assert.Equal(1, obj1.Id);
        Assert.Equal(2, obj2.Id);
    }

    [Fact]
    public void RealmObject_EqualsInvalidObject_WhenValid_ReturnsFalse()
    {
        var obj = new Person();
        Assert.True(obj.IsValid);
        Assert.False(obj.Equals(InvalidObject.Instance));

        _realm.Write(() =>
        {
            _realm.Add(obj);
        });

        Assert.True(obj.IsValid);
        Assert.False(obj.Equals(InvalidObject.Instance));
    }

    [Fact]
    public void RealmObject_EqualsInvalidObject_WhenInvalid_ReturnsTrue()
    {
        var obj = _realm.Write(() =>
        {
            return _realm.Add(new Person());
        });

        Assert.True(obj.IsValid);
        Assert.False(obj.Equals(InvalidObject.Instance));

        _realm.Write(() =>
        {
            _realm.Remove(obj);
        });

        Assert.False(obj.IsValid);
        Assert.True(obj.Equals(InvalidObject.Instance));
    }

    [Fact]
    public void RealmObject_EqualsADifferentType_ReturnsFalse()
    {
        var person = new Person();
        var owner = new Owner();

        // Unmanaged.Equals(Unmanaged)
        Assert.False(person.Equals(owner));

        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        Assert.True(person.IsManaged);
        Assert.False(owner.IsManaged);

        // Unmanaged.Equals(Managed)
        Assert.False(person.Equals(owner));

        // Managed.Equals(Unmanaged)
        Assert.False(owner.Equals(person));

        _realm.Write(() =>
        {
            _realm.Add(owner);
        });

        Assert.True(person.IsManaged);
        Assert.True(owner.IsManaged);

        // Managed.Equals(Managed)
        Assert.False(person.Equals(owner));
    }

    [Fact]
    public void RealmObject_Equals_WhenSameInstance_ReturnsTrue()
    {
        var person = new Person();
        Assert.True(person.Equals(person));

        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        Assert.True(person.Equals(person));
    }

    [Fact]
    public void RealmObject_Equals_UnmanagedDifferentInstance()
    {
        var firstWithPK = new PrimaryKeyStringObject { Id = "abc" };
        var secondWithPK = new PrimaryKeyStringObject { Id = "abc" };
        Assert.False(firstWithPK.Equals(secondWithPK));
        Assert.False(ReferenceEquals(firstWithPK, secondWithPK));

        var firstNoPK = new Person();
        var secondNoPK = new Person();
        Assert.False(firstNoPK.Equals(secondNoPK));
        Assert.False(ReferenceEquals(firstNoPK, secondNoPK));
    }

    [Fact]
    public void RealmObject_Equals_ManagedSameInstance_WithPK()
    {
        var firstWithPK = new PrimaryKeyStringObject { Id = "abc" };
        var secondWithPK = new PrimaryKeyStringObject { Id = "abc" };

        _realm.Write(() =>
        {
            _realm.Add(firstWithPK, update: true);
            _realm.Add(secondWithPK, update: true);
        });

        Assert.False(ReferenceEquals(firstWithPK, secondWithPK));
        Assert.True(firstWithPK.Equals(secondWithPK));

        var firstTsr = ThreadSafeReference.Create(firstWithPK);
        var objResolved = _realm.ResolveReference(firstTsr)!;

        Assert.False(ReferenceEquals(firstWithPK, objResolved));
        Assert.False(ReferenceEquals(objResolved, secondWithPK));

        Assert.True(firstWithPK.Equals(objResolved));
        Assert.True(objResolved.Equals(secondWithPK));

        var objFromResults = _realm.All<PrimaryKeyStringObject>().Single();
        Assert.False(ReferenceEquals(firstWithPK, objFromResults));
        Assert.True(firstWithPK.Equals(objFromResults));

        var objFromFind = _realm.Find<PrimaryKeyStringObject>("abc")!;
        Assert.False(ReferenceEquals(secondWithPK, objFromFind));
        Assert.True(objFromFind.Equals(secondWithPK));
    }

    [Fact]
    public void RealmObject_Equals_ManagedSameInstance_NoPK()
    {
        var person = new Person();

        _realm.Write(() =>
        {
            _realm.Add(person);
        });

        var personTsr = ThreadSafeReference.Create(person);
        var personResolved = _realm.ResolveReference(personTsr);

        Assert.False(ReferenceEquals(person, personResolved));
        Assert.True(person.Equals(personResolved));

        var personFromResults = _realm.All<Person>().Single();

        Assert.False(ReferenceEquals(person, personFromResults));
        Assert.True(person.Equals(personFromResults));
    }

    [Fact]
    public void RealmObject_ToString_WhenUnmanaged()
    {
        var unmanaged = new Owner();

        Assert.Equal($"Owner (unmanaged)", unmanaged.ToString());

        var unmanagedWithPK = new PrimaryKeyStringObject
        {
            Id = "abc"
        };

        Assert.Equal($"PrimaryKeyStringObject (unmanaged)", unmanagedWithPK.ToString());
    }

    [Fact]
    public void RealmObject_ToString_WithoutPK()
    {
        var managed = _realm.Write(() => _realm.Add(new Owner()));

        Assert.Equal("Owner", managed.ToString());
    }

    [Fact]
    public void RealmObject_ToString_WithPK()
    {
        var managedWithPK = _realm.Write(() => _realm.Add(new PrimaryKeyStringObject
        {
            Id = "abc"
        }));

        // We're printing out the Realm name of the Id, which is _id in this case
        Assert.Equal($"PrimaryKeyStringObject (_id = abc)", managedWithPK.ToString());
    }

    [Fact]
    public void RealmObject_ToString_WhenDeleted()
    {
        var obj = _realm.Write(() => _realm.Add(new PrimaryKeyStringObject
        {
            Id = "abc"
        }));

        _realm.Write(() =>
        {
            _realm.Remove(obj);
        });

        Assert.Equal($"PrimaryKeyStringObject (removed)", obj.ToString());
    }

    [Fact]
    public void RealmObject_WhenThrowsBeforeInitializer_DoesNotCrash()
    {
        // This tests that a RealmObject without an accessor (due to an exception thrown
        // before being initialized) does not cause a crash (NullReferenceException) once
        // the object gets GCed. (Simulate a crash by adding a destructor in RealmObject
        // that tries to access a member on "_accessor".)
        for (var i = 0; i < 1000; i++)
        {
            try
            {
                _ = new ThrowsBeforeInitializer();
            }
            catch
            {
            }

            GC.Collect();
        }
    }
}

[Serializable]
public partial class SerializedObject : TestRealmObject
{
    public partial int IntValue { get; set; }

    public partial string? Name { get; set; }

    public partial IDictionary<string, int> Dict { get; }

    public partial IList<string> List { get; }

    public partial ISet<string> Set { get; }
}

public partial class OnManagedTestClass : TestRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }

    public partial OnManagedTestClass? RelatedObject { get; set; }

    public partial IList<OnManagedTestClass> RelatedCollection { get; }

    [Ignored]
    public int OnManagedCalled { get; private set; }

    partial void OnManaged()
    {
        OnManagedCalled++;
    }
}

public partial class ThrowsBeforeInitializer : IRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }

    public object WillThrow = new Thrower();

    internal class Thrower
    {
        public Thrower()
        {
            throw new Exception("Exception thrown before initializer.");
        }
    }
}
