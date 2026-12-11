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
using System.IO;
using System.Linq;
using Realms.Exceptions;
using Realms.Extensions;
using Realms.Schema;
using Xunit;
using TestEmbeddedObject = Realms.IEmbeddedObject;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class MigrationTests : RealmInstanceTest
{
    private const string FileToMigrate = "ForMigrationsToCopyAndMigrate.realm";

    [Fact]
    public void TriggerMigrationBySchemaVersion()
    {
        var config = (RealmConfiguration)RealmConfiguration.DefaultConfiguration;

        using (var realm = GetRealm())
        {
            // new database doesn't push back a version number
            Assert.Equal(0UL, realm.Config.SchemaVersion);
        }

        var config2 = config.ConfigWithPath(config.DatabasePath);
        config2.SchemaVersion = 99;

        // same path, different version, should auto-migrate quietly
        using var realm2 = GetRealm(config2);
        Assert.Equal(99UL, realm2.Config.SchemaVersion);
    }

    [Fact]
    public void TriggerMigrationBySchemaEditing()
    {
        // NOTE to regnerate the bundled database go edit the schema in Person.cs and comment/uncomment ExtraToTriggerMigration
        // running in between and saving a copy with the added field
        // this should never be needed as this test just needs the Realm to need migrating

        var triggersSchemaFieldValue = string.Empty;

        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, oldSchemaVersion) =>
            {
                Assert.Equal(99UL, oldSchemaVersion);

                var oldPeople = migration.OldRealm.DynamicApi.All("Person");
                var newPeople = migration.NewRealm.All<Person>();

                Assert.Equal(oldPeople.Count(), newPeople.Count());

                for (var i = 0; i < newPeople.Count(); i++)
                {
                    var oldPerson = oldPeople.ElementAt(i);
                    var newPerson = newPeople.ElementAt(i);

                    Assert.NotEqual(oldPerson.DynamicApi.Get<string>("TriggersSchema"), newPerson.LastName);
                    newPerson.LastName = triggersSchemaFieldValue = oldPerson.DynamicApi.Get<string>("TriggersSchema");

                    // Ensure we can still use the dynamic API during migrations
                    dynamic dynamicOldPerson = oldPeople.ElementAt(i);
                    Assert.Equal(oldPerson.DynamicApi.Get<string>("TriggersSchema"), dynamicOldPerson.TriggersSchema);
                }
            }
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        var realm = GetRealm(configuration);
        var person = realm.All<Person>().Single();
        Assert.Equal(triggersSchemaFieldValue, person.LastName);
    }

    [Fact]
    public void ExceptionInMigrationCallback()
    {
        var dummyException = new Exception();

        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (_, _) => throw dummyException
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        var ex = Assert.Throws<AggregateException>(() => GetRealm(configuration))!;
        Assert.Same(dummyException, ex.Flatten().InnerException);
    }

    [Fact]
    public void MigrationCallbackThrows_DoesNotKeepTheRealmFileOpen()
    {
        // Regression check for https://github.com/realm/realm-dotnet/issues/1357: the Realms handed to the
        // migration callback must be released even when the callback fails, so the file can be deleted.
        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, oldSchemaVersion) =>
            {
                // Touch both realms so that handles are created before failing.
                _ = migration.OldRealm.DynamicApi.All("Person").Count();
                _ = migration.NewRealm.All<Person>().Count();
                throw new InvalidOperationException("Migration failed");
            }
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        Assert.ThrowsAny<Exception>(() => Realm.GetInstance(configuration));

        Assert.Null(Record.Exception(() => Realm.DeleteRealm(configuration)));
        Assert.False(File.Exists(configuration.DatabasePath));
    }

    [Fact]
    public void MigrationCallback_WhenSchemaVersionIsUnchanged_IsNotInvoked()
    {
        var invocations = 0;
        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 1,
            MigrationCallback = (_, _) => invocations++
        };

        using (var realm = Realm.GetInstance(configuration))
        {
            realm.Write(() => realm.Add(new Person { FirstName = "Foo" }));
        }

        using (var realm = Realm.GetInstance(configuration))
        {
            Assert.Equal(1, realm.All<Person>().Count());
        }

        Assert.Equal(0, invocations);
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(configuration)));
    }

    [Fact]
    public void MigrationTriggersDelete()
    {
        var path = RealmConfiguration.DefaultConfiguration.DatabasePath;

        var oldConfig = new RealmConfiguration(path)
        {
            IsDynamic = true,
            Schema = new RealmSchema.Builder
            {
                new ObjectSchema.Builder("Person")
                {
                    Property.FromType<string>("Name")
                }
            }
        };

        using (var realm = GetRealm(oldConfig))
        {
            realm.Write(() =>
            {
                var person = realm.DynamicApi.CreateObject("Person");
                person.DynamicApi.Set("Name", "Foo");
            });
        }

        var newConfig = new RealmConfiguration(path)
        {
            IsDynamic = true,
            ShouldDeleteIfMigrationNeeded = true,
            Schema = new RealmSchema.Builder
            {
                new ObjectSchema.Builder("Person")
                {
                    Property.FromType<int>("Name")
                }
            }
        };

        using (var realm = GetRealm(newConfig))
        {
            Assert.Empty(realm.DynamicApi.All("Person"));

            realm.Write(() =>
            {
                var person = realm.DynamicApi.CreateObject("Person");
                person.DynamicApi.Set("Name", 123);
            });
        }
    }

    [Fact]
    public void MigrationRenameProperty()
    {
        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty(nameof(Person), "TriggersSchema", nameof(Person.OptionalAddress));

                var oldPeople = migration.OldRealm.DynamicApi.All("Person");
                var newPeople = migration.NewRealm.All<Person>();

                for (var i = 0; i < newPeople.Count(); i++)
                {
                    var oldPerson = oldPeople.ElementAt(i);
                    var newPerson = newPeople.ElementAt(i);

                    var oldValue = oldPerson.DynamicApi.Get<string>("TriggersSchema");
                    var newValue = newPerson.OptionalAddress;
                    Assert.Equal(oldValue, newValue);
                }
            }
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        using var realm = GetRealm(configuration);
    }

    [Fact]
    public void MigrationRenamePropertyErrors()
    {
        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty(nameof(Person), "TriggersSchema", "PropertyNotInNewSchema");
            }
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        var ex = Assert.Throws<ArgumentException>(() => GetRealm(configuration))!;
        Assert.Contains("Renamed property 'Person.PropertyNotInNewSchema' does not exist", ex.Message, StringComparison.Ordinal);

        configuration = new RealmConfiguration(configuration.DatabasePath)
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty(nameof(Person), "PropertyNotInOldSchema", nameof(Person.OptionalAddress));
            }
        };

        var ex2 = Assert.Throws<AggregateException>(() => GetRealm(configuration))!;
        Assert.Contains("Cannot rename property 'Person.PropertyNotInOldSchema' because it does not exist", ex2.Flatten().InnerException!.Message, StringComparison.Ordinal);

        configuration = new RealmConfiguration(configuration.DatabasePath)
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty("NonExistingType", "TriggersSchema", nameof(Person.OptionalAddress));
            }
        };

        ex2 = Assert.Throws<AggregateException>(() => GetRealm(configuration))!;
        Assert.Contains("Cannot rename properties for type 'NonExistingType' because it does not exist", ex2.Flatten().InnerException!.Message, StringComparison.Ordinal);

        configuration = new RealmConfiguration(configuration.DatabasePath)
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty(nameof(Person), "TriggersSchema", nameof(Person.Birthday));
            }
        };

        ex2 = Assert.Throws<AggregateException>(() => GetRealm(configuration))!;
        Assert.Contains("Cannot rename property 'Person.TriggersSchema' to 'Birthday' because it would change from type 'string' to 'date'.", ex2.Flatten().InnerException!.Message, StringComparison.Ordinal);

        configuration = new RealmConfiguration(configuration.DatabasePath)
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                migration.RenameProperty(nameof(Person), nameof(Person.Latitude), nameof(Person.Longitude));
            }
        };

        ex2 = Assert.Throws<AggregateException>(() => GetRealm(configuration))!;
        Assert.Contains("Cannot rename property 'Person.Latitude' to 'Longitude' because the source property still exists.", ex2.Flatten().InnerException!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrationRenamePropertyInvalidArguments()
    {
        var configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 100,
            MigrationCallback = (migration, _) =>
            {
                Assert.Throws<ArgumentNullException>(() => migration.RenameProperty(null!, "TriggersSchema", "OptionalAddress"));
                Assert.Throws<ArgumentNullException>(() => migration.RenameProperty("Person", null!, "OptionalAddress"));
                Assert.Throws<ArgumentNullException>(() => migration.RenameProperty("Person", "TriggersSchema", null!));

                Assert.Throws<ArgumentException>(() => migration.RenameProperty(string.Empty, "TriggersSchema", "OptionalAddress"));
                Assert.Throws<ArgumentException>(() => migration.RenameProperty("Person", string.Empty, "OptionalAddress"));
                Assert.Throws<ArgumentException>(() => migration.RenameProperty("Person", "TriggersSchema", string.Empty));
            }
        };

        TestHelpers.CopyBundledFileToDocuments(FileToMigrate, configuration.DatabasePath);

        using var realm = GetRealm(configuration);
    }

    [Fact]
    public void MigrationRemoveTypeInSchema()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 0,
            Schema = new[] { typeof(Dog), typeof(Owner), typeof(Person) },
        };

        using (GetRealm(oldRealmConfig))
        {
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(PrimaryKeyObjectIdObject), typeof(Person) },
            MigrationCallback = (migration, _) =>
            {
                migration.RemoveType(nameof(Person));
            }
        };

        var ex = Assert.Throws<AggregateException>(() => GetRealm(newRealmConfig))!;
        Assert.Contains("Attempted to remove type 'Person', that is present in the current schema", ex.Flatten().InnerException!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrationRemoveTypeNotInSchema()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 0,
            Schema = new[] { typeof(Dog), typeof(Owner), typeof(Person) },
        };

        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new Person { FirstName = "Maria" });
            });
        }

        var migrationCallbackCalled = false;
        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(Dog), typeof(Owner) },
            MigrationCallback = (migration, _) =>
            {
                migrationCallbackCalled = true;

                var migrationResultNotInSchema = migration.RemoveType("NotInSchemaType");
                Assert.False(migrationResultNotInSchema);

                var migrationResult = migration.RemoveType(nameof(Person));
                Assert.True(migrationResult);

                // Removed type in oldRealm is still available for the duration of the migration
                var oldPeople = migration.OldRealm.DynamicApi.All("Person");
                var oldPerson = oldPeople.First();

                Assert.Equal(1, oldPeople.Count());
                Assert.Equal("Maria", oldPerson.DynamicApi.Get<string>("FirstName"));
            }
        };

        using (var newRealm = GetRealm(newRealmConfig))
        {
            Assert.True(migrationCallbackCalled);

            // This just means that "Person" is not in the schema that we pass in the config, but we're not sure it has been removed.
            Assert.False(newRealm.Schema.TryFindObjectSchema("Person", out _));
        }

        var newRealmDynamicConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            IsDynamic = true,
        };

        using var newRealmDynamic = GetRealm(newRealmDynamicConfig);

        // This means that "Person" is not in the schema anymore, as we retrieve it directly from core.
        Assert.False(newRealmDynamic.Schema.TryFindObjectSchema("Person", out _));
    }

    [Fact]
    public void MigrationRemoveTypeInvalidArguments()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            SchemaVersion = 0,
            Schema = new[] { typeof(Dog), typeof(Owner), typeof(Person) },
        };

        using (GetRealm(oldRealmConfig))
        {
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(PrimaryKeyObjectIdObject), typeof(Person) },
            MigrationCallback = (migration, _) =>
            {
                Assert.Throws<ArgumentNullException>(() => migration.RemoveType(null!));
                Assert.Throws<ArgumentException>(() => migration.RemoveType(string.Empty));
            }
        };

        using var realm = GetRealm(newRealmConfig);
    }

    [Fact]
    public void Migration_WhenDone_DisposesAllObjectsAndLists()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        using (GetRealm(config))
        {
        }

        AllTypesObject standaloneObject = null!;
        EmbeddedAllTypesObject embeddedObject = null!;
        RealmList<string> list = null!;
        RealmSet<string> set = null!;
        RealmDictionary<string> dict = null!;
        RealmResults<AllTypesObject> query = null!;

        var newConfig = new RealmConfiguration(config.DatabasePath)
        {
            SchemaVersion = 1,
            MigrationCallback = (migration, _) =>
            {
                standaloneObject = migration.NewRealm.Add(new AllTypesObject { RequiredStringProperty = string.Empty });
                Assert.True(standaloneObject.IsValid);
                Assert.True(standaloneObject.IsManaged);
                Assert.Equal(0, standaloneObject.Int32Property);

                embeddedObject = new EmbeddedAllTypesObject();
                migration.NewRealm.Add(new ObjectWithEmbeddedProperties
                {
                    AllTypesObject = embeddedObject
                });

                Assert.True(embeddedObject.IsValid);
                Assert.True(embeddedObject.IsManaged);
                Assert.Equal(0, embeddedObject.Int32Property);

                var collectionObject = migration.NewRealm.Add(new CollectionsObject());
                list = (RealmList<string>)collectionObject.StringList;
                list.Add("foo");
                Assert.True(list.IsValid);
                Assert.Equal("foo", list[0]);
                Assert.Equal(1, list.Count);

                set = (RealmSet<string>)collectionObject.StringSet;
                set.Add("foo");
                Assert.True(set.IsValid);
                Assert.Equal("foo", set[0]);
                Assert.Equal(1, set.Count);

                dict = (RealmDictionary<string>)collectionObject.StringDict;
                dict.Add("foo", "bar");
                Assert.True(dict.IsValid);
                Assert.Equal("foo", dict[0].Key);
                Assert.Equal(1, dict.Count);

                query = (RealmResults<AllTypesObject>)migration.NewRealm.All<AllTypesObject>();
                Assert.True(query.IsValid);
                Assert.NotNull(query[0]);
                Assert.Equal(1, query.Count);
            }
        };

        using (Realm.GetInstance(newConfig))
        {
            // Here we should see all objects accessed during the migration get disposed, even though
            // newRealm is still open.
            Assert.False(standaloneObject.IsValid);
            Assert.True(standaloneObject.IsManaged);
            Assert.Throws<RealmClosedException>(() => _ = standaloneObject.Int32Property);
            Assert.True(standaloneObject.GetObjectHandle()!.IsClosed);

            Assert.False(embeddedObject.IsValid);
            Assert.True(embeddedObject.IsManaged);
            Assert.Throws<RealmClosedException>(() => _ = embeddedObject.Int32Property);
            Assert.True(embeddedObject.GetObjectHandle()!.IsClosed);

            Assert.False(list.IsValid);
            Assert.Throws<RealmClosedException>(() => _ = list[0]);
            Assert.True(list.Handle.Value.IsClosed);

            Assert.False(set.IsValid);
            Assert.Throws<RealmClosedException>(() => _ = set[0]);
            Assert.True(set.Handle.Value.IsClosed);

            Assert.False(dict.IsValid);
            Assert.Throws<RealmClosedException>(() => _ = dict[0]);
            Assert.True(dict.Handle.Value.IsClosed);

            Assert.False(query.IsValid);
            Assert.Throws<RealmClosedException>(() => _ = query[0]);
            Assert.True(query.ResultsHandle.IsClosed);
        }

        Assert.Null(Record.Exception(() => Realm.DeleteRealm(newConfig)));
    }

    [Fact]
    public void Migration_NewRealm_Remove()
    {
        // Reported in https://github.com/realm/realm-dotnet/issues/2587
        var config = (RealmConfiguration)RealmConfiguration.DefaultConfiguration;

        using (var realm = GetRealm())
        {
            realm.Write(() =>
            {
                for (var i = 0; i < 10; i++)
                {
                    realm.Add(new IntPropertyObject
                    {
                        Int = i
                    });

                    realm.Add(new RequiredStringObject
                    {
                        String = i.ToString()
                    });
                }
            });
        }

        var config2 = config.ConfigWithPath(config.DatabasePath);
        config2.SchemaVersion = 1;
        config2.MigrationCallback = (migration, oldSchemaVersion) =>
        {
            Assert.Equal(0UL, oldSchemaVersion);

            var intObjects = migration.NewRealm.All<IntPropertyObject>();
            var stringObjects = migration.NewRealm.All<RequiredStringObject>();

            // Delete all even values
            for (var i = 0; i < 10; i += 2)
            {
                var intObject = intObjects.Single(o => o.Int == i);
                var stringObject = stringObjects.Single(o => o.String == i.ToString());

                migration.NewRealm.Remove(intObject);
                migration.NewRealm.Remove(stringObject);
            }
        };

        // same path, different version, should auto-migrate quietly
        using var realm2 = GetRealm(config2);

        var expected = new[] { 1, 3, 5, 7, 9 };

        Assert.Equal(expected, realm2.All<IntPropertyObject>().ToArray().Select(o => o.Int));
        Assert.Equal(expected, realm2.All<RequiredStringObject>().ToArray().Select(o => int.Parse(o.String)));
    }

    [Fact]
    public void Migration_ChangePrimaryKey_Dynamic()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = 123,
                    StringValue = "123"
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            MigrationCallback = (migration, _) =>
            {
                var value = migration.NewRealm.DynamicApi.Find(nameof(IntPrimaryKeyWithValueObject), 123)!;
                value.DynamicApi.Set("_id", 456);
            }
        };

        using var realm = GetRealm(newRealmConfig);

        var obj123 = realm.Find<IntPrimaryKeyWithValueObject>(123);
        var obj456 = realm.Find<IntPrimaryKeyWithValueObject>(456);

        Assert.Null(obj123);
        Assert.NotNull(obj456);
        Assert.Equal("123", obj456!.StringValue);
    }

    [Fact]
    public void Migration_ChangePrimaryKey_Static()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = 123,
                    StringValue = "123"
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            MigrationCallback = (migration, _) =>
            {
                var value = migration.NewRealm.Find<IntPrimaryKeyWithValueObject>(123)!;
                value.Id = 456;
            }
        };

        using var realm = GetRealm(newRealmConfig);

        var obj123 = realm.Find<IntPrimaryKeyWithValueObject>(123);
        var obj456 = realm.Find<IntPrimaryKeyWithValueObject>(456);

        Assert.Null(obj123);
        Assert.NotNull(obj456);
        Assert.Equal("123", obj456!.StringValue);
    }

    [Fact]
    public void Migration_ChangePrimaryKeyType()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { typeof(ObjectV1) }
        };

        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new ObjectV1
                {
                    Id = 1,
                    Value = "foo"
                });

                oldRealm.Add(new ObjectV1
                {
                    Id = 2,
                    Value = "bar"
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(ObjectV2) },
            MigrationCallback = (migration, _) =>
            {
                foreach (var oldObj in migration.OldRealm.DynamicApi.All("Object"))
                {
                    var newObj = (ObjectV2)migration.NewRealm.ResolveReference(ThreadSafeReference.Create(oldObj))!;
                    newObj.Id = oldObj.DynamicApi.Get<int>("Id").ToString();
                }
            }
        };

        using var realm = GetRealm(newRealmConfig);

        AssertEx.Equivalent(new[] { "foo", "bar" }, realm.All<ObjectV2>().AsEnumerable().Select(o => o.Value));
        AssertEx.Equivalent(new[] { "1", "2" }, realm.All<ObjectV2>().AsEnumerable().Select(o => o.Id));
    }

    [Fact]
    public void Migration_ChangePrimaryKey_WithDuplicates_Throws()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = 1,
                    StringValue = "1"
                });
                oldRealm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = 2,
                    StringValue = "2"
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            MigrationCallback = (migration, _) =>
            {
                var value = migration.NewRealm.Find<IntPrimaryKeyWithValueObject>(1)!;
                value.Id = 2;
            }
        };

        var ex = Assert.Throws<RealmMigrationException>(() => GetRealm(newRealmConfig))!;
        Assert.Contains($"{nameof(IntPrimaryKeyWithValueObject)}._id", ex.Message, StringComparison.Ordinal);

        // Ensure we haven't messed up the data
        using var oldRealmAgain = GetRealm(oldRealmConfig);

        var obj1 = oldRealmAgain.Find<IntPrimaryKeyWithValueObject>(1)!;
        var obj2 = oldRealmAgain.Find<IntPrimaryKeyWithValueObject>(2)!;

        Assert.Equal("1", obj1.StringValue);
        Assert.Equal("2", obj2.StringValue);
    }

    [Fact]
    public void Migration_ToEmbedded_DuplicatesObjects()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { typeof(ObjectV1), typeof(ObjectContainerV1) }
        };

        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                var obj = oldRealm.Add(new ObjectV1
                {
                    Id = 1,
                    Value = "foo"
                });

                oldRealm.Add(new ObjectContainerV1
                {
                    Value = "container1",
                    Link = obj,
                    List = { obj, obj }
                });

                var obj2 = oldRealm.Add(new ObjectV1
                {
                    Id = 2,
                    Value = "bar"
                });

                oldRealm.Add(new ObjectContainerV1
                {
                    Value = "container2",
                    Link = obj,
                    List = { obj2, obj2, obj }
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(ObjectContainerEmbedded), typeof(ObjectEmbedded) },
        };

        using var newRealm = GetRealm(newRealmConfig);
        var container = newRealm.All<ObjectContainerEmbedded>().Single(c => c.Value == "container1");

        Assert.NotNull(container.Link);
        Assert.Equal("foo", container.Link!.Value);
        AssertEx.Equivalent(new[] { "foo", "foo" }, container.List.Select(l => l.Value));

        var container2 = newRealm.All<ObjectContainerEmbedded>().Single(c => c.Value == "container2");
        Assert.NotNull(container2.Link);
        Assert.Equal("foo", container2.Link!.Value);
        AssertEx.Equivalent(new[] { "bar", "bar", "foo" }, container2.List.Select(l => l.Value));

        Assert.Equal(7, newRealm.AllEmbedded<ObjectEmbedded>().Count());
    }

    [Fact]
    public void Migration_ToEmbedded_DeletesOrphans()
    {
        var oldRealmConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { typeof(ObjectV1), typeof(ObjectContainerV1) }
        };

        using (var oldRealm = GetRealm(oldRealmConfig))
        {
            oldRealm.Write(() =>
            {
                var obj = oldRealm.Add(new ObjectV1
                {
                    Id = 1,
                    Value = "foo"
                });

                oldRealm.Add(new ObjectV1
                {
                    Id = 2,
                    Value = "bar"
                });

                oldRealm.Add(new ObjectContainerV1
                {
                    Value = "container",
                    Link = obj
                });
            });
        }

        var newRealmConfig = new RealmConfiguration(oldRealmConfig.DatabasePath)
        {
            SchemaVersion = 1,
            Schema = new[] { typeof(ObjectContainerEmbedded), typeof(ObjectEmbedded) },
        };

        using var newRealm = GetRealm(newRealmConfig);
        var container = newRealm.All<ObjectContainerEmbedded>().Single();

        Assert.Equal("container", container.Value);
        Assert.Equal("foo", container.Link!.Value);

        Assert.Equal(1, newRealm.AllEmbedded<ObjectEmbedded>().Count());
        Assert.False(newRealm.AllEmbedded<ObjectEmbedded>().Any(e => e.Value == "bar"));
    }

    [Fact]
    public void Migration_FindInNewRealm_WhenObjectIsDeleted_ReturnsNull()
    {
        var oldConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[]
            {
                typeof(Dotnet_3597_Old)
            }
        };

        using (var oldRealm = GetRealm(oldConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new Dotnet_3597_Old { FloatProp = 1, IntProp = 1 });
                oldRealm.Add(new Dotnet_3597_Old { FloatProp = 2, IntProp = 2 });
            });
        }

        var newConfig = new RealmConfiguration(oldConfig.DatabasePath)
        {
            Schema = new[]
            {
                typeof(Dotnet_3597)
            },
            SchemaVersion = 2,
            MigrationCallback = (migration, _) =>
            {
                var oldObjects = migration.OldRealm.DynamicApi.All(nameof(Dotnet_3597)).ToArray();
                var old1 = oldObjects.First(o => o.DynamicApi.Get<int>("IntProp") == 1);
                var old2 = oldObjects.First(o => o.DynamicApi.Get<int>("IntProp") == 2);

                var newObjects = migration.NewRealm.All<Dotnet_3597>().ToArray();
                var new1 = newObjects.First(o => o.IntProp == 1);
                var new2 = newObjects.First(o => o.IntProp == 2);

                Assert.Equal(new1, migration.FindInNewRealm<Dotnet_3597>(old1));
                Assert.Equal(new2, migration.FindInNewRealm<Dotnet_3597>(old2));

                migration.NewRealm.Remove(new1);

                Assert.Null(migration.FindInNewRealm<Dotnet_3597>(old1));
            }
        };

        var newRealm = GetRealm(newConfig);
        Assert.Equal(1, newRealm.All<Dotnet_3597>().Count());
    }

    // Test for https://github.com/realm/realm-dotnet/issues/3597
    [Fact]
    public void Migration_MigratesListOfFloats()
    {
        var oldConfig = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[]
            {
                typeof(Dotnet_3597_Old)
            }
        };

        using (var oldRealm = GetRealm(oldConfig))
        {
            oldRealm.Write(() =>
            {
                oldRealm.Add(new Dotnet_3597_Old
                {
                    FloatProp = 3.14f,
                    FloatList =
                    {
                        1,
                        2,
                        -1.23f
                    }
                });
            });
        }

        var newConfig = new RealmConfiguration(oldConfig.DatabasePath)
        {
            Schema = new[]
            {
                typeof(Dotnet_3597)
            },
            SchemaVersion = 2,
            MigrationCallback = (migration, _) =>
            {
                foreach (var item in migration.OldRealm.DynamicApi.All(nameof(Dotnet_3597)))
                {
                    var newItem = migration.FindInNewRealm<Dotnet_3597>(item)!;
                    newItem.FloatProp = item.DynamicApi.Get<float?>("FloatProp").ToString()!;
                    foreach (var floatValue in item.DynamicApi.GetList<float?>("FloatList"))
                    {
                        newItem.FloatList.Add(floatValue.ToString()!);
                    }
                }
            }
        };

        var newRealm = GetRealm(newConfig);

        var obj = newRealm.All<Dotnet_3597>().Single();
        Assert.Equal("3.14", obj.FloatProp);
        Assert.Equal(obj.FloatList, new[] { "1", "2", "-1.23" });
    }
}

