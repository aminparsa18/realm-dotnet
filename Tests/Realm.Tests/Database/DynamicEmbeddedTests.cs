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

using TestEmbeddedObject = Realms.IEmbeddedObject;
using TestRealmObject = Realms.IRealmObject;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class DynamicEmbeddedTests : RealmInstanceTest
{
    private void RunTestInAllModes(Action<Realm> test)
    {
        foreach (var isDynamic in new[] { true, false })
        {
            var config = new RealmConfiguration(Guid.NewGuid().ToString())
            {
                Schema = new[] { typeof(DynamicTask), typeof(DynamicSubTask), typeof(CompletionReport), typeof(DynamicSubSubTask) },
                IsDynamic = isDynamic
            };

            using var realm = GetRealm(config);
            test(realm);
        }
    }

    [Fact]
    public void QueryAll_WhenNoObjects_ReturnsNothing()
    {
        RunTestInAllModes(realm =>
        {
            var tasks = realm.DynamicApi.All(nameof(DynamicTask));
            Assert.Equal(0, tasks.Count());
        });
    }

    [Fact]
    public void QueryAll_ByEmbedded_Fails()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<ArgumentException>(() => realm.DynamicApi.All(nameof(DynamicSubTask)))!;
            Assert.Contains("The class DynamicSubTask represents an embedded object and thus cannot be queried directly.", ex.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void CreateObject_WhenEmbedded_CanAssignToParent()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();
            var now = DateTimeOffset.UtcNow;
            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                parent.DynamicApi.Set(nameof(DynamicTask.Summary), "do great stuff!");

                var report = realm.DynamicApi.CreateEmbeddedObjectForProperty(parent, nameof(DynamicTask.CompletionReport));
                report.DynamicApi.Set(nameof(CompletionReport.CompletionDate), now);
                parent.DynamicApi.Get<IEmbeddedObject>(nameof(DynamicTask.CompletionReport)).DynamicApi.Set(nameof(CompletionReport.Remarks), "success!");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;

            Assert.NotNull(addedParent);
            Assert.Equal("do great stuff!", addedParent.DynamicApi.Get<string>(nameof(DynamicTask.Summary)));

            var addedReport = addedParent.DynamicApi.Get<IEmbeddedObject>(nameof(DynamicTask.CompletionReport));
            Assert.NotNull(addedReport);
            Assert.Equal(now, addedReport.DynamicApi.Get<DateTimeOffset>(nameof(CompletionReport.CompletionDate)));
            Assert.Equal("success!", addedReport.DynamicApi.Get<string>(nameof(CompletionReport.Remarks)));

            var dynamicId = Guid.NewGuid().ToString();
            var dynamicNow = DateTimeOffset.UtcNow;
            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                parent.Summary = "do great stuff!";

                var report = realm.DynamicApi.CreateEmbeddedObjectForProperty(parent, nameof(DynamicTask.CompletionReport));
                report.CompletionDate = dynamicNow;
                parent.CompletionReport.Remarks = "success!";
            });

            dynamic addedDynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;

            Assert.NotNull(addedDynamicParent);
            Assert.Equal("do great stuff!", addedDynamicParent.Summary);
            Assert.NotNull(addedDynamicParent.CompletionReport);
            Assert.Equal(dynamicNow, addedDynamicParent.CompletionReport.CompletionDate);
            Assert.Equal("success!", addedDynamicParent.CompletionReport.Remarks);
        });
    }

    [Fact]
    public void ListAdd_WhenEmbedded_Throws()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var subTasks = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                    subTasks.Add(new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.AddEmbeddedObjectToList)}", ex.Message, StringComparison.Ordinal);

            var dynamicEx = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    parent.SubTasks.Add(new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.AddEmbeddedObjectToList)}", dynamicEx.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void DictionaryAdd_WhenEmbedded_Throws()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());

                    var subTasksDictionary = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));

                    subTasksDictionary.Add("foo", new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.AddEmbeddedObjectToDictionary)}", ex.Message, StringComparison.Ordinal);

            var dynamicEx = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    parent.SubTasksDictionary.Add("foo", new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.AddEmbeddedObjectToDictionary)}", dynamicEx.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ListInsert_WhenEmbedded_Throws()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var subTasks = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                    subTasks.Insert(0, new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.InsertEmbeddedObjectInList)}", ex.Message, StringComparison.Ordinal);

            var dynamicEx = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    parent.SubTasks.Insert(0, new DynamicSubTask());
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.InsertEmbeddedObjectInList)}", dynamicEx.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ListSet_WhenEmbedded_Throws()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var subTasks = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                    subTasks[0] = new DynamicSubTask();
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.SetEmbeddedObjectInList)}", ex.Message, StringComparison.Ordinal);

            var dynamicEx = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    parent.SubTasks[0] = new DynamicSubTask();
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.SetEmbeddedObjectInList)}", dynamicEx.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void DictionarySet_WhenEmbedded_Throws()
    {
        RunTestInAllModes(realm =>
        {
            var ex = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var subTasksDictionary = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
                    subTasksDictionary["foo"] = new DynamicSubTask();
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.SetEmbeddedObjectInDictionary)}", ex.Message, StringComparison.Ordinal);

            var dynamicEx = Assert.Throws<NotSupportedException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    parent.SubTasksDictionary["foo"] = new DynamicSubTask();
                });
            })!;

            Assert.Contains($"{nameof(realm.DynamicApi)}.{nameof(realm.DynamicApi.SetEmbeddedObjectInDictionary)}", dynamicEx.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void RealmAddEmbeddedObjectToList()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                var subTasks = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                var subTask = realm.DynamicApi.AddEmbeddedObjectToList(subTasks);
                subTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is subtask level 1");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var addedSubTasks = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
            Assert.NotNull(addedSubTasks);
            Assert.Equal(1, addedSubTasks.Count);
            Assert.Equal("This is subtask level 1", addedSubTasks[0].DynamicApi.Get<string>(nameof(DynamicTask.Summary)));

            realm.Write(() =>
            {
                var secondSubTask = realm.DynamicApi.AddEmbeddedObjectToList(addedSubTasks);
                secondSubTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is a second subtask level 1");

                var subSubTasks = addedSubTasks[0].DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicSubTask.SubSubTasks));
                var secondLevelSubTask = realm.DynamicApi.AddEmbeddedObjectToList(subSubTasks);
                secondLevelSubTask.DynamicApi.Set(nameof(DynamicSubSubTask.Summary), "This is subtask level 2");
            });

            addedSubTasks = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
            Assert.Equal(2, addedSubTasks.Count);
            Assert.Equal("This is a second subtask level 1", addedSubTasks[1].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal(0, addedSubTasks[1].DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicSubTask.SubSubTasks)).Count);

            var addedSubSubTasks = addedSubTasks[0].DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicSubTask.SubSubTasks));
            Assert.Equal(1, addedSubSubTasks.Count);
            Assert.Equal("This is subtask level 2", addedSubSubTasks[0].DynamicApi.Get<string>(nameof(DynamicSubSubTask.Summary)));

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);

                dynamic subTask = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);
                subTask.Summary = "This is subtask level 1";
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.NotNull(dynamicParent.SubTasks);
            Assert.Equal(1, dynamicParent.SubTasks.Count);
            Assert.Equal("This is subtask level 1", dynamicParent.SubTasks[0].Summary);

            realm.Write(() =>
            {
                dynamic secondSubTask = realm.DynamicApi.AddEmbeddedObjectToList(dynamicParent.SubTasks);
                secondSubTask.Summary = "This is a second subtask level 1";

                dynamic secondLevelSubTask = realm.DynamicApi.AddEmbeddedObjectToList(dynamicParent.SubTasks[0].SubSubTasks);
                secondLevelSubTask.Summary = "This is subtask level 2";
            });

            Assert.Equal(2, dynamicParent.SubTasks.Count);
            Assert.Equal("This is a second subtask level 1", dynamicParent.SubTasks[1].Summary);
            Assert.Equal(0, dynamicParent.SubTasks[1].SubSubTasks.Count);

            Assert.Equal(1, dynamicParent.SubTasks[0].SubSubTasks.Count);
            Assert.Equal("This is subtask level 2", dynamicParent.SubTasks[0].SubSubTasks[0].Summary);
        });
    }

    [Fact]
    public void RealmAddEmbeddedObjectToDictionary()
    {
        TestHelpers.IgnoreOnAOT("Indexing dynamic dictionaries is not supported on AOT platforms.");

        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);

                var dict = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
                var subTask = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "foo");
                subTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is subtask level 1");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var addedDict = addedParent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
            Assert.NotNull(addedDict);
            Assert.Equal(1, addedDict.Count);
            Assert.Equal("This is subtask level 1", addedDict["foo"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                var secondSubTask = realm.DynamicApi.AddEmbeddedObjectToDictionary(addedDict, "bar");
                secondSubTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is a second subtask level 1");
            });

            Assert.Equal(2, addedDict.Count);
            Assert.Equal("This is a second subtask level 1", addedDict["bar"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            if (TestHelpers.IsAOTTarget)
            {
                return;
            }

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);

                dynamic subTask = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "foo");
                subTask.Summary = "This is subtask level 1";
            });

            dynamic dynamicAddedParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.NotNull(dynamicAddedParent.SubTasksDictionary);
            Assert.Equal(1, dynamicAddedParent.SubTasksDictionary.Count);
            Assert.Equal("This is subtask level 1", dynamicAddedParent.SubTasksDictionary["foo"].Summary);

            realm.Write(() =>
            {
                dynamic secondSubTask = realm.DynamicApi.AddEmbeddedObjectToDictionary(dynamicAddedParent.SubTasksDictionary, "bar");
                secondSubTask.Summary = "This is a second subtask level 1";
            });

            Assert.Equal(2, dynamicAddedParent.SubTasksDictionary.Count);
            Assert.Equal("This is a second subtask level 1", dynamicAddedParent.SubTasksDictionary["bar"].Summary);
        });
    }

    [Fact]
    public void RealmInsertEmbeddedObjectInList()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);

                var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

                var subTask = realm.DynamicApi.InsertEmbeddedObjectInList(list, 0);
                subTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "first");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var subTasks = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

            Assert.NotNull(subTasks);
            Assert.Equal(1, subTasks.Count);
            Assert.Equal("first", subTasks[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                var insertAt0 = realm.DynamicApi.InsertEmbeddedObjectInList(subTasks, 0);
                insertAt0.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is now at 0");

                subTasks[1].DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is now at 1");

                var insertAt2 = realm.DynamicApi.InsertEmbeddedObjectInList(subTasks, 2);
                insertAt2.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is now at 2");
            });

            Assert.Equal(3, subTasks.Count);
            Assert.Equal("This is now at 0", subTasks[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("This is now at 1", subTasks[1].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("This is now at 2", subTasks[2].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);

                dynamic subTask = realm.DynamicApi.InsertEmbeddedObjectInList(parent.SubTasks, 0);
                subTask.Summary = "first";
            });

            dynamic dynamicAddedParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.NotNull(dynamicAddedParent.SubTasks);
            Assert.Equal(1, dynamicAddedParent.SubTasks.Count);
            Assert.Equal("first", dynamicAddedParent.SubTasks[0].Summary);

            realm.Write(() =>
            {
                dynamic insertAt0 = realm.DynamicApi.InsertEmbeddedObjectInList(dynamicAddedParent.SubTasks, 0);
                insertAt0.Summary = "This is now at 0";

                dynamicAddedParent.SubTasks[1].Summary = "This is now at 1";

                dynamic insertAt2 = realm.DynamicApi.InsertEmbeddedObjectInList(dynamicAddedParent.SubTasks, 2);
                insertAt2.Summary = "This is now at 2";
            });

            Assert.Equal(3, dynamicAddedParent.SubTasks.Count);
            Assert.Equal("This is now at 0", dynamicAddedParent.SubTasks[0].Summary);
            Assert.Equal("This is now at 1", dynamicAddedParent.SubTasks[1].Summary);
            Assert.Equal("This is now at 2", dynamicAddedParent.SubTasks[2].Summary);
        });
    }

    [Fact]
    public void RealmSetEmbeddedObjectInList()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);

                var subTasks = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

                var task0 = realm.DynamicApi.AddEmbeddedObjectToList(subTasks);
                var task1 = realm.DynamicApi.AddEmbeddedObjectToList(subTasks);
                var task2 = realm.DynamicApi.AddEmbeddedObjectToList(subTasks);

                task0.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at 0");
                task1.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at 1");
                task2.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at 2");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var addedSubTasks = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

            Assert.Equal(3, addedSubTasks.Count);
            Assert.Equal("initial at 0", addedSubTasks[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at 1", addedSubTasks[1].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at 2", addedSubTasks[2].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                var newAt1 = realm.DynamicApi.SetEmbeddedObjectInList(addedSubTasks, 1);
                newAt1.DynamicApi.Set(nameof(DynamicSubTask.Summary), "new at 1");
            });

            Assert.Equal(3, addedSubTasks.Count);
            Assert.Equal("initial at 0", addedSubTasks[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("new at 1", addedSubTasks[1].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at 2", addedSubTasks[2].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);

                dynamic task0 = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);
                dynamic task1 = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);
                dynamic task2 = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);

                task0.Summary = "initial at 0";
                task1.Summary = "initial at 1";
                task2.Summary = "initial at 2";
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.Equal(3, dynamicParent.SubTasks.Count);
            Assert.Equal("initial at 0", dynamicParent.SubTasks[0].Summary);
            Assert.Equal("initial at 1", dynamicParent.SubTasks[1].Summary);
            Assert.Equal("initial at 2", dynamicParent.SubTasks[2].Summary);

            realm.Write(() =>
            {
                dynamic newAt1 = realm.DynamicApi.SetEmbeddedObjectInList(dynamicParent.SubTasks, 1);
                newAt1.Summary = "new at 1";
            });

            Assert.Equal(3, dynamicParent.SubTasks.Count);
            Assert.Equal("initial at 0", dynamicParent.SubTasks[0].Summary);
            Assert.Equal("new at 1", dynamicParent.SubTasks[1].Summary);
            Assert.Equal("initial at 2", dynamicParent.SubTasks[2].Summary);
        });
    }

    [Fact]
    public void RealmSetEmbeddedObjectInDictionary()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);

                var dict = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
                var task0 = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "a");
                var task1 = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "b");
                var task2 = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "c");

                task0.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at a");
                task1.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at b");
                task2.DynamicApi.Set(nameof(DynamicSubTask.Summary), "initial at c");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var subTasks = addedParent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
            Assert.Equal(3, subTasks.Count);

            Assert.Equal("initial at a", subTasks["a"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at b", subTasks["b"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at c", subTasks["c"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                var newAt1 = realm.DynamicApi.SetEmbeddedObjectInDictionary(subTasks, "b");
                newAt1.DynamicApi.Set(nameof(DynamicSubTask.Summary), "new at b");
            });

            Assert.Equal(3, subTasks.Count);
            Assert.Equal("initial at a", subTasks["a"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("new at b", subTasks["b"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));
            Assert.Equal("initial at c", subTasks["c"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            if (TestHelpers.IsAOTTarget)
            {
                return;
            }

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);

                dynamic task0 = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "a");
                dynamic task1 = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "b");
                dynamic task2 = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "c");

                task0.Summary = "initial at a";
                task1.Summary = "initial at b";
                task2.Summary = "initial at c";
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.Equal(3, dynamicParent.SubTasksDictionary.Count);

            Assert.Equal("initial at a", dynamicParent.SubTasksDictionary["a"].Summary);
            Assert.Equal("initial at b", dynamicParent.SubTasksDictionary["b"].Summary);
            Assert.Equal("initial at c", dynamicParent.SubTasksDictionary["c"].Summary);

            realm.Write(() =>
            {
                dynamic newAt1 = realm.DynamicApi.SetEmbeddedObjectInDictionary(dynamicParent.SubTasksDictionary, "b");
                newAt1.Summary = "new at b";
            });

            Assert.Equal(3, dynamicParent.SubTasksDictionary.Count);
            Assert.Equal("initial at a", dynamicParent.SubTasksDictionary["a"].Summary);
            Assert.Equal("new at b", dynamicParent.SubTasksDictionary["b"].Summary);
            Assert.Equal("initial at c", dynamicParent.SubTasksDictionary["c"].Summary);
        });
    }

    [Fact]
    public void RealmSetEmbeddedObjectInList_WhenOutOfBounds_Throws()
    {
        RunTestInAllModes(realm =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                    realm.DynamicApi.SetEmbeddedObjectInList(list, 0);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                    realm.DynamicApi.SetEmbeddedObjectInList(list, -1);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    realm.DynamicApi.SetEmbeddedObjectInList(parent.SubTasks, 0);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    realm.DynamicApi.SetEmbeddedObjectInList(parent.SubTasks, -1);
                });
            });
        });
    }

    [Fact]
    public void RealmAddEmbeddedObjectInDictionary_WhenDuplicateKeys_Throws()
    {
        RunTestInAllModes(realm =>
        {
            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var dict = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
                    realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "foo");
                    realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "foo");
                });
            });

            Assert.Throws<ArgumentException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "foo");
                    realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "foo");
                });
            });
        });
    }

    [Fact]
    public void RealmInsertEmbeddedObjectInList_WhenOutOfBounds_Throws()
    {
        RunTestInAllModes(realm =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

                    // Insert at list.Count works like Add
                    realm.DynamicApi.InsertEmbeddedObjectInList(list, 1);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

                    realm.DynamicApi.SetEmbeddedObjectInList(list, -1);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());

                    // Insert at list.Count works like Add
                    realm.DynamicApi.InsertEmbeddedObjectInList(parent.SubTasks, 1);
                });
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                realm.Write(() =>
                {
                    dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), Guid.NewGuid().ToString());
                    realm.DynamicApi.SetEmbeddedObjectInList(parent.SubTasks, -1);
                });
            });
        });
    }

    [Fact]
    public void List_RemoveAt()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));

                var first = realm.DynamicApi.AddEmbeddedObjectToList(list);
                var second = realm.DynamicApi.AddEmbeddedObjectToList(list);

                first.DynamicApi.Set(nameof(DynamicSubTask.Summary), "first");
                second.DynamicApi.Set(nameof(DynamicSubTask.Summary), "second");
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var list = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
            Assert.Equal(2, list.Count);

            realm.Write(() =>
            {
                list.RemoveAt(0);
            });

            Assert.Equal(1, list.Count);
            Assert.Equal("second", list[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                dynamic first = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);
                dynamic second = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);

                first.Summary = "first";
                second.Summary = "second";
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.Equal(2, dynamicParent.SubTasks.Count);

            realm.Write(() =>
            {
                dynamicParent.SubTasks.RemoveAt(0);
            });

            Assert.Equal(1, dynamicParent.SubTasks.Count);
            Assert.Equal("second", dynamicParent.SubTasks[0].Summary);
        });
    }

    [Fact]
    public void List_Remove()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            var second = realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                var list = parent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                var first = realm.DynamicApi.AddEmbeddedObjectToList(list);
                var second = realm.DynamicApi.AddEmbeddedObjectToList(list);

                first.DynamicApi.Set(nameof(DynamicSubTask.Summary), "first");
                second.DynamicApi.Set(nameof(DynamicSubTask.Summary), "second");

                return second;
            });

            var addedParent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var subTasks = addedParent.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
            Assert.Equal(2, subTasks.Count);

            realm.Write(() =>
            {
                subTasks.Remove(second);
            });

            Assert.Equal(1, subTasks.Count);
            Assert.Equal("first", subTasks[0].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                subTasks.Remove(subTasks[0]);
            });

            Assert.Equal(0, subTasks.Count);

            var dynamicId = Guid.NewGuid().ToString();

            dynamic dynamicSecond = realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                dynamic first = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);
                dynamic second = realm.DynamicApi.AddEmbeddedObjectToList(parent.SubTasks);

                first.Summary = "first";
                second.Summary = "second";

                return second;
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.Equal(2, dynamicParent.SubTasks.Count);

            realm.Write(() =>
            {
                dynamicParent.SubTasks.Remove(dynamicSecond);
            });

            Assert.Equal(1, dynamicParent.SubTasks.Count);
            Assert.Equal("first", dynamicParent.SubTasks[0].Summary);

            realm.Write(() =>
            {
                dynamicParent.SubTasks.Remove(dynamicParent.SubTasks[0]);
            });

            Assert.Equal(0, dynamicParent.SubTasks.Count);
        });
    }

    [Fact]
    public void Dictionary_Remove()
    {
        TestHelpers.IgnoreOnAOT("Indexing dynamic dictionaries is not supported on AOT platforms.");

        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();

            var second = realm.Write(() =>
            {
                var parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                var dict = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
                var first = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "first");
                var second = realm.DynamicApi.AddEmbeddedObjectToDictionary(dict, "second");

                first.DynamicApi.Set(nameof(DynamicSubTask.Summary), "first");
                second.DynamicApi.Set(nameof(DynamicSubTask.Summary), "second");

                return second;
            });

            var parent = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var dict = parent.DynamicApi.GetDictionary<IEmbeddedObject>(nameof(DynamicTask.SubTasksDictionary));
            Assert.Equal(2, dict.Count);

            realm.Write(() =>
            {
                dict.Remove("second");
            });

            Assert.Equal(1, dict.Count);
            Assert.Equal("first", dict["first"].DynamicApi.Get<string>(nameof(DynamicSubTask.Summary)));

            realm.Write(() =>
            {
                dict.Remove("first");
            });

            Assert.Equal(0, dict.Count);

            var dynamicId = Guid.NewGuid().ToString();

            realm.Write(() =>
            {
                dynamic parent = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                dynamic first = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "first");
                dynamic second = realm.DynamicApi.AddEmbeddedObjectToDictionary(parent.SubTasksDictionary, "second");

                first.Summary = "first";
                second.Summary = "second";
            });

            dynamic dynamicParent = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            Assert.Equal(2, dynamicParent.SubTasksDictionary.Count);

            realm.Write(() =>
            {
                dynamicParent.SubTasksDictionary.Remove("second");
            });

            Assert.Equal(1, dynamicParent.SubTasksDictionary.Count);
            Assert.Equal("first", dynamicParent.SubTasksDictionary["first"].Summary);

            realm.Write(() =>
            {
                dynamicParent.SubTasksDictionary.Remove("first");
            });

            Assert.Equal(0, dynamicParent.SubTasksDictionary.Count);
        });
    }

    [Fact]
    public void Embedded_Backlinks()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();
            realm.Write(() =>
            {
                var task = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                task.DynamicApi.Set(nameof(DynamicTask.Summary), "This is the task");

                var subTasks = task.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks));
                var subTask = realm.DynamicApi.AddEmbeddedObjectToList(subTasks);
                subTask.DynamicApi.Set(nameof(DynamicSubTask.Summary), "This is level 1 subtask");

                var subSubTasks = task.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubSubTasks));
                _ = realm.DynamicApi.AddEmbeddedObjectToList(subSubTasks);

                var subTaskSubSubTasks = subTask.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicSubTask.SubSubTasks));
                _ = realm.DynamicApi.AddEmbeddedObjectToList(subTaskSubSubTasks);
            });

            var addedTask = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var addedSubTask = addedTask.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubTasks))[0];
            var addedSubSubTask1 = addedTask.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicTask.SubSubTasks))[0];
            var addedSubSubTask2 = addedSubTask.DynamicApi.GetList<IEmbeddedObject>(nameof(DynamicSubTask.SubSubTasks))[0];

            var parentTask1 = addedSubSubTask1.DynamicApi.GetBacklinks(nameof(DynamicSubSubTask.ParentTask));
            var parentSubTask1 = addedSubSubTask1.DynamicApi.GetBacklinks(nameof(DynamicSubSubTask.ParentSubTask));
            Assert.Equal(1, parentTask1.Count());
            Assert.Equal(0, parentSubTask1.Count());
            Assert.Equal(addedTask, parentTask1.Single());

            var parentTask2 = addedSubSubTask2.DynamicApi.GetBacklinks(nameof(DynamicSubSubTask.ParentTask));
            var parentSubTask2 = addedSubSubTask2.DynamicApi.GetBacklinks(nameof(DynamicSubSubTask.ParentSubTask));
            Assert.Equal(0, parentTask2.Count());
            Assert.Equal(1, parentSubTask2.Count());
            Assert.Equal(addedSubTask, parentSubTask2.Single());

            var dynamicId = Guid.NewGuid().ToString();
            realm.Write(() =>
            {
                dynamic task = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                task.Summary = "This is the task";

                dynamic subTask = realm.DynamicApi.AddEmbeddedObjectToList(task.SubTasks);
                subTask.Summary = "This is level 1 subtask";

                _ = realm.DynamicApi.AddEmbeddedObjectToList(task.SubSubTasks);
                _ = realm.DynamicApi.AddEmbeddedObjectToList(subTask.SubSubTasks);
            });

            dynamic dynamicTask = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            dynamic dynamicSubTask = dynamicTask.SubTasks[0];
            dynamic dynamicSubSubTask1 = dynamicTask.SubSubTasks[0];
            dynamic dynamicSubSubTask2 = dynamicSubTask.SubSubTasks[0];

            Assert.Equal(1, dynamicSubSubTask1.ParentTask.Count);
            Assert.Equal(0, dynamicSubSubTask1.ParentSubTask.Count);
            Assert.Equal(dynamicTask, ((IQueryable<IRealmObject>)dynamicSubSubTask1.ParentTask).Single());

            Assert.Equal(0, dynamicSubSubTask2.ParentTask.Count);
            Assert.Equal(1, dynamicSubSubTask2.ParentSubTask.Count);
            Assert.Equal(dynamicSubTask, ((IQueryable<IEmbeddedObject>)dynamicSubSubTask2.ParentSubTask).Single());
        });
    }

    [Fact]
    public void Embedded_DynamicBacklinks()
    {
        RunTestInAllModes(realm =>
        {
            var id = Guid.NewGuid().ToString();
            realm.Write(() =>
            {
                var task = realm.DynamicApi.CreateObject(nameof(DynamicTask), id);
                task.DynamicApi.Set(nameof(DynamicTask.Summary), "This is the task");

                var report = realm.DynamicApi.CreateEmbeddedObjectForProperty(task, nameof(DynamicTask.CompletionReport));
                report.DynamicApi.Set(nameof(CompletionReport.Remarks), "ok");
            });

            var addedTask = realm.DynamicApi.Find(nameof(DynamicTask), id)!;
            var addedReport = addedTask.DynamicApi.Get<IEmbeddedObject>(nameof(DynamicTask.CompletionReport));

            var reportParents = addedReport.DynamicApi.GetBacklinksFromType(nameof(DynamicTask), nameof(CompletionReport));
            Assert.Equal(1, reportParents.Count());
            Assert.Equal(addedTask, reportParents.Single());

            var dynamicId = Guid.NewGuid().ToString();
            realm.Write(() =>
            {
                dynamic task = realm.DynamicApi.CreateObject(nameof(DynamicTask), dynamicId);
                task.Summary = "This is the task";

                dynamic report = realm.DynamicApi.CreateEmbeddedObjectForProperty(task, nameof(DynamicTask.CompletionReport));
                report.Remarks = "ok";
            });

            dynamic dynamicTask = realm.DynamicApi.Find(nameof(DynamicTask), dynamicId)!;
            dynamic dynamicReport = dynamicTask.CompletionReport;

            IQueryable<dynamic> dynamicParents = dynamicReport.DynamicApi.GetBacklinksFromType(nameof(DynamicTask), nameof(CompletionReport));
            Assert.Equal(1, dynamicParents.Count());
            Assert.Equal(dynamicTask, dynamicParents.Single());
        });
    }
}

