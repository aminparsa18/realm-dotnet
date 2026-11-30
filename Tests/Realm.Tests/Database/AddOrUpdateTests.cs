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
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public partial class AddOrUpdateTests : RealmInstanceTest
{
    [Fact]
    public void AddOrUpdate_WhenDoesntExist_ShouldAdd()
    {
        var standalone = new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "bla"
        };

        _realm.Write(() =>
        {
            _realm.Add(standalone, update: true);
        });

        Assert.True(standalone.IsManaged);

        var queried = _realm.Find<PrimaryKeyObject>(1);
        Assert.Equal(standalone, queried);
    }

    [Fact]
    public void AddOrUpdate_WhenExists_ShouldUpdate()
    {
        var first = new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "first"
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "second"
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        var queried = _realm.Find<PrimaryKeyObject>(1)!;
        Assert.Equal("second", queried.StringValue);
        Assert.Equal("second", first.StringValue);
        Assert.Equal("second", second.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenNoPrimaryKey_ShouldAdd()
    {
        var noPK = new NonPrimaryKeyObject
        {
            StringValue = "123"
        };

        _realm.Write(() =>
        {
            _realm.Add(noPK, update: true);
        });

        var noPK2 = new NonPrimaryKeyObject
        {
            StringValue = "123"
        };

        _realm.Write(() =>
        {
            _realm.Add(noPK2, update: true);
        });

        Assert.NotEqual(noPK, noPK2);
        Assert.Equal(2, _realm.All<NonPrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenParentAndChildDontExist_ShouldAddBoth()
    {
        var first = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var queried = _realm.Find<PrimaryKeyWithPKRelation>(1)!;
        Assert.NotNull(queried.OtherObject);
        Assert.Equal("parent", queried.StringValue);
        Assert.Equal("child", queried.OtherObject!.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenParentExistsChildDoesnt_ShouldAddChild()
    {
        var first = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 2,
                StringValue = "child2"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        var queried = _realm.Find<PrimaryKeyWithPKRelation>(1)!;
        Assert.NotNull(queried.OtherObject);
        Assert.Equal("parent", queried.StringValue);
        Assert.Equal("child2", queried.OtherObject!.StringValue);

        var child1 = _realm.Find<PrimaryKeyObject>(1)!;
        Assert.Equal("child", child1.StringValue);

        var child2 = _realm.Find<PrimaryKeyObject>(2)!;
        Assert.Equal("child2", child2.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenParentAndChildExist_ShouldUpdateBoth()
    {
        var first = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent2",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child2"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        var queried = _realm.Find<PrimaryKeyWithPKRelation>(1)!;
        Assert.NotNull(queried.OtherObject);
        Assert.Equal("parent2", queried.StringValue);
        Assert.Equal("child2", queried.OtherObject!.StringValue);

        var child1 = _realm.Find<PrimaryKeyObject>(1)!;
        Assert.Equal("child2", child1.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenChildHasNoPK_ShouldAddChild()
    {
        var first = new PrimaryKeyWithNonPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new NonPrimaryKeyObject
            {
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithNonPKRelation
        {
            Id = 2,
            StringValue = "parent2",
            OtherObject = new NonPrimaryKeyObject
            {
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.NotEqual(first.OtherObject, second.OtherObject);
        Assert.Equal(2, _realm.All<NonPrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenChildHasPK_ShouldUpdateChild()
    {
        var first = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithPKRelation
        {
            Id = 2,
            StringValue = "parent2",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child2"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.Equal(first.OtherObject, second.OtherObject);
        Assert.Equal(1, _realm.All<PrimaryKeyObject>().Count());
        Assert.Equal("child2", _realm.Find<PrimaryKeyObject>(1)!.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenListHasPK_ShouldUpdateListItems()
    {
        var first = new PrimaryKeyWithPKList
        {
            Id = 1,
            StringValue = "first"
        };

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "child"
        });

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithPKList
        {
            Id = 2,
            StringValue = "second"
        };

        second.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "secondChild"
        });

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.Equal(second.ListValue, first.ListValue);
        Assert.Equal(1, _realm.All<PrimaryKeyObject>().Count());
        Assert.Equal("secondChild", _realm.Find<PrimaryKeyObject>(1)!.StringValue);
    }

    // confirm when we do this in a single Write that child objects correctly owned
    [Fact]
    public void AddOrUpdate_WhenListHasPK_ShouldUpdateListItemsSingleWrite()
    {
        PrimaryKeyWithPKList? first = null;
        _realm.Write(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                first = new PrimaryKeyWithPKList
                {
                    Id = 1,
                    StringValue = "first"
                };

                first.ListValue.Add(new PrimaryKeyObject
                {
                    Id = 1,
                    StringValue = "child"
                });

                first.ListValue.Add(new PrimaryKeyObject
                {
                    Id = 2,
                    StringValue = "secondChild"
                });

                _realm.Add(first, update: true);
            }
        });

        Assert.Equal(2, first!.ListValue.Count);  // did the Add keep adding dups?
        Assert.Equal(2, _realm.Find<PrimaryKeyWithPKList>(1)!.ListValue.Count);
        Assert.Equal("child", _realm.Find<PrimaryKeyObject>(1)!.StringValue);
        Assert.Equal("secondChild", _realm.Find<PrimaryKeyObject>(2)!.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenListHasNoPK_ShouldAddListItems()
    {
        var first = new PrimaryKeyWithNoPKList
        {
            Id = 1,
            StringValue = "first"
        };

        first.ListValue.Add(new NonPrimaryKeyObject
        {
            StringValue = "child"
        });

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new PrimaryKeyWithNoPKList
        {
            Id = 2,
            StringValue = "second"
        };

        second.ListValue.Add(new NonPrimaryKeyObject
        {
            StringValue = "secondChild"
        });

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.NotEqual(second.ListValue, first.ListValue);
        Assert.Equal(2, _realm.All<NonPrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenListHasPK_ShouldAddNewAndUpdateOldItems()
    {
        var first = new PrimaryKeyWithPKList
        {
            Id = 1,
            StringValue = "first"
        };

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "child"
        });

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var updatedFirst = new PrimaryKeyWithPKList
        {
            Id = 1,
            StringValue = "updated first"
        };

        updatedFirst.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "updated child"
        });

        updatedFirst.ListValue.Add(new PrimaryKeyObject
        {
            Id = 2,
            StringValue = "new child"
        });

        _realm.Write(() =>
        {
            _realm.Add(updatedFirst, update: true);
        });

        Assert.Equal(2, _realm.All<PrimaryKeyObject>().Count());
        Assert.Equal("updated child", _realm.Find<PrimaryKeyObject>(1)!.StringValue);
        Assert.Equal("new child", _realm.Find<PrimaryKeyObject>(2)!.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenParentHasNoPKChildHasPK_ShouldAddParentUpdateChild()
    {
        var first = new NonPrimaryKeyWithPKRelation
        {
            StringValue = "first parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new NonPrimaryKeyWithPKRelation
        {
            StringValue = "second parent",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "updated child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.Equal(2, _realm.All<NonPrimaryKeyWithPKRelation>().Count());
        Assert.Equal(1, _realm.All<PrimaryKeyObject>().Count());
        Assert.Equal("updated child", _realm.Find<PrimaryKeyObject>(1)!.StringValue);
    }

    [Fact]
    public void AddOrUpdate_WhenParentHasNoPKChildHasNoPK_ShouldAddBoth()
    {
        var first = new NonPrimaryKeyWithNonPKRelation
        {
            StringValue = "first parent",
            OtherObject = new NonPrimaryKeyObject
            {
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var second = new NonPrimaryKeyWithNonPKRelation
        {
            StringValue = "second parent",
            OtherObject = new NonPrimaryKeyObject
            {
                StringValue = "second child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(second, update: true);
        });

        Assert.Equal(2, _realm.All<NonPrimaryKeyWithNonPKRelation>().Count());
        Assert.Equal(2, _realm.All<NonPrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenRelationIsNull_ShouldClearLink()
    {
        var first = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "has child",
            OtherObject = new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "child"
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        var updatedFirst = new PrimaryKeyWithPKRelation
        {
            Id = 1,
            StringValue = "no child"
        };

        _realm.Write(() =>
        {
            _realm.Add(updatedFirst, update: true);
        });

        Assert.Null(first.OtherObject);
        Assert.Null(updatedFirst.OtherObject);
        Assert.Null(_realm.Find<PrimaryKeyWithPKRelation>(1)!.OtherObject);
    }

    [Fact]
    public void CyclicRelations_ShouldWork()
    {
        var parent = new Parent
        {
            Id = 1,
            Name = "Peter",
        };

        parent.Child = new Child
        {
            Id = 1,
            Name = "Kate",
            Parent = parent,
        };

        _realm.Write(() =>
        {
            _realm.Add(parent, update: true);
        });

        var persistedParent = _realm.Find<Parent>(1)!;
        var persistedChild = _realm.Find<Child>(1)!;

        Assert.Equal("Peter", persistedParent.Name);
        Assert.Equal("Kate", persistedChild.Name);
        Assert.NotNull(persistedParent.Child);
        Assert.NotNull(persistedChild.Parent);
        Assert.Equal("Peter", persistedChild.Parent!.Name);
        Assert.Equal("Kate", persistedParent.Child!.Name);
    }

    [Fact]
    public void AddOrUpdate_WhenChildHasNoPKAndGrandchildHasPK_ShouldAddChildUpdateGrandchild()
    {
        var parent = new PrimaryKeyWithNonPKChildWithPKGrandChild
        {
            Id = 1,
            StringValue = "parent",
            NonPKChild = new NonPrimaryKeyWithPKRelation
            {
                StringValue = "child",
                OtherObject = new PrimaryKeyObject
                {
                    Id = 1,
                    StringValue = "grandchild"
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent, update: true);
        });

        var updatedParent = new PrimaryKeyWithNonPKChildWithPKGrandChild
        {
            Id = 1,
            StringValue = "updated parent",
            NonPKChild = new NonPrimaryKeyWithPKRelation
            {
                StringValue = "new child",
                OtherObject = new PrimaryKeyObject
                {
                    Id = 1,
                    StringValue = "updated grandchild"
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(updatedParent, update: true);
        });

        var persistedParent = _realm.Find<PrimaryKeyWithNonPKChildWithPKGrandChild>(1)!;
        Assert.Equal("updated parent", persistedParent.StringValue);
        Assert.NotNull(persistedParent.NonPKChild);
        Assert.Equal("new child", persistedParent.NonPKChild!.StringValue);
        Assert.NotNull(persistedParent.NonPKChild!.OtherObject);
        Assert.Equal("updated grandchild", persistedParent.NonPKChild!.OtherObject!.StringValue);

        Assert.Equal(1, _realm.All<PrimaryKeyWithNonPKChildWithPKGrandChild>().Count());
        Assert.Equal(2, _realm.All<NonPrimaryKeyWithPKRelation>().Count());
        Assert.Equal(1, _realm.All<PrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenPKIsIntAndNull_ShouldUpdate()
    {
        var first = new NullablePrimaryKeyObject
        {
            StringValue = "first"
        };

        _realm.Write(() => _realm.Add(first, update: true));

        var second = new NullablePrimaryKeyObject
        {
            StringValue = "second"
        };

        _realm.Write(() => _realm.Add(second, update: true));

        Assert.Equal("second", first.StringValue);
        Assert.Equal("second", second.StringValue);
        Assert.Equal(1, _realm.All<NullablePrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenPKIsStringAndNull_ShouldUpdate()
    {
        var first = new PrimaryKeyStringObject
        {
            Value = "first"
        };

        _realm.Write(() => _realm.Add(first, update: true));

        var second = new PrimaryKeyStringObject
        {
            Value = "second"
        };

        _realm.Write(() => _realm.Add(second, update: true));

        Assert.Equal("second", first.Value);
        Assert.Equal("second", second.Value);
        Assert.Equal(1, _realm.All<PrimaryKeyStringObject>().Count());
    }

    [Fact]
    public void Add_ShouldReturnPassedInObject()
    {
        var first = new Person
        {
            FirstName = "Peter"
        };

        var added = _realm.Write(() =>
        {
            return _realm.Add(first, update: false);
        });

        Assert.Same(first, added);
    }

    [Fact]
    public void AddOrUpdate_ShouldReturnPassedInObject()
    {
        var first = new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "1"
        };

        var firstAdded = _realm.Write(() =>
        {
            return _realm.Add(first, update: true);
        });

        Assert.Same(first, firstAdded);

        var second = new PrimaryKeyObject
        {
            Id = 1,
            StringValue = "2"
        };

        var secondAdded = _realm.Write(() =>
        {
            return _realm.Add(second, update: true);
        });

        Assert.Same(second, secondAdded);
        Assert.Equal("2", first.StringValue);
        Assert.Equal("2", firstAdded.StringValue);
        Assert.Equal("2", second.StringValue);
        Assert.Equal("2", secondAdded.StringValue);
    }

    [Fact]
    public void Add_ShouldReturnManaged()
    {
        var person = _realm.Write(() =>
        {
            return _realm.Add(new Person
            {
                FirstName = "Peter"
            });
        });

        Assert.True(person.IsManaged);
        Assert.Equal("Peter", person.FirstName);
    }

    [Fact]
    public void AddOrUpdate_ShouldReturnManaged()
    {
        var item = _realm.Write(() =>
        {
            return _realm.Add(new PrimaryKeyObject
            {
                Id = 1,
                StringValue = "1"
            }, update: true);
        });

        Assert.True(item.IsManaged);
        Assert.True(item.StringValue == "1");
    }

    [Theory]
    [InlineData(typeof(PrimaryKeyCharObject))]
    [InlineData(typeof(PrimaryKeyByteObject))]
    [InlineData(typeof(PrimaryKeyInt16Object))]
    [InlineData(typeof(PrimaryKeyInt32Object))]
    [InlineData(typeof(PrimaryKeyInt64Object))]
    [InlineData(typeof(PrimaryKeyNullableCharObject))]
    [InlineData(typeof(PrimaryKeyNullableByteObject))]
    [InlineData(typeof(PrimaryKeyNullableInt16Object))]
    [InlineData(typeof(PrimaryKeyNullableInt32Object))]
    [InlineData(typeof(PrimaryKeyNullableInt64Object))]
    [InlineData(typeof(PrimaryKeyStringObject))]
    public void Add_WhenPKIsDefaultAndDuplicate_ShouldThrow(Type type)
    {
        Assert.Throws<RealmDuplicatePrimaryKeyValueException>(() =>
        {
            _realm.Write(() =>
            {
                _realm.Add((IRealmObject)Activator.CreateInstance(type)!);
                _realm.Add((IRealmObject)Activator.CreateInstance(type)!);
            });
        });
    }

    [Fact]
    public void Add_WhenPKIsNotDefaultButDuplicate_ShouldThrow()
    {
        Assert.Throws<RealmDuplicatePrimaryKeyValueException>(() =>
        {
            _realm.Write(() =>
            {
                _realm.Add(new PrimaryKeyStringObject { Id = "1" });
                _realm.Add(new PrimaryKeyStringObject { Id = "1" });
            });
        });
    }

    [Fact]
    public void Add_WhenRequiredPropertyIsNotSet_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            _realm.Write(() =>
            {
                _realm.Add(new RequiredStringObject());
            });
        });
    }

    [Fact]
    public void AddOrUpdate_WhenObjectHasNonEmptyList_ShouldNotThrow()
    {
        /* This test verifies that updating an object that has PK and non-empty list will not throw an exception.
         * The reason it *could* throw is a limitation on core in table.cpp: Table::check_lists_are_empty.
         * The comment states:
         *     FIXME: Due to a limitation in Sync, it is not legal to change the primary
         *     key of a row that contains lists (including linklists) after those lists
         *     have been populated. This limitation may be lifted in the future, but for
         *     now it is necessary to ensure that all lists are empty before setting a
         *     primary key (by way of set_int_unique() or set_string_unique() or set_null_unique()).
         *
         * So if we set the Primary Key unnecessarily in the .NET binding, we could trigger that case. */

        var first = new PrimaryKeyWithPKList
        {
            Id = 42,
            StringValue = "value1"
        };

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1
        });

        _realm.Write(() => _realm.Add(first));

        var second = new PrimaryKeyWithPKList
        {
            Id = 42,
            StringValue = "value2"
        };

        second.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1
        });

        Assert.Null(Record.Exception(() =>
        {
            _realm.Write(() => _realm.Add(second, update: true));
        }));
    }

    [Fact]
    public void AddOrUpdate_WhenListIsNull_ShouldNotThrow()
    {
        var first = new PrimaryKeyWithPKList
        {
            Id = 42
        };

        Assert.Null(Record.Exception(() =>
        {
            _realm.Write(() => _realm.Add(first, update: true));
        }));
    }

    [Fact]
    public void AddOrUpdate_WhenNewListIsNull_ShouldNotThrow()
    {
        var first = new PrimaryKeyWithPKList
        {
            Id = 1
        };

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1
        });

        _realm.Write(() => _realm.Add(first));

        var second = new PrimaryKeyWithPKList
        {
            Id = 1
        };

        // second.listValue is null, because the getter is never invoked.
        _realm.Write(() => _realm.Add(second, update: true));

        AssertEx.Equivalent(second.ListValue, first.ListValue);

        // Verify that the original list was cleared
        Assert.Equal(0, first.ListValue.Count);

        // Verify that clearing the list hasn't deleted the item from the Realm.
        Assert.Equal(1, _realm.All<PrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenListObjectsHavePK_ShouldOverwriteList()
    {
        // Original object - has 2 elements in the list
        var first = new PrimaryKeyWithPKList
        {
            Id = 1
        };

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 1
        });

        first.ListValue.Add(new PrimaryKeyObject
        {
            Id = 2
        });

        _realm.Write(() => _realm.Add(first));

        // Object to update with - has 1 element in the list
        var second = new PrimaryKeyWithPKList
        {
            Id = 1
        };

        second.ListValue.Add(new PrimaryKeyObject
        {
            Id = 3
        });

        _realm.Write(() => _realm.Add(second, update: true));

        AssertEx.Equivalent(second.ListValue, first.ListValue);

        // Verify that the original list was replaced with the new one.
        Assert.Equal(1, first.ListValue.Count);

        // Verify that the list's sole element has the correct Id.
        Assert.Equal(3, first.ListValue[0].Id);

        // Verify that overwriting the list hasn't deleted any elements from the Realm.
        Assert.Equal(3, _realm.All<PrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenListObjectsDontHavePK_ShouldOverwriteList()
    {
        var first = new PrimaryKeyWithNoPKList
        {
            Id = 1
        };

        first.ListValue.Add(new NonPrimaryKeyObject
        {
            StringValue = "1"
        });

        _realm.Write(() => _realm.Add(first));

        var second = new PrimaryKeyWithNoPKList
        {
            Id = 1
        };

        second.ListValue.Add(new NonPrimaryKeyObject
        {
            StringValue = "2"
        });

        _realm.Write(() => _realm.Add(second, update: true));

        AssertEx.Equivalent(second.ListValue, first.ListValue);

        // Verify that the original list was replaced with the new one and not merged with it.
        Assert.Equal(1, first.ListValue.Count);

        // Verify that the list's sole element has the correct String value.
        Assert.Equal("2", first.ListValue[0].StringValue);

        // Verify that overwriting the list hasn't deleted any elements from the Realm.
        Assert.Equal(2, _realm.All<NonPrimaryKeyObject>().Count());
    }

    [Fact]
    public void AddOrUpdate_WhenObjectIsRemapped_ShouldWork()
    {
        var first = new RemappedTypeObject
        {
            Id = 1
        };

        var second = new RemappedTypeObject
        {
            Id = 2,
        };

        first.MappedLink = second;
        first.MappedList.Add(second);

        _realm.Write(() =>
        {
            _realm.Add(first, update: true);
        });

        Assert.True(first.IsManaged);
        Assert.True(second.IsManaged);
        Assert.Equal(second, first.MappedLink);
        Assert.Contains(second, first.MappedList);
        Assert.Contains(first, second.MappedBacklink);

        _realm.Write(() =>
        {
            _realm.Add(new RemappedTypeObject
            {
                Id = 1,
                MappedLink = new RemappedTypeObject
                {
                    Id = 2,
                    StringValue = "Updated"
                }
            }, update: true);
        });

        Assert.Equal("Updated", first.MappedLink.StringValue);
    }

    [Fact]
    public void Add_WhenSameRefWasDeleted_ShouldThrow()
    {
        var first = new PrimaryKeyObject
        {
            Id = 1
        };

        Assert.Throws<ArgumentException>(() =>
        {
            _realm.Write(() => _realm.Add(first));
            _realm.Write(() => _realm.Remove(first));
            _realm.Write(() => _realm.Add(first));
        });
    }

    [Fact]
    public void AddToList_WhenSameRefWasDeleted_ShouldThrow()
    {
        var first = new PrimaryKeyObject
        {
            Id = 1
        };

        Assert.Throws<ArgumentException>(() =>
        {
            _realm.Write(() => _realm.Add(first));
            _realm.Write(() => _realm.Remove(first));
            _realm.Write(() => _realm.Add(new PrimaryKeyWithPKList
            {
                ListValue = { first }
            }));
        });
    }

    [Fact]
    public void AddMany_WhenSameRefWasDeleted_ShouldThrow()
    {
        var first = new PrimaryKeyObject
        {
            Id = 1
        };

        Assert.Throws<ArgumentException>(() =>
        {
            _realm.Write(() => _realm.Add(first));
            _realm.Write(() => _realm.Remove(first));
            _realm.Write(() => _realm.Add(new[] { first }));
        });
    }

    public partial class Parent : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? Name { get; set; }

        public partial Child? Child { get; set; }
    }

    public partial class Child : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? Name { get; set; }

        public partial Parent? Parent { get; set; }
    }

    public partial class PrimaryKeyWithNonPKChildWithPKGrandChild : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial NonPrimaryKeyWithPKRelation? NonPKChild { get; set; }
    }

    public partial class NonPrimaryKeyObject : TestRealmObject
    {
        public partial string? StringValue { get; set; }
    }

    public partial class PrimaryKeyObject : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }
    }

    public partial class NullablePrimaryKeyObject : TestRealmObject
    {
        [PrimaryKey]
        public partial long? Id { get; set; }

        public partial string? StringValue { get; set; }
    }

    public partial class PrimaryKeyWithPKRelation : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial PrimaryKeyObject? OtherObject { get; set; }
    }

    public partial class PrimaryKeyWithNonPKRelation : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial NonPrimaryKeyObject? OtherObject { get; set; }
    }

    public partial class PrimaryKeyWithPKList : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial IList<PrimaryKeyObject> ListValue { get; }
    }

    public partial class PrimaryKeyWithNoPKList : TestRealmObject
    {
        [PrimaryKey]
        public partial long Id { get; set; }

        public partial string? StringValue { get; set; }

        public partial IList<NonPrimaryKeyObject> ListValue { get; }
    }

    public partial class NonPrimaryKeyWithPKRelation : TestRealmObject
    {
        public partial string? StringValue { get; set; }

        public partial PrimaryKeyObject? OtherObject { get; set; }
    }

    public partial class NonPrimaryKeyWithNonPKRelation : TestRealmObject
    {
        public partial string? StringValue { get; set; }

        public partial NonPrimaryKeyObject? OtherObject { get; set; }
    }
}