[Explicit]
[MapTo("ObjectContainer")]
public partial class ObjectContainerV1 : TestRealmObject
{
    public partial string? Value { get; set; }

    public partial ObjectV1? Link { get; set; }

    public partial IList<ObjectV1> List { get; }
}

[Explicit]
[MapTo("ObjectContainer")]
public partial class ObjectContainerEmbedded : TestRealmObject
{
    public partial string? Value { get; set; }

    public partial ObjectEmbedded? Link { get; set; }

    public partial IList<ObjectEmbedded> List { get; }
}

[Explicit]
[MapTo("Object")]
public partial class ObjectV1 : TestRealmObject
{
    [PrimaryKey]
    public partial int Id { get; set; }

    public partial string? Value { get; set; }
}

[Explicit]
[MapTo("Object")]
public partial class ObjectV2 : TestRealmObject
{
    [PrimaryKey]
    public partial string? Id { get; set; }

    public partial string? Value { get; set; }
}

[Explicit]
[MapTo("Object")]
public partial class ObjectEmbedded : TestEmbeddedObject
{
    public partial string? Value { get; set; }
}

[Explicit]
[MapTo("Dotnet_3597")]
public partial class Dotnet_3597_Old : TestRealmObject
{
    public partial int IntProp { get; set; }

    public partial float? FloatProp { get; set; }

    public partial IList<float?> FloatList { get; }
}

[Explicit]
[MapTo("Dotnet_3597")]
public partial class Dotnet_3597 : TestRealmObject
{
    public partial int IntProp { get; set; }

    public partial string FloatProp { get; set; }

    public partial IList<string> FloatList { get; }

    public Dotnet_3597()
    {
        FloatProp = string.Empty;
    }
}