public partial class DynamicTask : TestRealmObject
{
    [PrimaryKey]
    public partial string? Id { get; set; }

    public partial string? Summary { get; set; }

    public partial CompletionReport? CompletionReport { get; set; }

    public partial IList<DynamicSubTask> SubTasks { get; }

    public partial IList<DynamicSubSubTask> SubSubTasks { get; }

    public partial IDictionary<string, DynamicSubTask?> SubTasksDictionary { get; }
}

public partial class DynamicSubTask : TestEmbeddedObject
{
    public partial string? Summary { get; set; }

    public partial CompletionReport? CompletionReport { get; set; }

    public partial IList<DynamicSubSubTask> SubSubTasks { get; }
}

public partial class DynamicSubSubTask : TestEmbeddedObject
{
    public partial string? Summary { get; set; }

    // Singular because we only expect 1
    [Backlink(nameof(DynamicSubTask.SubSubTasks))]
    public partial IQueryable<DynamicSubTask> ParentSubTask { get; }

    [Backlink(nameof(DynamicTask.SubSubTasks))]
    public partial IQueryable<DynamicTask> ParentTask { get; }
}

public partial class CompletionReport : TestEmbeddedObject
{
    public partial DateTimeOffset CompletionDate { get; set; }

    public partial string? Remarks { get; set; }
}
