////////////////////////////////////////////////////////////////////////////
//
// Copyright 2023 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License")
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
using MongoDB.Bson;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class RealmValueWithCollections : RealmInstanceTest
{
    private readonly RealmValueComparer _rvComparer = new();

    private static readonly Func<int, List<RealmValue>> ListGenerator = i => new List<RealmValue> { $"inner{i}", i };
    private static readonly Func<int, Dictionary<string, RealmValue>> DictGenerator = i => new Dictionary<string, RealmValue> { { "s1", i }, { "s2", $"ah{i}" } };

    public static Func<int, RealmValue>[] CollectionGenerators =
    {
        i => (RealmValue)ListGenerator(i),
        i => (RealmValue)DictGenerator(i),
    };

    private RealmValueObject PersistAndFind(RealmValue rv)
    {
        _realm.Write(() =>
        {
            _realm.Add(new RealmValueObject { RealmValueProperty = rv });
        });

        return _realm.All<RealmValueObject>().First();
    }

    #region List

    [Theory]
    [Combinatorial]
    public void List_WhenRetrieved_WorksWithAllTypes([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalList = new List<RealmValue>
        {
            RealmValue.Null,
            1,
            true,
            "string",
            new byte[] { 0, 1, 2 },
            new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero),
            1f,
            2d,
            3m,
            new ObjectId("5f63e882536de46d71877979"),
            Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31"),
            new InternalObject { IntProperty = 10, StringProperty = "brown" },
            innerList,
            innerDict,
        };

        RealmValue rv = originalList;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        Assert.Equal(RealmValueType.List, rv.Type);
        Assert.True(rv != RealmValue.Null);

        Assert.Equal(originalList, rv.AsList(), _rvComparer);
        Assert.Equal(originalList, (IList<RealmValue>?)rv.AsAny(), _rvComparer);
        Assert.Equal(originalList, rv.As<IList<RealmValue>>(), _rvComparer);
    }

    [Theory]
    [Combinatorial]
    public void List_InRealmValue_Equality([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalList = new List<RealmValue>
        {
            RealmValue.Null,
            1,
            true,
            "string",
            new byte[] { 0, 1, 2 },
            new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero),
            1f,
            2d,
            3m,
            new ObjectId("5f63e882536de46d71877979"),
            Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31"),
            new InternalObject { IntProperty = 10, StringProperty = "brown" },
            innerList,
            innerDict,
        };

        var copyOriginalList = new List<RealmValue>
        {
            RealmValue.Null,
            1,
            true,
            "string",
            new byte[] { 0, 1, 2 },
            new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero),
            1f,
            2d,
            3m,
            new ObjectId("5f63e882536de46d71877979"),
            Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31"),
            new InternalObject { IntProperty = 10, StringProperty = "brown" },
            innerList,
            innerDict,
        };

        RealmValue rv = originalList;
        RealmValue rv2 = copyOriginalList;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        // ReSharper disable once EqualExpressionComparison
#pragma warning disable CS1718 // Comparison made to same variable
        Assert.True(rv == rv);
#pragma warning restore CS1718 // Comparison made to same variable
        Assert.True(rv.Equals(rv));

        // They contain the same values, but the collections do not point to the same object reference
        Assert.False(rv == rv2);
        Assert.False(rv.Equals(rv2));

        // If the object is unmanaged, the RealmValue just wraps the collection
        Assert.Equal(!isManaged, rv == originalList);
        Assert.Equal(!isManaged, rv.Equals(originalList));
    }

    [Theory]
    [Combinatorial]
    public void List_WhenUsingIndexAccessWithCollections_WorkAsExpected([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalList = new List<RealmValue>
        {
            innerList,
            innerDict,
        };

        RealmValue rv = originalList;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        var retrievedList = rv.AsList()[0];
        var retrievedDict = rv.AsList()[1];

        Assert.Equal(innerList, retrievedList.AsList());
        AssertEx.Equivalent(innerDict, retrievedDict.AsDictionary());
    }

    [Theory]
    [Combinatorial]
    public void List_CanBeCopiedFromManagedList([Values(true, false)] bool isManaged)
    {
        var originalList = ListGenerator(1);

        RealmValue rv = originalList;

        if (isManaged)
        {
            rv = PersistAndFind(originalList).RealmValueProperty;
        }

        var newObj = new RealmValueObject { RealmValueProperty = rv };

        var rv2 = isManaged ? PersistAndFind(rv).RealmValueProperty : newObj.RealmValueProperty;

        Assert.Equal(rv2.AsList(), rv.AsList());
        Assert.Equal(originalList, rv.AsList());
        Assert.Equal(originalList, rv2.AsList());
    }

    [Theory]
    [Combinatorial]
    public void List_BuiltWithConstructorMethodOrOperatorOrCreateOrArray_WorksTheSame([Values(true, false)] bool isManaged)
    {
        var originalList = ListGenerator(1);

        RealmValue rvOperator = originalList;
        RealmValue rvConstructor = RealmValue.List(originalList);
        RealmValue rvCreate = RealmValue.Create(originalList, RealmValueType.List);
        RealmValue rvArray = originalList.ToArray();

        if (isManaged)
        {
            rvOperator = PersistAndFind(rvOperator).RealmValueProperty;
            rvConstructor = PersistAndFind(rvConstructor).RealmValueProperty;
            rvCreate = PersistAndFind(rvCreate).RealmValueProperty;
            rvArray = PersistAndFind(rvCreate).RealmValueProperty;
        }

        Assert.Equal(originalList, rvOperator.AsList());
        Assert.Equal(originalList, rvConstructor.AsList());
        Assert.Equal(originalList, rvCreate.AsList());
        Assert.Equal(originalList, rvArray.AsList());
    }

    [Fact]
    public void List_WhenManaged_IsNotSameReferenceAsOriginalList()
    {
        var originalList = ListGenerator(1);

        RealmValue rv = originalList;
        rv = PersistAndFind(rv).RealmValueProperty;
        var retrievedList = rv.AsList();

        Assert.False(ReferenceEquals(originalList, retrievedList));
    }

    [Fact]
    public void List_WhenUnmanaged_IsSameReferenceAsOriginalList()
    {
        var originalList = ListGenerator(1);

        RealmValue rv = originalList;
        var retrievedList = rv.AsList();

        Assert.True(ReferenceEquals(originalList, retrievedList));
    }

    [Theory]
    [Combinatorial]
    public void List_AfterCreation_CanBeAssigned([Values(true, false)] bool isManaged)
    {
        var stringVal = "Mario";
        var rvo = new RealmValueObject { RealmValueProperty = stringVal };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        Assert.True(rvo.RealmValueProperty == stringVal);

        var listVal = ListGenerator(1);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = listVal;
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList());

        var newStringVal = "Luigi";

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = newStringVal;
        });

        Assert.True(rvo.RealmValueProperty == newStringVal);
    }

    [Theory]
    [Combinatorial]
    public void List_AfterCreation_CanBeReassigned([Values(true, false)] bool isManaged)
    {
        var initialList = (RealmValue)new List<RealmValue> { 1, 2, 3 };
        var rvo = new RealmValueObject { RealmValueProperty = initialList };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualList = rvo.RealmValueProperty;
        Assert.Equal(actualList, initialList, _rvComparer);

        var updatedList = (RealmValue)new List<RealmValue> { 4, 5 };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty = updatedList;
        });

        actualList = rvo.RealmValueProperty;
        Assert.Equal(actualList, updatedList, _rvComparer);
    }

    [Theory]
    [Combinatorial]
    public void List_AfterCreation_EmbeddedListCanBeReassigned([Values(true, false)] bool isManaged)
    {
        var initialList = (RealmValue)new List<RealmValue> { new List<RealmValue> { 1, 2, 3 } };
        var rvo = new RealmValueObject { RealmValueProperty = new List<RealmValue> { initialList } };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualEmbeddedList = rvo.RealmValueProperty.AsList()[0];
        Assert.Equal(actualEmbeddedList, initialList, _rvComparer);

        var updatedList = (RealmValue)new List<RealmValue> { 4, 5, 6 };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[0] = updatedList;
        });

        actualEmbeddedList = rvo.RealmValueProperty.AsList()[0];
        Assert.Equal(actualEmbeddedList, updatedList, _rvComparer);
    }

    [Theory]
    [Combinatorial]
    public void List_AfterCreation_EmbeddedDictionaryCanBeReassigned([Values(true, false)] bool isManaged)
    {
        var initialDictionary = (RealmValue)new Dictionary<string, RealmValue> { { "key1", 1 } };
        var rvo = new RealmValueObject { RealmValueProperty = new List<RealmValue> { initialDictionary } };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualDictionary = rvo.RealmValueProperty.AsList()[0];
        Assert.Equal(actualDictionary, initialDictionary, _rvComparer);

        var updatedDictionary = (RealmValue)new Dictionary<string, RealmValue> { { "key2", 2 } };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[0] = updatedDictionary;
        });

        actualDictionary = rvo.RealmValueProperty.AsList()[0];
        Assert.Equal(actualDictionary, updatedDictionary, _rvComparer);
    }

    [Fact]
    public void List_WhenManaged_CanBeModified()
    {
        var listVal = new List<RealmValue> { 1, "string", true };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = listVal }));

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[1] = "Mario";
            listVal[1] = "Mario"; // To keep both list updated
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList());

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().RemoveAt(2);
            listVal.RemoveAt(2);
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList());

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().Add("newVal");
            listVal.Add("newVal");
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);
    }

    [Theory]
    [TestCaseSource(nameof(CollectionGenerators))]
    public void List_AddSetInsertMoveRemoveCollection_WorksAsIntended(Func<int, RealmValue> collectionGenerator)
    {
        var listVal = new List<RealmValue> { 1, "string", true };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = listVal }));

        // Indexer
        var c1 = collectionGenerator(1);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[1] = c1;
            listVal[1] = c1;
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);

        // Insert
        var c2 = collectionGenerator(2);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().Insert(1, c2);
            listVal.Insert(1, c2);
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);

        // Add
        var c3 = collectionGenerator(3);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().Add(c3);
            listVal.Add(c3);
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);

        // Move
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().Move(0, 1);
            listVal.Move(0, 1);
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);

        // Remove
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList().RemoveAt(2);
            listVal.RemoveAt(2);
        });

        Assert.Equal(listVal, rvo.RealmValueProperty.AsList(), _rvComparer);
    }

    [Fact]
    public void List_RemoveWithCollectionArgument_ReturnsFalse()
    {
        var innerList = new List<RealmValue> { "inner2", true, 2.0 };
        var innerDict = new Dictionary<string, RealmValue>
        {
            { "s1", 1 },
            { "s2", "ah" },
            { "s3", true },
        };

        var listVal = new List<RealmValue> { innerList, innerDict };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = listVal }));

        _realm.Write(() =>
        {
            Assert.False(rvo.RealmValueProperty.AsList().Remove(innerList));
            Assert.False(rvo.RealmValueProperty.AsList().Remove(innerDict));
        });
    }

    [Fact]
    public void List_WhenManaged_WorksWithDynamicLikeApi()
    {
        var originalList = ListGenerator(1);

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject()));

        _realm.Write(() =>
        {
            rvo.DynamicApi.Set(nameof(RealmValueObject.RealmValueProperty), originalList);
        });

        var rvp = rvo.DynamicApi.Get<RealmValue>(nameof(RealmValueObject.RealmValueProperty));

        Assert.Equal(originalList, rvp.AsList());
    }

    [Fact]
    public void List_WhenManaged_WorksWithDynamic()
    {
        var originalList = ListGenerator(1);

        dynamic rvo = _realm.Write(() => _realm.Add(new RealmValueObject()));

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = originalList;
        });

        var rvp = rvo.RealmValueProperty;

        Assert.Equal(originalList, rvp.AsList());
    }

    [Fact]
    public void List_WhenManaged_WorksWithNotifications()
    {
        var originalList = new List<RealmValue> { 1, ListGenerator(1), DictGenerator(1) };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = originalList }));

        var callbacks = new List<ChangeSet>();
        using var token = rvo.RealmValueProperty.AsList().SubscribeForNotifications((_, changes) =>
        {
            if (changes != null)
            {
                callbacks.Add(changes);
            }
        });

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[0] = "mario";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);
        Assert.Equal(new[] { 0 }, callbacks[0].ModifiedIndices);

        callbacks.Clear();

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[1].AsList()[0] = "luigi";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);
        Assert.Equal(new[] { 1 }, callbacks[0].ModifiedIndices);

        callbacks.Clear();

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsList()[2].AsDictionary()["s1"] = "peach";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);
        Assert.Equal(new[] { 2 }, callbacks[0].ModifiedIndices);

        callbacks.Clear();
    }

    #endregion

    #region Dictionary

    [Theory]
    [Combinatorial]
    public void Dictionary_WhenRetrieved_WorksWithAllTypes([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalDict = new Dictionary<string, RealmValue>
        {
            { "1", RealmValue.Null },
            { "2", 1 },
            { "3", true },
            { "4", "string" },
            { "5", new byte[] { 0, 1, 2 } },
            { "6", new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero) },
            { "7", 1f },
            { "8", 2d },
            { "9", 3m },
            { "a", new ObjectId("5f63e882536de46d71877979") },
            { "b", Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31") },
            { "c", new InternalObject { IntProperty = 10, StringProperty = "brown" } },
            { "d", innerList },
            { "e", innerDict },
        };

        RealmValue rv = originalDict;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        Assert.Equal(RealmValueType.Dictionary, rv.Type);
        Assert.True(rv != RealmValue.Null, "Different than null");

        AssertEx.Equivalent(originalDict, rv.AsDictionary(), _rvComparer);
        AssertEx.Equivalent(originalDict, (IDictionary<string, RealmValue>?)rv.AsAny(), _rvComparer);
        AssertEx.Equivalent(originalDict, rv.As<IDictionary<string, RealmValue>>(), _rvComparer);
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_InRealmValue_Equality([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalDict = new Dictionary<string, RealmValue>
        {
            { "c", new InternalObject { IntProperty = 10, StringProperty = "brown" } },
            { "d", innerList },
            { "e", innerDict },
        };

        var copyOriginalDict = new Dictionary<string, RealmValue>
        {
            { "c", new InternalObject { IntProperty = 10, StringProperty = "brown" } },
            { "d", innerList },
            { "e", innerDict },
        };

        RealmValue rv = originalDict;
        RealmValue rv2 = copyOriginalDict;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        // ReSharper disable once EqualExpressionComparison
#pragma warning disable CS1718 // Comparison made to same variable
        Assert.True(rv == rv);
#pragma warning restore CS1718 // Comparison made to same variable
        Assert.True(rv.Equals(rv));

        // They contain the same values, but the collections do not point to the same object reference
        Assert.False(rv == rv2);
        Assert.False(rv.Equals(rv2));

        // If the object is unmanaged, the RealmValue just wraps the collection
        Assert.Equal(!isManaged, rv == originalDict);
        Assert.Equal(!isManaged, rv.Equals(originalDict));
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_WhenUsingIndexAccessWithCollections_WorkAsExpected([Values(true, false)] bool isManaged)
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalDict = new Dictionary<string, RealmValue>
        {
            { "0", innerList },
            { "1", innerDict },
        };

        RealmValue rv = originalDict;

        if (isManaged)
        {
            rv = PersistAndFind(rv).RealmValueProperty;
        }

        var retrievedList = rv.AsDictionary().ElementAt(0).Value;
        var retrievedDict = rv.AsDictionary().ElementAt(1).Value;

        Assert.Equal(innerList, retrievedList.AsList());
        AssertEx.Equivalent(innerDict, retrievedDict.AsDictionary());

        var retrievedList2 = rv.AsDictionary()["0"];
        var retrievedDict2 = rv.AsDictionary()["1"];

        Assert.Equal(innerList, retrievedList2.AsList());
        AssertEx.Equivalent(innerDict, retrievedDict2.AsDictionary());
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_CanBeCopiedFromManagedDictionary([Values(true, false)] bool isManaged)
    {
        var originalDict = DictGenerator(1);

        RealmValue rv = originalDict;

        if (isManaged)
        {
            rv = PersistAndFind(originalDict).RealmValueProperty;
        }

        var newObj = new RealmValueObject { RealmValueProperty = rv };

        var rv2 = isManaged ? PersistAndFind(rv).RealmValueProperty : newObj.RealmValueProperty;

        Assert.Equal(rv2.AsDictionary(), rv.AsDictionary());
        Assert.Equal(originalDict, rv.AsDictionary());
        Assert.Equal(originalDict, rv2.AsDictionary());
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_BuiltWithConstructorMethodOrOperatorOrCreate_WorksTheSame([Values(true, false)] bool isManaged)
    {
        var originalDict = DictGenerator(1);

        RealmValue rvOperator = originalDict;
        RealmValue rvConstructor = RealmValue.Dictionary(originalDict);
        RealmValue rvCreate = RealmValue.Create(originalDict, RealmValueType.Dictionary);

        if (isManaged)
        {
            rvOperator = PersistAndFind(rvOperator).RealmValueProperty;
            rvConstructor = PersistAndFind(rvConstructor).RealmValueProperty;
            rvCreate = PersistAndFind(rvCreate).RealmValueProperty;
        }

        Assert.Equal(originalDict, rvOperator.AsDictionary());
        Assert.Equal(originalDict, rvConstructor.AsDictionary());
        Assert.Equal(originalDict, rvCreate.AsDictionary());
    }

    [Fact]
    public void Dictionary_WhenManaged_IsNotSameReferenceAsOriginalList()
    {
        var originalDict = DictGenerator(1);

        RealmValue rv = originalDict;
        rv = PersistAndFind(rv).RealmValueProperty;
        var retrievedDict = rv.AsDictionary();

        Assert.False(ReferenceEquals(originalDict, retrievedDict));
    }

    [Fact]
    public void Dictionary_WhenUnmanaged_IsSameReferenceAsOriginalList()
    {
        var originalDict = DictGenerator(1);

        RealmValue rv = originalDict;
        var retrievedDict = rv.AsDictionary();

        Assert.True(ReferenceEquals(originalDict, retrievedDict));
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_AfterCreation_CanBeAssigned([Values(true, false)] bool isManaged)
    {
        var stringVal = "Mario";
        var rvo = new RealmValueObject { RealmValueProperty = stringVal };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        Assert.True(rvo.RealmValueProperty == stringVal);

        var dictVal = DictGenerator(1);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = dictVal;
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary());

        var newStringVal = "Luigi";

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = newStringVal;
        });

        Assert.True(rvo.RealmValueProperty == newStringVal);
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_AfterCreation_CanBeReassigned([Values(true, false)] bool isManaged)
    {
        var initialDictionary = (RealmValue)new Dictionary<string, RealmValue> { { "key1", 1 } };
        var rvo = new RealmValueObject { RealmValueProperty = initialDictionary };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualDictionary = rvo.RealmValueProperty;
        Assert.Equal(actualDictionary, initialDictionary, _rvComparer);

        var updatedDictionary = (RealmValue)new Dictionary<string, RealmValue> { { "key2", 2 } };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty = updatedDictionary;
        });

        actualDictionary = rvo.RealmValueProperty;
        Assert.Equal(actualDictionary, updatedDictionary, _rvComparer);
    }

    [Theory]
    [Combinatorial]
    public void Dictionary_AfterCreation_EmbeddedListCanBeReassigned([Values(true, false)] bool isManaged)
    {
        var initialList = new List<RealmValue> { new List<RealmValue> { 1, 2, 3 } };
        var rvo = new RealmValueObject
        {
            RealmValueProperty = new Dictionary<string, RealmValue> { { "key", initialList } }
        };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualEmbeddedList = rvo.RealmValueProperty.AsDictionary()["key"].AsList();
        Assert.Equal(actualEmbeddedList, initialList, _rvComparer);

        var updatedList = (RealmValue)new List<RealmValue> { 4, 5, 6 };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["key"] = updatedList;
        });

        actualEmbeddedList = rvo.RealmValueProperty.AsDictionary()["key"].AsList();
        Assert.Equal(updatedList.AsList().Count, actualEmbeddedList.Count);
    }

    [Theory]
    [Combinatorial]
    public void Dict_AfterCreation_EmbeddedDictionaryCanBeReassigned([Values(true, false)] bool isManaged)
    {
        var embeddedDictionary = new Dictionary<string, RealmValue> { { "key1", 1 } };
        var rvo = new RealmValueObject
        {
            RealmValueProperty = new Dictionary<string, RealmValue> { { "key", embeddedDictionary } }
        };

        if (isManaged)
        {
            _realm.Write(() =>
            {
                _realm.Add(rvo);
            });
        }

        var actualEmbedded = rvo.RealmValueProperty.AsDictionary()["key"].AsDictionary();
        AssertEx.Equivalent(actualEmbedded, embeddedDictionary, _rvComparer);

        var updatedDictionary = new Dictionary<string, RealmValue> { { "key2", 2 } };
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["key"] = updatedDictionary;
        });

        actualEmbedded = rvo.RealmValueProperty.AsDictionary()["key"].AsDictionary();
        AssertEx.Equivalent(actualEmbedded, updatedDictionary, _rvComparer);
    }

    [Fact]
    public void Dictionary_WhenManaged_CanBeModified()
    {
        var dictVal = DictGenerator(1);

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = dictVal }));

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["s1"] = "Mario";
            dictVal["s1"] = "Mario"; // To keep both list updated
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary());

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary().Remove("s2");
            dictVal.Remove("s2");
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary());

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary().Add("s4", "newVal");
            dictVal.Add("s4", "newVal");
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary());
    }

    [Theory]
    [TestCaseSource(nameof(CollectionGenerators))]
    public void Dictionary_AddSetInsertMoveRemoveCollection_WorksAsIntended(Func<int, RealmValue> collectionGenerator)
    {
        var dictVal = DictGenerator(1);

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = dictVal }));

        // Indexer
        var c1 = collectionGenerator(1);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["s1"] = c1;
            dictVal["s1"] = c1;
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary(), _rvComparer);

        // Add
        var c3 = collectionGenerator(3);

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary().Add("s4", c3);
            dictVal.Add("s4", c3);
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary(), _rvComparer);

        // Remove
        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary().Remove("s4");
            dictVal.Remove("s4");
        });

        AssertEx.Equivalent(dictVal, rvo.RealmValueProperty.AsDictionary(), _rvComparer);
    }

    [Fact]
    public void Dictionary_RemoveWithCollectionArgument_ReturnsFalse()
    {
        var innerList = ListGenerator(1);

        var innerDict = DictGenerator(1);

        var dictVal = new Dictionary<string, RealmValue>
        {
            { "s1", innerList },
            { "s3", innerDict },
        };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = dictVal }));

        _realm.Write(() =>
        {
            Assert.False(rvo.RealmValueProperty.AsDictionary().Remove(new KeyValuePair<string, RealmValue>("s1", innerList)));
            Assert.False(rvo.RealmValueProperty.AsDictionary().Remove(new KeyValuePair<string, RealmValue>("s3", innerDict)));
        });
    }

    [Fact]
    public void Dictionary_WhenManaged_WorksWithDynamicLikeApi()
    {
        var dictVal = DictGenerator(1);

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject()));

        _realm.Write(() =>
        {
            rvo.DynamicApi.Set(nameof(RealmValueObject.RealmValueProperty), dictVal);
        });

        var rvp = rvo.DynamicApi.Get<RealmValue>(nameof(RealmValueObject.RealmValueProperty));

        Assert.Equal(dictVal, rvp.AsDictionary());
    }

    [Fact]
    public void Dictionary_WhenManaged_WorksWithDynamic()
    {
        var dictVal = DictGenerator(1);

        dynamic rvo = _realm.Write(() => _realm.Add(new RealmValueObject()));

        _realm.Write(() =>
        {
            rvo.RealmValueProperty = dictVal;
        });

        var rvp = rvo.RealmValueProperty;

        Assert.Equal(dictVal, rvp.AsDictionary());
    }

    [Fact]
    public void Dictionary_WhenManaged_WorksWithNotifications()
    {
        var dictVal = new Dictionary<string, RealmValue> { { "s1", 1 }, { "s2", ListGenerator(1) }, { "s3", DictGenerator(1) } };

        var rvo = _realm.Write(() => _realm.Add(new RealmValueObject { RealmValueProperty = dictVal }));

        var callbacks = new List<ChangeSet>();
        using var token = rvo.RealmValueProperty.AsDictionary().SubscribeForNotifications((_, changes) =>
        {
            if (changes != null)
            {
                callbacks.Add(changes);
            }
        });

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["s1"] = "mario";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);

        callbacks.Clear();

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["s2"].AsList()[0] = "mario";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);

        callbacks.Clear();

        _realm.Write(() =>
        {
            rvo.RealmValueProperty.AsDictionary()["s3"].AsDictionary()["s1"] = "peach";
        });

        _realm.Refresh();
        Assert.Equal(1, callbacks.Count);

        callbacks.Clear();
    }

    [Fact]
    public void MixedCollection_Filter_CountSizeType()
    {
        var ob1 = new RealmValueObject { RealmValueProperty = 2 };
        var ob2 = new RealmValueObject { RealmValueProperty = new List<RealmValue> { 1, "string", 23.0 } };
        var ob3 = new RealmValueObject { RealmValueProperty = new List<RealmValue> { 1, "string" } };
        var ob4 = new RealmValueObject { RealmValueProperty = new Dictionary<string, RealmValue> { { "s1", 22 } } };

        _realm.Write(() =>
        {
            _realm.Add(ob1);
            _realm.Add(ob2);
            _realm.Add(ob3);
            _realm.Add(ob4);
        });

        var rvos = _realm.All<RealmValueObject>();

        var q = rvos.Filter("RealmValueProperty.@size <= 2");
        AssertEx.Equivalent(new[] { ob3.Id, ob4.Id }, q.ToList().Select(i => i.Id));

        q = rvos.Filter("RealmValueProperty.@count > 2");
        AssertEx.Equivalent(new[] { ob2.Id }, q.ToList().Select(i => i.Id));

        q = rvos.Filter("RealmValueProperty.@type == 'dictionary'");
        AssertEx.Equivalent(new[] { ob4.Id }, q.ToList().Select(i => i.Id));

        q = rvos.Filter("RealmValueProperty.@type == 'list'");
        AssertEx.Equivalent(new[] { ob2.Id, ob3.Id }, q.ToList().Select(i => i.Id));

        q = rvos.Filter("RealmValueProperty.@type == 'collection'");
        AssertEx.Equivalent(new[] { ob2.Id, ob3.Id, ob4.Id }, q.ToList().Select(i => i.Id));
    }

    [Fact]
    public void MixedCollection_Filter_AnyAllNone()
    {
        var ob1 = new RealmValueObject { RealmValueProperty = 2 };
        var ob2 = new RealmValueObject { RealmValueProperty = new List<RealmValue> { "a", "string" } };
        var ob3 = new RealmValueObject { RealmValueProperty = new List<RealmValue> { 1, "string" } };
        var ob4 = new RealmValueObject { RealmValueProperty = new List<RealmValue> { 1, 23 } };

        _realm.Write(() =>
        {
            _realm.Add(ob1);
            _realm.Add(ob2);
            _realm.Add(ob3);
            _realm.Add(ob4);
        });

        var rvos = _realm.All<RealmValueObject>();

        var q = rvos.Filter("ANY RealmValueProperty[*].@type == 'string'");
        AssertEx.Equivalent(new[] { ob2.Id, ob3.Id }, q.ToList().Select(i => i.Id));

        // NONE and ALL match both also on "empty lists", that's why they match also on ob1
        q = rvos.Filter("NONE RealmValueProperty[*].@type == 'string'");
        AssertEx.Equivalent(new[] { ob1.Id, ob4.Id }, q.ToList().Select(i => i.Id));

        q = rvos.Filter("ALL RealmValueProperty[*].@type == 'string'");
        AssertEx.Equivalent(new[] { ob2.Id, ob1.Id }, q.ToList().Select(i => i.Id));
    }

    [Fact]
    public void IndexedRealmValue_WithCollection_BasicTest()
    {
        var innerList = ListGenerator(1);
        var innerDict = DictGenerator(1);

        var originalList = new List<RealmValue>
        {
            RealmValue.Null,
            1,
            true,
            "string",
            new byte[] { 0, 1, 2 },
            new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero),
            1f,
            2d,
            3m,
            new ObjectId("5f63e882536de46d71877979"),
            Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31"),
            new InternalObject { IntProperty = 10, StringProperty = "brown" },
            innerList,
            innerDict,
        };

        var obj = _realm.Write(
            () => _realm.Add(new IndexedRealmValueObject { RealmValueProperty = originalList }));

        RealmValue rv = obj.RealmValueProperty;

        Assert.Equal(RealmValueType.List, rv.Type);
        Assert.True(rv != RealmValue.Null);
        Assert.Equal(originalList, rv.AsList(), _rvComparer);

        var originalDict = new Dictionary<string, RealmValue>
        {
            { "1", RealmValue.Null },
            { "2", 1 },
            { "3", true },
            { "4", "string" },
            { "5", new byte[] { 0, 1, 2 } },
            { "6", new DateTimeOffset(1234, 5, 6, 7, 8, 9, TimeSpan.Zero) },
            { "7", 1f },
            { "8", 2d },
            { "9", 3m },
            { "a", new ObjectId("5f63e882536de46d71877979") },
            { "b", Guid.Parse("3809d6d9-7618-4b3d-8044-2aa35fd02f31") },
            { "c", new InternalObject { IntProperty = 10, StringProperty = "brown" } },
            { "d", innerList },
            { "e", innerDict },
        };

        _realm.Write(() =>
        {
            obj.RealmValueProperty = originalDict;
        });

        rv = obj.RealmValueProperty;

        Assert.Equal(RealmValueType.Dictionary, rv.Type);
        Assert.True(rv != RealmValue.Null, "Different than null");

        AssertEx.Equivalent(originalDict, rv.AsDictionary(), _rvComparer);
        AssertEx.Equivalent(originalDict, (IDictionary<string, RealmValue>?)rv.AsAny(), _rvComparer);
        AssertEx.Equivalent(originalDict, rv.As<IDictionary<string, RealmValue>>(), _rvComparer);
    }

    #endregion

    internal class RealmValueComparer : IEqualityComparer<RealmValue>
    {
        public bool Equals(RealmValue x, RealmValue y)
        {
            return x.Type switch
            {
                RealmValueType.List => x.AsList().SequenceEqual(y.AsList(), this),
                RealmValueType.Dictionary => DictionaryEquals(x.AsDictionary(), y.AsDictionary()),
                _ => x.Equals(y)
            };
        }

        public int GetHashCode(RealmValue obj)
        {
            return obj.GetHashCode();
        }

        private bool DictionaryEquals(IDictionary<string, RealmValue> first, IDictionary<string, RealmValue> second)
        {
            return first.Count == second.Count &&
                   first.All(fkv => second.TryGetValue(fkv.Key, out RealmValue sVal) &&
                                    Equals(fkv.Value, sVal));
        }
    }
}
