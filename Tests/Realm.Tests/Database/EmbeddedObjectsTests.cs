////////////////////////////////////////////////////////////////////////////
//
// Copyright 2020 Realm Inc.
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
using System.Reflection;
using MongoDB.Bson;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class EmbeddedObjectsTests : RealmInstanceTest
{
    [Fact]
    public void EmbeddedObject_WhenUnmanaged_CanGetAndSetProperties()
    {
        var obj = new ObjectWithEmbeddedProperties
        {
            AllTypesObject = CreateEmbeddedAllTypesObject()
        };

        obj.ListOfAllTypesObjects.Add(new EmbeddedAllTypesObject());
        obj.RecursiveObject = new EmbeddedLevel1
        {
            String = "first",
            Child = new EmbeddedLevel2
            {
                String = "second",
                Child = new EmbeddedLevel3
                {
                    String = "third"
                }
            },
            Children =
            {
                new EmbeddedLevel2
                {
                    String = "I'm in a list",
                    Child = new EmbeddedLevel3
                    {
                        String = "child in a list"
                    },
                    Children =
                    {
                        new EmbeddedLevel3
                        {
                            String = "children in a list"
                        }
                    }
                }
            }
        };
        obj.DictionaryOfAllTypesObjects.Add("foo", new EmbeddedAllTypesObject());

        Assert.Equal(1.4f, obj.AllTypesObject.NullableSingleProperty);
        Assert.Equal(1, obj.ListOfAllTypesObjects.Count);
        Assert.Equal(1, obj.DictionaryOfAllTypesObjects.Count);
        Assert.True(obj.DictionaryOfAllTypesObjects.ContainsKey("foo"));
        Assert.Equal("first", obj.RecursiveObject.String);
        Assert.Equal("second", obj.RecursiveObject.Child.String);
        Assert.Equal("third", obj.RecursiveObject.Child.Child.String);
        Assert.Equal("child in a list", obj.RecursiveObject.Children[0].Child!.String);
        Assert.Equal("children in a list", obj.RecursiveObject.Children[0].Children[0].String);
    }

    [Fact]
    public void EmbeddedParent_CanBeAddedToRealm()
    {
        var embedded = CreateEmbeddedAllTypesObject();
        var parent = new ObjectWithEmbeddedProperties
        {
            AllTypesObject = embedded
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(parent.IsManaged);
        Assert.True(parent.AllTypesObject.IsManaged);
        Assert.True(embedded.IsManaged);

        var copy = CreateEmbeddedAllTypesObject();

        var properties = typeof(EmbeddedAllTypesObject).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(p => !p.HasCustomAttribute<BacklinkAttribute>())
            .Intersect(typeof(EmbeddedAllTypesObject.IEmbeddedAllTypesObjectAccessor)
            .GetProperties());

        foreach (var prop in properties)
        {
            Assert.Equal(prop.GetValue(copy), prop.GetValue(parent.AllTypesObject));
        }
    }

    [Fact]
    public void EmbeddedParent_CanBeAddedWhenPropertyIsNull()
    {
        var parent = new ObjectWithEmbeddedProperties();
        Assert.Null(parent.AllTypesObject);

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(parent.IsManaged);
        Assert.Null(parent.AllTypesObject);
        Assert.Empty(parent.ListOfAllTypesObjects);
    }

    [Fact]
    public void EmbeddedParent_CanOverwriteEmbeddedProperty()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            AllTypesObject = new EmbeddedAllTypesObject
            {
                DoubleProperty = 123.456
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var firstEmbedded = parent.AllTypesObject;
        Assert.True(firstEmbedded.IsManaged);
        Assert.True(firstEmbedded.IsValid);

        _realm.Write(() =>
        {
            parent.AllTypesObject = new EmbeddedAllTypesObject
            {
                DoubleProperty = -987.654
            };
        });

        Assert.Equal(-987.654, parent.AllTypesObject.DoubleProperty);

        Assert.True(firstEmbedded.IsManaged);
        Assert.False(firstEmbedded.IsValid);
    }

    [Fact]
    public void EmbeddedParent_WithList_CanBeAddedToRealm()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            ListOfAllTypesObjects =
            {
                new EmbeddedAllTypesObject
                {
                    Int32Property = 1
                },
                new EmbeddedAllTypesObject
                {
                    Int32Property = 2
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(parent.IsManaged);
        Assert.True(parent.ListOfAllTypesObjects.AsRealmCollection().IsValid);
        Assert.Equal(2, parent.ListOfAllTypesObjects.Count);
        Assert.Equal(1, parent.ListOfAllTypesObjects[0].Int32Property);
        Assert.Equal(2, parent.ListOfAllTypesObjects[1].Int32Property);
    }

    [Fact]
    public void EmbeddedParent_WithDictionary_CanBeAddedToRealm()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            DictionaryOfAllTypesObjects =
            {
                ["first"] = new EmbeddedAllTypesObject
                {
                    Int32Property = 1
                },
                ["second"] = new EmbeddedAllTypesObject
                {
                    Int32Property = 2
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(parent.IsManaged);
        Assert.True(parent.DictionaryOfAllTypesObjects.AsRealmCollection().IsValid);
        Assert.Equal(2, parent.DictionaryOfAllTypesObjects.Count);
        Assert.True(parent.DictionaryOfAllTypesObjects.ContainsKey("first"));
        Assert.True(parent.DictionaryOfAllTypesObjects.ContainsKey("second"));
        Assert.Equal(1, parent.DictionaryOfAllTypesObjects["first"]!.Int32Property);
        Assert.Equal(2, parent.DictionaryOfAllTypesObjects["second"]!.Int32Property);
    }

    [Fact]
    public void ListOfEmbeddedObjects_CanAddItems()
    {
        var parent = new ObjectWithEmbeddedProperties();
        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var list = parent.ListOfAllTypesObjects;
        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.Add(new EmbeddedAllTypesObject
            {
                DecimalProperty = 123.456M
            });
        });

        Assert.Same(list, parent.ListOfAllTypesObjects);
        Assert.Equal(1, list.Count);
        Assert.Equal(123.456M, list[0].DecimalProperty);
    }

    [Fact]
    public void DictionaryOfEmbeddedObjects_CanAddItems()
    {
        var parent = new ObjectWithEmbeddedProperties();
        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var dict = parent.DictionaryOfAllTypesObjects;
        _realm.Write(() =>
        {
            parent.DictionaryOfAllTypesObjects.Add("first", new EmbeddedAllTypesObject
            {
                DecimalProperty = 123.456M
            });
        });

        Assert.Same(dict, parent.DictionaryOfAllTypesObjects);
        Assert.Equal(1, dict.Count);
        Assert.True(dict.ContainsKey("first"));
        Assert.Equal(123.456M, dict["first"]!.DecimalProperty);
    }

    [Fact]
    public void ListOfEmbeddedObjects_CanInsertItems()
    {
        var parent = new ObjectWithEmbeddedProperties();
        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var list = parent.ListOfAllTypesObjects;
        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.Insert(0, new EmbeddedAllTypesObject
            {
                DecimalProperty = 123.456M
            });
        });

        Assert.Equal(1, list.Count);
        Assert.Equal(123.456M, list[0].DecimalProperty);

        _realm.Write(() =>
        {
            list.Insert(0, new EmbeddedAllTypesObject
            {
                DecimalProperty = 456.789M
            });
        });

        Assert.Equal(2, list.Count);
        Assert.Equal(456.789M, list[0].DecimalProperty);
        Assert.Equal(123.456M, list[1].DecimalProperty);

        _realm.Write(() =>
        {
            list.Insert(1, new EmbeddedAllTypesObject
            {
                DecimalProperty = 0
            });
        });

        Assert.Equal(3, list.Count);
        Assert.Equal(456.789M, list[0].DecimalProperty);
        Assert.Equal(0, list[1].DecimalProperty);
        Assert.Equal(123.456M, list[2].DecimalProperty);
    }

    [Fact]
    public void ListOfEmbeddedObjects_CanSetItems()
    {
        var parent = new ObjectWithEmbeddedProperties();
        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var list = parent.ListOfAllTypesObjects;
        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.Add(new EmbeddedAllTypesObject
            {
                StringProperty = "first"
            });
        });

        Assert.Equal(1, list.Count);

        var firstItem = list[0];
        Assert.Equal("first", firstItem.StringProperty);

        _realm.Write(() =>
        {
            list[0] = new EmbeddedAllTypesObject
            {
                StringProperty = "updated"
            };
        });

        Assert.Equal(1, list.Count);
        Assert.False(firstItem.IsValid);
        Assert.Equal("updated", list[0].StringProperty);
    }

    [Fact]
    public void DictionaryOfEmbeddedObjects_CanSetItems()
    {
        var parent = new ObjectWithEmbeddedProperties();
        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var dict = parent.DictionaryOfAllTypesObjects;
        _realm.Write(() =>
        {
            parent.DictionaryOfAllTypesObjects.Add("a", new EmbeddedAllTypesObject
            {
                StringProperty = "first"
            });
        });

        Assert.Equal(1, dict.Count);

        var firstItem = dict["a"]!;
        Assert.Equal("first", firstItem.StringProperty);

        _realm.Write(() =>
        {
            dict["a"] = new EmbeddedAllTypesObject
            {
                StringProperty = "updated"
            };
        });

        Assert.Equal(1, dict.Count);
        Assert.False(firstItem.IsValid);
        Assert.Equal("updated", dict["a"]!.StringProperty);
    }

    [Fact]
    public void ListOfEmbeddedObjects_WhenItemIsRemoved_GetsDeleted()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            ListOfAllTypesObjects = { new EmbeddedAllTypesObject() }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(1, parent.ListOfAllTypesObjects.Count);

        var firstItem = parent.ListOfAllTypesObjects[0];

        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.Remove(firstItem);
        });

        Assert.Equal(0, parent.ListOfAllTypesObjects.Count);
        Assert.False(firstItem.IsValid);

        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.Add(new EmbeddedAllTypesObject());
        });

        Assert.Equal(1, parent.ListOfAllTypesObjects.Count);

        var secondItem = parent.ListOfAllTypesObjects[0];

        _realm.Write(() =>
        {
            parent.ListOfAllTypesObjects.RemoveAt(0);
        });

        Assert.Equal(0, parent.ListOfAllTypesObjects.Count);
        Assert.False(secondItem.IsValid);
    }

    [Fact]
    public void DictionaryOfEmbeddedObjects_WhenItemIsRemoved_GetsDeleted()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            DictionaryOfAllTypesObjects = { ["abc"] = new EmbeddedAllTypesObject() }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(1, parent.DictionaryOfAllTypesObjects.Count);

        var firstItem = parent.DictionaryOfAllTypesObjects["abc"];

        _realm.Write(() =>
        {
            parent.DictionaryOfAllTypesObjects.Remove("abc");
        });

        Assert.Equal(0, parent.DictionaryOfAllTypesObjects.Count);
        Assert.False(firstItem!.IsValid);

        _realm.Write(() =>
        {
            parent.DictionaryOfAllTypesObjects.Add("boo", new EmbeddedAllTypesObject());
        });

        Assert.Equal(1, parent.DictionaryOfAllTypesObjects.Count);

        var secondItem = parent.DictionaryOfAllTypesObjects["boo"];

        _realm.Write(() =>
        {
            parent.DictionaryOfAllTypesObjects.Remove(new KeyValuePair<string, EmbeddedAllTypesObject?>("boo", secondItem));
        });

        Assert.Equal(0, parent.DictionaryOfAllTypesObjects.Count);
        Assert.False(secondItem!.IsValid);
    }

    [Fact]
    public void Embedded_AddingALinkToManaged_Fails()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1 { String = "a" }
        };

        var parent2 = new ObjectWithEmbeddedProperties();

        _realm.Write(() =>
        {
            _realm.Add(parent);
            _realm.Add(parent2);
        });

        var ex = Assert.Throws<RealmException>(() =>
        {
            _realm.Write(() =>
            {
                parent2.RecursiveObject = parent.RecursiveObject;
            });
        })!;
        Assert.Contains("Can't link to an embedded object that is already managed.", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RecursiveEmbeddedList_AddingALinkToItself_Fails()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                String = "a",
                Child = new EmbeddedLevel2()
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var ex = Assert.Throws<RealmException>(() =>
        {
            _realm.Write(() =>
            {
                parent.RecursiveObject.Children.Add(parent.RecursiveObject.Child);
            });
        })!;
        Assert.Equal("Can't add to the collection an embedded object that is already managed.", ex.Message);
    }

    [Fact]
    public void RecursiveEmbedded_WhenDifferentReferences_Succeeds()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                String = "a",
                Child = new EmbeddedLevel2
                {
                    String = "b"
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(parent.RecursiveObject.IsManaged);
        Assert.Equal("a", parent.RecursiveObject.String);
        Assert.True(parent.RecursiveObject.Child.IsManaged);
        Assert.Equal("b", parent.RecursiveObject.Child.String);
        Assert.Null(parent.RecursiveObject.Child.Child);

        _realm.Write(() =>
        {
            parent.RecursiveObject.Child.Child = new EmbeddedLevel3
            {
                String = "c"
            };
        });

        Assert.True(parent.RecursiveObject.Child.Child!.IsManaged);
        Assert.Equal("c", parent.RecursiveObject.Child.Child.String);
    }

    [Fact]
    public void EmbeddedParent_AddOrUpdate_DeletesOldChild()
    {
        var primaryKey = ObjectId.GenerateNewId();

        var parent = new ObjectWithEmbeddedProperties
        {
            PrimaryKey = primaryKey,
            AllTypesObject = new EmbeddedAllTypesObject { StringProperty = "A" }
        };

        var firstChild = parent.AllTypesObject;

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.True(firstChild.IsValid);
        Assert.True(firstChild.IsManaged);

        var updatingParent = new ObjectWithEmbeddedProperties
        {
            PrimaryKey = primaryKey,
            AllTypesObject = new EmbeddedAllTypesObject { StringProperty = "B" }
        };

        _realm.Write(() =>
        {
            _realm.Add(updatingParent, update: true);
        });

        Assert.False(firstChild.IsValid);
        Assert.True(firstChild.IsManaged);

        Assert.Equal("B", updatingParent.AllTypesObject.StringProperty);
        Assert.Equal("B", parent.AllTypesObject.StringProperty);
    }

    [Fact]
    public void EmbeddedObject_WhenDeleted_IsRemovedFromParent()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            AllTypesObject = new EmbeddedAllTypesObject(),
            ListOfAllTypesObjects =
            {
                new EmbeddedAllTypesObject(),
                new EmbeddedAllTypesObject { StringProperty = "this will survive" }
            }
        };

        _realm.Write(() =>
                {
                    _realm.Add(parent);
                });

        var directLink = parent.AllTypesObject;
        var listLink = parent.ListOfAllTypesObjects[0];

        _realm.Write(() =>
        {
            _realm.Remove(directLink);
            _realm.Remove(listLink);
        });

        Assert.Null(parent.AllTypesObject);
        Assert.Equal(1, parent.ListOfAllTypesObjects.Count);
        Assert.Equal("this will survive", parent.ListOfAllTypesObjects[0].StringProperty);
    }

    [Fact]
    public void EmbeddedParent_AddOrUpdate_DeletesOldChildren()
    {
        var primaryKey = ObjectId.GenerateNewId();

        var parent = new ObjectWithEmbeddedProperties
        {
            PrimaryKey = primaryKey,
            ListOfAllTypesObjects =
            {
                new EmbeddedAllTypesObject { StringProperty = "A" }
            }
        };

        var firstChild = parent.ListOfAllTypesObjects[0];

        _realm.Write(() =>
        {
            _realm.Add(parent, update: true);
        });

        Assert.True(firstChild.IsValid);
        Assert.True(firstChild.IsManaged);

        var updatingParent = new ObjectWithEmbeddedProperties
        {
            PrimaryKey = primaryKey,
            ListOfAllTypesObjects =
            {
                new EmbeddedAllTypesObject { StringProperty = "B" }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(updatingParent, update: true);
        });

        Assert.False(firstChild.IsValid);
        Assert.True(firstChild.IsManaged);

        Assert.Equal("B", parent.ListOfAllTypesObjects.Single().StringProperty);
        Assert.Equal("B", updatingParent.ListOfAllTypesObjects.Single().StringProperty);
    }

    [Fact]
    public void EmbeddedObject_WhenDeleted_DeletesDependentTree()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                Child = new EmbeddedLevel2
                {
                    Children =
                    {
                        new EmbeddedLevel3()
                    }
                },
                Children =
                {
                    new EmbeddedLevel2
                    {
                        Child = new EmbeddedLevel3()
                    }
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var previousEmbedded1 = _realm.AllEmbedded<EmbeddedLevel1>().ToArray();
        Assert.Equal(1, previousEmbedded1.Length);
        var previousEmbedded2 = _realm.AllEmbedded<EmbeddedLevel2>().ToArray();
        Assert.Equal(2, previousEmbedded2.Length);
        var previousEmbedded3 = _realm.AllEmbedded<EmbeddedLevel3>().ToArray();
        Assert.Equal(2, previousEmbedded3.Length);

        _realm.Write(() =>
        {
            parent.RecursiveObject = new EmbeddedLevel1();
        });

        foreach (var previous in previousEmbedded3)
        {
            Assert.False(previous.IsValid);
        }

        Assert.Equal(1, _realm.AllEmbedded<EmbeddedLevel1>().Count());
        Assert.Equal(0, _realm.AllEmbedded<EmbeddedLevel2>().Count());
        Assert.Equal(0, _realm.AllEmbedded<EmbeddedLevel3>().Count());
    }

    [Fact]
    public void EmbeddedObject_WhenParentAccessed_ReturnsParent()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                Child = new EmbeddedLevel2
                {
                    Child = new EmbeddedLevel3()
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(parent.RecursiveObject.Parent, parent);

        var firstChild = parent.RecursiveObject;
        Assert.Equal(firstChild.Child.Parent, firstChild);

        var secondChild = firstChild.Child;
        Assert.Equal(secondChild.Child.Parent, secondChild);
    }

    [Fact]
    public void EmbeddedObject_WhenParentAccessedInList_ReturnsParent()
    {
        var parent = new ObjectWithEmbeddedProperties();
        parent.ListOfAllTypesObjects.Add(new EmbeddedAllTypesObject());

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(parent.ListOfAllTypesObjects.Single().Parent, parent);
    }

    [Fact]
    public void EmbeddedObject_WhenParentAccessedInDictionary_ReturnsParent()
    {
        var parent = new ObjectWithEmbeddedProperties();
        parent.DictionaryOfAllTypesObjects.Add("child", new EmbeddedAllTypesObject());

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(parent.DictionaryOfAllTypesObjects["child"]!.Parent, parent);
    }

    [Fact]
    public void EmbeddedObjectUnmanaged_WhenParentAccessed_ReturnsNull()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                Child = new EmbeddedLevel2
                {
                    Child = new EmbeddedLevel3()
                }
            }
        };

        Assert.Null(parent.RecursiveObject.Parent);

        var firstChild = parent.RecursiveObject;
        Assert.Null(firstChild.Child.Parent);

        var secondChild = firstChild.Child;
        Assert.Null(secondChild.Child.Parent);
    }

    [Fact]
    public void NonEmbeddedObject_WhenParentAccessed_Throws()
    {
        var topLevel = new IntPropertyObject
        {
            Int = 1
        };

        _realm.Write(() =>
        {
            _realm.Add(topLevel);
        });

        // Objects not implementing IEmbeddedObject will not have the "Parent" field,
        // but the "GetParent" method is still accessible on its accessor. It should
        // throw as it should not be used for such objects.
        Assert.Throws<InvalidOperationException>(() => ((IRealmObjectBase)topLevel).Accessor.GetParent());
    }

    [Fact]
    public void StaticBacklinks()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            AllTypesObject = CreateEmbeddedAllTypesObject()
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        Assert.Equal(1, parent.AllTypesObject.ContainersObjects.Count());
        Assert.Equal(parent, parent.AllTypesObject.ContainersObjects.Single());
    }

    [Fact]
    public void DynamicBacklinks()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                String = "level 1",
                Child = new EmbeddedLevel2
                {
                    String = "level 2"
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var topLevelBacklinks = parent.RecursiveObject.DynamicApi.GetBacklinksFromType(nameof(ObjectWithEmbeddedProperties), nameof(ObjectWithEmbeddedProperties.RecursiveObject));
        Assert.Equal(1, topLevelBacklinks.Count());
        Assert.Equal(parent, topLevelBacklinks.Single());

        var secondLevelBacklinks = parent.RecursiveObject.Child.DynamicApi.GetBacklinksFromType(nameof(EmbeddedLevel1), nameof(EmbeddedLevel1.Child));
        Assert.Equal(1, secondLevelBacklinks.Count());
        Assert.Equal(parent.RecursiveObject, secondLevelBacklinks.Single());

        // This should be empty because no objects link to it via .Children
        var secondLevelChildrenBacklinks = parent.RecursiveObject.Child.DynamicApi.GetBacklinksFromType(nameof(EmbeddedLevel1), nameof(EmbeddedLevel1.Children));
        Assert.Equal(0, secondLevelChildrenBacklinks.Count());
    }

    [Fact]
    public void DynamicBacklinks_NewAPI()
    {
        var parent = new ObjectWithEmbeddedProperties
        {
            RecursiveObject = new EmbeddedLevel1
            {
                String = "level 1",
                Child = new EmbeddedLevel2
                {
                    String = "level 2"
                }
            }
        };

        _realm.Write(() =>
        {
            _realm.Add(parent);
        });

        var topLevelBacklinks = parent.RecursiveObject.DynamicApi.GetBacklinksFromType(nameof(ObjectWithEmbeddedProperties), nameof(ObjectWithEmbeddedProperties.RecursiveObject));
        Assert.Equal(1, topLevelBacklinks.Count());

        var parentViaBacklinks = topLevelBacklinks.Single();
        Assert.Equal(parent, parentViaBacklinks);

        var recursiveObjViaBacklinks = parentViaBacklinks.DynamicApi.Get<IRealmObjectBase>(nameof(ObjectWithEmbeddedProperties.RecursiveObject));
        Assert.Equal(parent.RecursiveObject, recursiveObjViaBacklinks);
        Assert.Equal("level 1", recursiveObjViaBacklinks.DynamicApi.Get<string>(nameof(EmbeddedLevel1.String)));

        dynamic dynamicParentViaBacklinks = topLevelBacklinks.Single();
        Assert.Equal(parent, dynamicParentViaBacklinks);

        var dynamicRecursiveObjViaBacklinks = dynamicParentViaBacklinks.RecursiveObject;

        Assert.Equal(parent.RecursiveObject, dynamicRecursiveObjViaBacklinks);
        Assert.Equal("level 1", dynamicRecursiveObjViaBacklinks.String);

        var secondLevelBacklinks = parent.RecursiveObject.Child.DynamicApi.GetBacklinksFromType(nameof(EmbeddedLevel1), nameof(EmbeddedLevel1.Child));
        Assert.Equal(1, secondLevelBacklinks.Count());
        Assert.Equal(parent.RecursiveObject, secondLevelBacklinks.Single());

        // This should be empty because no objects link to it via .Children
        var secondLevelChildrenBacklinks = parent.RecursiveObject.Child.DynamicApi.GetBacklinksFromType(nameof(EmbeddedLevel1), nameof(EmbeddedLevel1.Children));
        Assert.Equal(0, secondLevelChildrenBacklinks.Count());
    }

    [Fact]
    public void EmbeddedObject_WhenReassignedToSameValue_IsNoOp()
    {
        var parent = _realm.Write(() =>
        {
            return _realm.Add(new ObjectWithEmbeddedProperties
            {
                RecursiveObject = new EmbeddedLevel1
                {
                    String = "abc"
                }
            });
        });

        var child = parent.RecursiveObject;
        Assert.Null(Record.Exception(() => _realm.Write(() =>
        {
            parent.RecursiveObject = child;
        })));

        Assert.Equal("abc", parent.RecursiveObject!.String);
    }

    private static EmbeddedAllTypesObject CreateEmbeddedAllTypesObject()
    {
        return new EmbeddedAllTypesObject
        {
            BooleanProperty = true,
            ByteCounterProperty = 2,
            ByteProperty = 5,
            CharProperty = 'b',
            DateTimeOffsetProperty = new DateTimeOffset(2020, 1, 2, 5, 6, 3, 2, TimeSpan.Zero),
            Decimal128Property = 2432546.52435893468943943643M,
            DecimalProperty = 234324.2139123912041M,
            DoubleProperty = 432.321,
            Int16CounterProperty = 123,
            Int16Property = 546,
            Int32CounterProperty = 324,
            Int32Property = 549,
            Int64CounterProperty = 943829483486934,
            Int64Property = 90439604934069,
            NullableBooleanProperty = null,
            NullableByteCounterProperty = 1,
            NullableByteProperty = null,
            NullableCharProperty = 'b',
            NullableDateTimeOffsetProperty = null,
            NullableDecimal128Property = 123.567M,
            NullableDecimalProperty = null,
            NullableDoubleProperty = 24.6,
            NullableInt16CounterProperty = null,
            NullableInt16Property = 2,
            NullableInt32CounterProperty = 98,
            NullableInt32Property = null,
            NullableInt64CounterProperty = 4,
            NullableInt64Property = null,
            NullableSingleProperty = 1.4f,
            SingleProperty = 1.6f,
            StringProperty = "abcd"
        };
    }
}
