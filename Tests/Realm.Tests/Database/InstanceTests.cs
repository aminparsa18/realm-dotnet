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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Realms.Exceptions;
using Realms.Logging;
using Realms.Schema;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class InstanceTests : RealmTest
{
    [Fact]
    public void GetInstanceTest()
    {
        // Arrange, act and "assert" that no exception is thrown, using default location
        GetRealm().Dispose();
    }

    // Repro for realm-dotnet#3726: repeated open/write/commit/dispose cycles segfaulted.
    [Fact]
    public void GetInstance_RepeatedOpenWriteDispose_DoesNotCrash()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        for (var i = 0; i < 5000; i++)
        {
            var realm = Realm.GetInstance(config);
            var transaction = realm.BeginWrite();
            realm.Add(new Person { FirstName = i.ToString() });
            transaction.Commit();
            transaction.Dispose();
            realm.Dispose();
        }

        Realm.DeleteRealm(config);
    }

    [Fact]
    public void ReadOnlyInstance_ThrowsOnRefresh()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        var realm = GetRealm(config);
        realm.Dispose();

        config.IsReadOnly = true;

        realm = GetRealm(config);
        Assert.Contains("Can't refresh an immutable Realm.", Assert.Throws<RealmInvalidTransactionException>(() => realm.Refresh()).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetTwice_ReadOnlyInstance_DoesNotThrow()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        var realm = GetRealm(config);
        realm.Dispose();

        config.IsReadOnly = true;

        _ = GetRealm(config);
        Assert.Null(Record.Exception(() => GetRealm(config)));
    }

    [Fact]
    public void InstanceIsClosedByDispose()
    {
        Realm temp;
        using (temp = GetRealm())
        {
            Assert.True(!temp.IsClosed);
        }

        Assert.True(temp.IsClosed);
    }

    [Fact]
    public void GetInstanceWithJustFilenameTest()
    {
        var filename = Guid.NewGuid().ToString();

        using (GetRealm(filename))
        {
        }
    }

    [Fact]
    public void DeleteRealmWorksIfClosed()
    {
        // Arrange
        var config = RealmConfiguration.DefaultConfiguration;
        var openRealm = GetRealm(config);

        // Act
        openRealm.Dispose();

        // Assert
        Assert.True(File.Exists(config.DatabasePath));
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(config)));
        Assert.False(File.Exists(config.DatabasePath));
    }

    [Fact]
    public void DeleteRealmWorksIfCalledMultipleTimes()
    {
        // Arrange
        var config = RealmConfiguration.DefaultConfiguration;
        var openRealm = GetRealm(config);

        // Act
        openRealm.Dispose();

        // Assert
        Assert.True(File.Exists(config.DatabasePath));
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(config)));
        Assert.False(File.Exists(config.DatabasePath));
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(config)));
    }

    [Fact]
    public void DeleteRealmWorksIfFolderDoesntExist()
    {
        var config = RealmConfiguration.DefaultConfiguration;
        var dbFolder = Path.GetDirectoryName(config.DatabasePath)!;
        var nonExistingRealm = Path.Combine(dbFolder, "idontexist", "my.realm");
        var newConfig = new RealmConfiguration(nonExistingRealm);

        Assert.Null(Record.Exception(() => Realm.DeleteRealm(newConfig)));
    }

    [Fact]
    public void GetUniqueInstancesDifferentThreads()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            Realm realm1 = null!;
            Realm realm2 = null!;
            try
            {
                // Arrange
                realm1 = GetRealm();

                // Act
                await Task.Run(() =>
                {
                    realm2 = GetRealm();
                });

                // Assert
                Assert.False(ReferenceEquals(realm1, realm2), "ReferenceEquals");
                Assert.False(realm1.IsSameInstance(realm2), "IsSameInstance");
                Assert.Equal(realm2, realm1);  // equal and same Realm but not same instance
            }
            finally
            {
                realm1.Dispose();
                realm2.Dispose();
            }
        });
    }

    [Fact]
    public void GetCachedInstancesSameThread()
    {
        // Arrange
        using var realm1 = GetRealm();
        using var realm2 = GetRealm();

        // Assert
        Assert.False(ReferenceEquals(realm1, realm2));
        Assert.Equal(realm1, realm1);  // check equality with self
        Assert.True(realm1.IsSameInstance(realm2));
        Assert.Equal(realm2, realm1);
    }

    [Fact]
    public void InstancesHaveDifferentHashes()
    {
        // Arrange
        using var realm1 = GetRealm();
        using var realm2 = GetRealm();

        // Assert
        Assert.False(ReferenceEquals(realm1, realm2));
        Assert.NotEqual(0, realm1.GetHashCode());
        Assert.NotEqual(realm2.GetHashCode(), realm1.GetHashCode());
    }

    [Fact]
    public void TransactionStateIsCorrect()
    {
        // Arrange
        using var realm1 = GetRealm();
        using var ts1 = realm1.BeginWrite();

        // Assert
        Assert.Equal(TransactionState.Running, ts1.State);
        ts1.Commit();
        Assert.Equal(TransactionState.Committed, ts1.State);
        using var ts2 = realm1.BeginWrite();
        ts2.Rollback();
        Assert.Equal(TransactionState.RolledBack, ts2.State);
    }

    [Fact]
    public void Transaction_PerformAction_WhenDisposed_Throws()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            using var realm = GetRealm();
            using var ts = realm.BeginWrite();
            ts.Dispose();

            Assert.Equal(TransactionState.RolledBack, ts.State);
            var ex = Assert.Throws<Exception>(() => ts.Commit())!;
            Assert.Contains("Cannot commit", ex.Message, StringComparison.Ordinal);

            ex = Assert.Throws<Exception>(() => ts.Rollback())!;
            Assert.Contains("Cannot roll back", ex.Message, StringComparison.Ordinal);

            ex = await TestHelpers.AssertThrows<Exception>(() => ts.CommitAsync());
            Assert.Contains("Cannot commit", ex.Message, StringComparison.Ordinal);

            // Double dispose should be a no-op
            Assert.Null(Record.Exception(() => ts.Dispose()));
        });
    }

    [Fact]
    public void TransactionStateIsCorrectAsync()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            // Arrange
            using var realm = GetRealm();
            var ts = await realm.BeginWriteAsync();

            // Assert
            Assert.Equal(TransactionState.Running, ts.State);
            await ts.CommitAsync();
            Assert.Equal(TransactionState.Committed, ts.State);
        });
    }

    [Fact]
    public void DeleteRealmFailsIfOpenSameThread()
    {
        // Arrange
        using var openRealm = GetRealm();

        // Assert
        Assert.Throws<RealmInUseException>(() => Realm.DeleteRealm(RealmConfiguration.DefaultConfiguration));
    }

    [Fact]
    public void GetInstanceShouldThrowWithBadPath()
    {
        var path = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "C:\\Windows" : "/";

        // Arrange
        Assert.Throws<RealmPermissionDeniedException>(() => GetRealm(path));
    }

    [Fact]
    public void RealmWithOneClassWritesDesiredClass()
    {
        // Arrange
        RealmConfiguration.DefaultConfiguration.Schema = new[] { typeof(LoneClass) };

        // Act
        using var lonelyRealm = GetRealm();
        lonelyRealm.Write(() =>
        {
            lonelyRealm.Add(new LoneClass
            {
                Name = "The Singular"
            });
        });

        // Assert
        Assert.Equal(1, lonelyRealm.All<LoneClass>().Count());
    }

    [Fact]
    public void RealmWithOneClassThrowsIfUseOther()
    {
        // Arrange
        RealmConfiguration.DefaultConfiguration.Schema = new[] { typeof(LoneClass) };

        // Act and assert
        using var lonelyRealm = GetRealm();

        // Can't create an object with a class not included in this Realm
        lonelyRealm.Write(() =>
        {
            Assert.Throws<ArgumentException>(() => lonelyRealm.Add(new Person()));
        });
    }

    [Fact]
    public void RealmObjectClassesOnlyAllowRealmObjects()
    {
        // Can't have classes in the list which are not RealmObjects
        var ex = Assert.Throws<ArgumentException>(() => _ = new RealmConfiguration
        {
            Schema = new[] { typeof(LoneClass), typeof(object) }
        })!;

        Assert.Contains("System.Object", ex.Message, StringComparison.Ordinal);
        Assert.Contains("must descend directly from either RealmObject or EmbeddedObject", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void Compact_ShouldReduceSize(bool encrypt, bool populate)
    {
        var config = RealmConfiguration.DefaultConfiguration;
        if (encrypt)
        {
            config.EncryptionKey = TestHelpers.GetEncryptionKey(5);
        }

        using (var realm = GetRealm(config))
        {
            if (populate)
            {
                AddDummyData(realm);
            }
        }

        var initialSize = new FileInfo(config.DatabasePath).Length;
        Assert.True(Realm.Compact(config));

        var finalSize = new FileInfo(config.DatabasePath).Length;
        Assert.True(initialSize >= finalSize);

        using (var realm = GetRealm(config))
        {
            Assert.Equal(populate ? DummyDataSize / 2 : 0, realm.All<IntPrimaryKeyWithValueObject>().Count());
        }
    }

    [Fact]
    public void Compact_WhenInTransaction_ShouldThrow()
    {
        using var realm = GetRealm();
        Assert.Throws<RealmInvalidTransactionException>(() =>
        {
            realm.Write(() =>
            {
                Realm.Compact();
            });
        });
    }

    [Fact]
    public void Compact_WhenOpenOnDifferentThread_ShouldReturnFalse()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            using var realm = GetRealm();
            AddDummyData(realm);

            var initialSize = new FileInfo(realm.Config.DatabasePath).Length;
            bool? isCompacted = null;
            await Task.Run(() =>
            {
                isCompacted = Realm.Compact(realm.Config);
            });

            Assert.False(isCompacted);
            var finalSize = new FileInfo(realm.Config.DatabasePath).Length;

            Assert.Equal(initialSize, finalSize);
        });
    }

    [Fact]
    public void Compact_WhenOpenOnSameThread_ShouldReturnTrue()
    {
        using var realm = GetRealm();

        var initialSize = new FileInfo(realm.Config.DatabasePath).Length;
        Assert.True(Realm.Compact());
        var finalSize = new FileInfo(realm.Config.DatabasePath).Length;
        Assert.True(finalSize <= initialSize, $"Expected {finalSize} <= {initialSize}");

        // Test that the Realm instance is still valid and we can write to it
        realm.Write(() =>
        {
            realm.Add(new Person());
        });
    }

    [Fact]
    public void Compact_WhenResultsAreOpen_ShouldReturnFalse()
    {
        using var realm = GetRealm();

        var token = realm.All<Person>().SubscribeForNotifications((_, changes) =>
        {
            Console.WriteLine(changes?.InsertedIndices);
        });

        Assert.False(Realm.Compact());
        token.Dispose();
    }

    [Fact]
    public void Compact_WhenShouldDeleteIfMigrationNeeded_PreservesObjects()
    {
        var config = (RealmConfiguration)RealmConfiguration.DefaultConfiguration;
        config.ShouldDeleteIfMigrationNeeded = true;

        using (var realm = GetRealm(config))
        {
            realm.Write(() =>
            {
                realm.Add(new Person
                {
                    FirstName = "Peter"
                });
            });
        }

        Assert.True(Realm.Compact(config));

        using (var realm = GetRealm(config))
        {
            Assert.Equal(1, realm.All<Person>().Count());
            Assert.Equal("Peter", realm.All<Person>().Single().FirstName);
        }
    }

    [Fact]
    public void RealmChangedShouldFireForEveryInstance()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            using var realm1 = GetRealm();
            using var realm2 = GetRealm();

            var changed1 = 0;
            realm1.RealmChanged += (_, _) =>
            {
                changed1++;
            };

            var changed2 = 0;
            realm2.RealmChanged += (_, _) =>
            {
                changed2++;
            };

            realm1.Write(() =>
            {
                realm1.Add(new Person());
            });

            await Task.Delay(50);

            Assert.Equal(1, changed1);
            Assert.Equal(1, changed2);

            Assert.Equal(1, realm1.All<Person>().Count());
            Assert.Equal(1, realm2.All<Person>().Count());

            realm2.Write(() =>
            {
                realm2.Add(new Person());
            });

            await Task.Delay(50);

            Assert.Equal(2, changed1);
            Assert.Equal(2, changed2);

            Assert.Equal(2, realm1.All<Person>().Count());
            Assert.Equal(2, realm2.All<Person>().Count());
        });
    }

    [Fact]
    public void Dispose_WhenOnTheSameThread_ShouldNotInvalidateOtherInstances()
    {
        Realm.DeleteRealm(RealmConfiguration.DefaultConfiguration);

        var realm1 = GetRealm();
        var realm2 = GetRealm();

        realm1.Write(() => realm1.Add(new Person()));
        realm1.Dispose();

        var people = realm2.All<Person>();

        Assert.Equal(1, people.Count());

        realm2.Dispose();
    }

    [Fact]
    public void Dispose_WhenCalledMultipletimes_ShouldNotInvalidateOtherInstances()
    {
        Realm.DeleteRealm(RealmConfiguration.DefaultConfiguration);

        var realm1 = GetRealm();
        var realm2 = GetRealm();

        realm1.Write(() => realm1.Add(new Person()));
        for (var i = 0; i < 5; i++)
        {
            realm1.Dispose();
        }

        var people = realm2.All<Person>();

        Assert.Equal(1, people.Count());

        realm2.Dispose();
    }

    [Fact]
    public void Dispose_WhenOnDifferentThread_ShouldNotInvalidateOtherInstances()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            Realm.DeleteRealm(RealmConfiguration.DefaultConfiguration);

            var realm1 = GetRealm();

            await Task.Run(() =>
            {
                var realm2 = GetRealm();
                realm2.Write(() => realm2.Add(new Person()));
                realm2.Dispose();
            });

            realm1.Refresh();

            var people = realm1.All<Person>();

            Assert.Equal(1, people.Count());

            realm1.Dispose();
        });
    }

    [Fact]
    public void UsingDisposedRealm_ShouldThrowObjectDisposedException()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var realm = GetRealm();
            realm.Dispose();

            Assert.True(realm.IsClosed);

            var other = GetRealm();

            Assert.Throws<ObjectDisposedException>(() => realm.Add(new Person()));
            Assert.Throws<ObjectDisposedException>(() => realm.All<Person>());
            Assert.Throws<ObjectDisposedException>(() => realm.DynamicApi.All(nameof(Person)));
            Assert.Throws<ObjectDisposedException>(() => realm.BeginWrite());
            Assert.Throws<ObjectDisposedException>(() => realm.DynamicApi.CreateObject(nameof(Person)));
            Assert.Throws<ObjectDisposedException>(() => realm.Find<Person>(0));
            Assert.Throws<ObjectDisposedException>(() => realm.GetHashCode());
            Assert.Throws<ObjectDisposedException>(() => realm.IsSameInstance(other));
            Assert.Throws<ObjectDisposedException>(() => realm.Refresh());
            Assert.Throws<ObjectDisposedException>(() => realm.Remove(new Person()));
            Assert.Throws<ObjectDisposedException>(() => realm.RemoveAll<Person>());
            Assert.Throws<ObjectDisposedException>(() => realm.Write(() => { }));

            await TestHelpers.AssertThrows<ObjectDisposedException>(() => realm.WriteAsync(() => { }));
            await TestHelpers.AssertThrows<ObjectDisposedException>(() => realm.RefreshAsync());

            other.Dispose();
        });
    }

    [Fact]
    public void GetInstanceAsync_ExecutesMigrationsInBackground()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var config = (RealmConfiguration)RealmConfiguration.DefaultConfiguration;
            config.SchemaVersion = 1;

            using (var firstRealm = GetRealm(config))
            {
                Assert.Equal(0, firstRealm.All<IntPrimaryKeyWithValueObject>().Count());
            }

            var threadId = Environment.CurrentManagedThreadId;
            var hasCompletedMigration = false;
            config.SchemaVersion = 2;
            config.MigrationCallback = (migration, _) =>
            {
                Assert.NotEqual(threadId, Environment.CurrentManagedThreadId);
                Task.Delay(300).Wait();
                migration.NewRealm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = 123
                });
                hasCompletedMigration = true;
            };

            var sw = new Stopwatch();
            sw.Start();

            using var realm = await GetRealmAsync(config, 1000);

            sw.Stop();

            Assert.True(hasCompletedMigration);
            Assert.True(sw.ElapsedMilliseconds >= 200, $"Expected {sw.ElapsedMilliseconds} >= {200}");
            Assert.Equal(1, realm.All<IntPrimaryKeyWithValueObject>().Count());
        });
    }

    [Theory]
    [Combinatorial]
    public void WriteEncryptedCopy_WhenEncryptionKeyProvided_WritesACopy([Values(true, false)] bool originalEncrypted,
                                                                         [Values(true, false)] bool copyEncrypted)
    {
        var originalConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        if (originalEncrypted)
        {
            originalConfig.EncryptionKey = TestHelpers.GetEncryptionKey(42);
        }

        var copyConfig = new RealmConfiguration(Guid.NewGuid().ToString());
        if (copyEncrypted)
        {
            copyConfig.EncryptionKey = TestHelpers.GetEncryptionKey(14);
        }

        File.Delete(copyConfig.DatabasePath);

        using var original = GetRealm(originalConfig);
        original.Write(() =>
        {
            original.Add(new Person
            {
                FirstName = "John",
                LastName = "Doe"
            });

            original.WriteCopy(copyConfig);

            using (var copy = GetRealm(copyConfig))
            {
                var copiedPerson = copy.All<Person>().Single();
                Assert.Equal("John", copiedPerson.FirstName);
                Assert.Equal("Doe", copiedPerson.LastName);
            }

            if (copyEncrypted)
            {
                var invalidConfig = new RealmConfiguration(copyConfig.DatabasePath)
                {
                    EncryptionKey = originalConfig.EncryptionKey
                };

                Assert.Throws<RealmInvalidDatabaseException>(() => GetRealm(invalidConfig));
            }
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetInstance_WhenCacheEnabled_ReturnsSameStates(bool enableCache)
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());

        Assert.True(config.EnableCache);

        config.EnableCache = enableCache;

        var stateAccessor = typeof(Realm).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!;
        using var first = GetRealm(config);
        using var second = GetRealm(config);
        Assert.True(enableCache == ReferenceEquals(stateAccessor.GetValue(first), stateAccessor.GetValue(second)));
    }

    [Fact]
    public void GetInstance_WhenDynamic_ReadsSchemaFromDisk()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { typeof(AllTypesObject), typeof(ObjectWithEmbeddedProperties), typeof(EmbeddedAllTypesObject), typeof(EmbeddedLevel1), typeof(EmbeddedLevel2), typeof(EmbeddedLevel3) }
        };

        // Create the realm and add some objects
        using (var realm = GetRealm(config))
        {
            realm.Write(() => realm.Add(new AllTypesObject
            {
                Int32Property = 42,
                RequiredStringProperty = "This is required!"
            }));

            realm.Write(() => realm.Add(new ObjectWithEmbeddedProperties
            {
                AllTypesObject = new EmbeddedAllTypesObject
                {
                    Int32Property = 24,
                    StringProperty = "This is not required!"
                }
            }));
        }

        config.IsDynamic = true;

        using var dynamicRealm = GetRealm(config);
        Assert.Equal(6, dynamicRealm.Schema.Count);

        Assert.True(dynamicRealm.Schema.TryFindObjectSchema(nameof(AllTypesObject), out var allTypesSchema));
        Assert.NotNull(allTypesSchema);
        Assert.NotEqual(ObjectSchema.ObjectType.EmbeddedObject, allTypesSchema!.BaseType);

        var hasExpectedProp = allTypesSchema.TryFindProperty(nameof(AllTypesObject.RequiredStringProperty), out var requiredStringProp);
        Assert.True(hasExpectedProp);
        Assert.Equal(PropertyType.String, requiredStringProp.Type);

        var ato = dynamicRealm.DynamicApi.All(nameof(AllTypesObject)).Single();
        Assert.Equal("This is required!", ato.DynamicApi.Get<string>(nameof(AllTypesObject.RequiredStringProperty)));

        dynamic dynamicAto = dynamicRealm.DynamicApi.All(nameof(AllTypesObject)).Single();
        Assert.Equal("This is required!", dynamicAto.RequiredStringProperty);

        Assert.True(dynamicRealm.Schema.TryFindObjectSchema(nameof(EmbeddedAllTypesObject), out var embeddedAllTypesSchema));
        Assert.NotNull(embeddedAllTypesSchema);
        Assert.Equal(ObjectSchema.ObjectType.EmbeddedObject, embeddedAllTypesSchema!.BaseType);

        Assert.True(embeddedAllTypesSchema.TryFindProperty(nameof(EmbeddedAllTypesObject.StringProperty), out var stringProp));
        Assert.Equal(PropertyType.String | PropertyType.Nullable, stringProp.Type);

        var embeddedParent = dynamicRealm.DynamicApi.All(nameof(ObjectWithEmbeddedProperties)).Single();
        var embeddedChild = embeddedParent.DynamicApi.Get<IEmbeddedObject>(nameof(ObjectWithEmbeddedProperties.AllTypesObject));
        Assert.Equal("This is not required!", embeddedChild.DynamicApi.Get<string>(nameof(EmbeddedAllTypesObject.StringProperty)));

        dynamic dynamicEmbeddedParent = dynamicRealm.DynamicApi.All(nameof(ObjectWithEmbeddedProperties)).Single();
        Assert.Equal("This is not required!", dynamicEmbeddedParent.AllTypesObject.StringProperty);
    }

    [Fact]
    public void GetInstance_WhenIsDynamic_AndOSSchemaHasEmptyTable_DoesntThrow()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            IsDynamic = true
        };

        TestHelpers.CopyBundledFileToDocuments("v6db.realm", config.DatabasePath);

        Assert.Null(Record.Exception(() =>
        {
            using var realm = GetRealm(config);
        }));
    }

    [Fact]
    public void GetInstance_WhenDynamicAndDoesntExist_ReturnsEmptySchema()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            IsDynamic = true
        };

        using var realm = GetRealm(config);
        Assert.Empty(realm.Schema);
    }

    [Theory]
    [InlineData("фоо-бар")]
    [InlineData("Λορεμ")]
    [InlineData("ლორემ")]
    [InlineData("植物")]
    [InlineData("החלל")]
    [InlineData("جمعت")]
    [InlineData("søren")]
    public void GetInstance_WhenPathContainsNonASCIICharacters_ShouldWork(string path)
    {
        var folder = Path.Combine(InteropConfig.GetDefaultStorageFolder("No error expected here"), path);
        Directory.CreateDirectory(folder);
        var realmPath = Path.Combine(folder, "my.realm");
        var config = new RealmConfiguration(realmPath);

        using var realm = GetRealm(config);
        realm.Write(() => realm.Add(new Person()));
        Assert.Equal(1, realm.All<Person>().Count());
    }

    [Fact]
    public void Freeze_FreezesTheRealm()
    {
        using var realm = GetRealm();
        realm.Write(() =>
        {
            var dog = realm.Add(new Dog
            {
                Name = "Charlie"
            });

            realm.Add(new Owner
            {
                Name = "George",
                TopDog = dog,
                ListOfDogs = { dog }
            });
        });

        using var frozenRealm = realm.Freeze();
        Assert.True(frozenRealm.IsFrozen);

        var query = frozenRealm.All<Owner>();
        Assert.True(query.AsRealmCollection().IsFrozen);

        var owner = query.Single();
        Assert.True(owner.IsFrozen);
        Assert.True(owner.TopDog!.IsFrozen);
        Assert.True(owner.ListOfDogs.AsRealmCollection().IsFrozen);
        Assert.True(owner.ListOfDogs[0].IsFrozen);
    }

    [Fact]
    public void FrozenRealm_DoesntUpdate()
    {
        using var realm = GetRealm();
        var george = realm.Write(() =>
        {
            var dog = realm.Add(new Dog
            {
                Name = "Charlie"
            });

            return realm.Add(new Owner
            {
                Name = "George",
                TopDog = dog,
                ListOfDogs = { dog }
            });
        });

        using var frozenRealm = realm.Freeze();
        realm.Write(() =>
        {
            realm.Add(new Owner
            {
                Name = "Peter"
            });

            george.Name = "George Jr.";
        });

        var owners = frozenRealm.All<Owner>();
        Assert.Equal(1, owners.Count());

        var frozenGeorge = owners.Single();
        Assert.Equal("George", frozenGeorge.Name);
    }

    [Fact]
    public void FrozenRealm_CannotWrite()
    {
        using var realm = GetRealm();
        using var frozenRealm = realm.Freeze();

        Assert.Throws<RealmFrozenException>(() => frozenRealm.Write(() => { }));
        Assert.Throws<RealmFrozenException>(() => frozenRealm.BeginWrite());
    }

    [Fact]
    public void FrozenRealm_CannotSubscribeForNotifications()
    {
        using var realm = GetRealm();
        using var frozenRealm = realm.Freeze();

        Assert.Throws<RealmFrozenException>(() => frozenRealm.RealmChanged += (_, _) => { });
    }

    [Fact]
    public void FrozenRealms_CanBeUsedAcrossThreads()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            using var realm = GetRealm();

            realm.Write(() =>
            {
                var dog = realm.Add(new Dog
                {
                    Name = "Charlie"
                });

                realm.Add(new Owner
                {
                    Name = "George",
                    TopDog = dog,
                    ListOfDogs = { dog }
                });
            });

            using var frozenRealm = realm.Freeze();

            var georgeOnThreadOne = frozenRealm.All<Owner>().Single();
            var georgeOnThreadTwo = await Task.Run(() =>
            {
                var bgGeorge = frozenRealm.All<Owner>().Single();
                Assert.Equal("George", bgGeorge.Name);
                Assert.True(georgeOnThreadOne.IsValid);
                Assert.Equal("George", georgeOnThreadOne.Name);
                return bgGeorge;
            });

            Assert.True(georgeOnThreadTwo.IsValid);
            Assert.Equal(georgeOnThreadTwo.Name, georgeOnThreadOne.Name);
        });
    }

    [Fact]
    public void FrozenRealms_ReuseParentSchemaAndMetadata()
    {
        using var realm = GetRealm();
        using var frozenRealm = realm.Freeze();

        Assert.Same(frozenRealm.Schema, realm.Schema);
        Assert.Same(frozenRealm.Metadata, realm.Metadata);
    }

    [Fact]
    public void FrozenRealms_GetGarbageCollected()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            await TestHelpers.EnsureObjectsAreCollected(() =>
            {
                using var realm = GetRealm();
                return new[] { realm.Freeze() };
            });

            // This will throw on Windows if the Realm wasn't really disposed
            Realm.DeleteRealm(RealmConfiguration.DefaultConfiguration);
        });
    }

    [Fact]
    public void Realm_Freeze_WhenFrozen_ReturnsSameInstance()
    {
        var realm = GetRealm();
        using var frozenRealm = realm.Freeze();
        Assert.False(ReferenceEquals(realm, frozenRealm));

        // Freezing a frozen realm should do nothing
        using var deepFrozenRealm = frozenRealm.Freeze();
        Assert.True(ReferenceEquals(deepFrozenRealm, frozenRealm));

        // Freezing the same Realm again should return a new instance
        using var anotherFrozenRealm = realm.Freeze();

        Assert.False(ReferenceEquals(realm, anotherFrozenRealm));
        Assert.False(ReferenceEquals(frozenRealm, anotherFrozenRealm));
    }

    [Fact]
    public void Realm_Freeze_ReadOnly()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        var realm = GetRealm(config);
        realm.Dispose();

        config.IsReadOnly = true;

        realm = GetRealm(config);
        Realm frozenRealm = null!;
        Assert.Null(Record.Exception(() => frozenRealm = realm.Freeze()));
        frozenRealm.Dispose();
    }

    [Fact]
    public void Realm_HittingMaxNumberOfVersions_Throws()
    {
#pragma warning disable CS0618 // Type or member is obsolete
        // Use legacy representation to avoid writing to the Realm when opening it as that
        // would already hit the max version limit.
        Realm.UseLegacyGuidRepresentation = true;
#pragma warning restore CS0618 // Type or member is obsolete

        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            MaxNumberOfActiveVersions = 1
        };
        var realm = GetRealm(config);

        Assert.Throws<RealmInvalidTransactionException>(() => realm.Write(() => { }));
    }

    [Fact]
    public void RealmState_GetsGarbageCollected()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            await TestHelpers.EnsureObjectsAreCollected(() =>
            {
                var stateAccessor = typeof(Realm).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!;

                using var realm = Realm.GetInstance();
                var state = stateAccessor.GetValue(realm)!;

                return new[] { state };
            });
        });
    }

    [Fact]
    public void GetInstance_WhenReadonly_TreatsAdditionalTablesAsEmpty()
    {
        var id = Guid.NewGuid().ToString();
        var config = new RealmConfiguration(id)
        {
            Schema = new[] { typeof(AllTypesObject) }
        };

        using (var realm = GetRealm(config))
        {
            realm.Write(() =>
            {
                realm.Add(new AllTypesObject { RequiredStringProperty = "abc" });
            });
        }

        var readonlyConfig = new RealmConfiguration(id)
        {
            Schema = new[] { typeof(AllTypesObject), typeof(IntPrimaryKeyWithValueObject) },
            IsReadOnly = true
        };

        using var readonlyRealm = GetRealm(readonlyConfig);
        var readonlyAtos = readonlyRealm.All<AllTypesObject>();
        Assert.Equal(1, readonlyAtos.Count());
        Assert.Equal("abc", readonlyAtos.Single().RequiredStringProperty);

        var readonlyIntObjs = readonlyRealm.All<IntPrimaryKeyWithValueObject>();
        Assert.Equal(0, readonlyIntObjs.Count());
        Assert.Equal(0, readonlyIntObjs.Where(o => o.StringValue == "abc").Count());
        Assert.Equal(0, readonlyIntObjs.Filter("StringValue = 'abc'").Count());
        Assert.Null(readonlyRealm.Find<IntPrimaryKeyWithValueObject>(123));
    }

    [Fact]
    public void GetInstance_WithManualSchema_CanReadAndWrite()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new RealmSchema.Builder
            {
                new ObjectSchema.Builder("MyType")
                {
                    Property.Primitive("IntValue", RealmValueType.Int),
                    Property.PrimitiveList("ListValue", RealmValueType.Date),
                    Property.PrimitiveSet("SetValue", RealmValueType.Guid),
                    Property.PrimitiveDictionary("DictionaryValue", RealmValueType.Double),
                    Property.Object("ObjectValue", "OtherObject"),
                    Property.ObjectList("ObjectListValue", "OtherObject"),
                    Property.ObjectSet("ObjectSetValue", "OtherObject"),
                    Property.ObjectDictionary("ObjectDictionaryValue", "OtherObject"),
                },
                new ObjectSchema.Builder("OtherObject")
                {
                    Property.Primitive("Id", RealmValueType.String, isPrimaryKey: true),
                    Property.Backlinks("MyTypes", "MyType", "ObjectValue")
                }
            }
        };

        using var realm = GetRealm(config);

        realm.Write(() =>
        {
            var other = (IRealmObject)realm.DynamicApi.CreateObject("OtherObject", "abc");
            var myType1 = realm.DynamicApi.CreateObject("MyType");
            myType1.DynamicApi.Set("IntValue", 123);
            myType1.DynamicApi.GetList<DateTimeOffset>("ListValue").Add(DateTimeOffset.UtcNow);
            myType1.DynamicApi.GetSet<Guid>("SetValue").Add(Guid.NewGuid());
            myType1.DynamicApi.GetDictionary<double>("DictionaryValue").Add("key", 123.456);
            myType1.DynamicApi.Set("ObjectValue", RealmValue.Object(other));
            myType1.DynamicApi.GetList<IRealmObject>("ObjectListValue").Add(other);
            myType1.DynamicApi.GetSet<IRealmObject>("ObjectSetValue").Add(other);
            myType1.DynamicApi.GetDictionary<IRealmObject>("ObjectDictionaryValue").Add("key", other);

            var myType2 = realm.DynamicApi.CreateObject("MyType");
            myType2.DynamicApi.Set("IntValue", 456);
            myType2.DynamicApi.GetDictionary<double>("DictionaryValue").Add("foo", 123.456);
            myType2.DynamicApi.GetDictionary<double>("DictionaryValue").Add("bar", 987.654);
            myType2.DynamicApi.Set("ObjectValue", RealmValue.Object(other));

            Assert.Throws<MissingMemberException>(() => other.DynamicApi.Set("hoho", 123));
        });

        var myTypes = realm.DynamicApi.All("MyType");
        var otherObjects = realm.DynamicApi.All("OtherObject");

        Assert.Equal(2, myTypes.Count());
        Assert.Equal(1, otherObjects.Count());

        var foundById = realm.DynamicApi.Find("OtherObject", "abc")!;
        Assert.Throws<MissingMemberException>(() => foundById.DynamicApi.Get<int>("hoho"));
        var backlinks = foundById.DynamicApi.GetBacklinks("MyTypes");

        Assert.Equal(2, backlinks.Count());
        AssertEx.Equivalent(new[] { 123, 456 }, backlinks.ToArray().Select(o => o.DynamicApi.Get<int>("IntValue")));
    }

    [Fact]
    public void GetInstance_WithMixOfManualAndTypedSchema_CanReadAndWrite()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new RealmSchema.Builder
            {
                new ObjectSchema.Builder(typeof(Person))
                {
                    Property.FromType<string>("SalesforceId"),
                    Property.FromType<IDictionary<string, string>>("Tags"),
                    Property.FromType<EmbeddedIntPropertyObject>("EmbeddedInt")
                },
                new ObjectSchema.Builder(typeof(EmbeddedIntPropertyObject))
                {
                    Property.FromType<DateTimeOffset>("LastModified")
                }
            }
        };

        using var realm = GetRealm(config);

        realm.Write(() =>
        {
            var person = realm.Add(new Person
            {
                FirstName = "John",
                LastName = "Smith"
            });

            person.DynamicApi.Set("SalesforceId", "sf-123");
            var tags = person.DynamicApi.GetDictionary<string>("Tags");
            tags["tag1"] = "abc";
            tags["tag2"] = "cde";

            var embeddedInt = new EmbeddedIntPropertyObject
            {
                Int = 999
            };

            person.DynamicApi.Set("EmbeddedInt", embeddedInt);
            embeddedInt.DynamicApi.Set("LastModified", DateTimeOffset.UtcNow);
        });

        var person = realm.All<Person>().Single();

        var sfId = person.DynamicApi.Get<string>("SalesforceId");
        Assert.Equal("sf-123", sfId);

        var embedded = person.DynamicApi.Get<EmbeddedIntPropertyObject>("EmbeddedInt");
        Assert.NotNull(embedded);
        Assert.Equal(999, embedded.Int);
        var oldLastModified = embedded.DynamicApi.Get<DateTimeOffset>("LastModified");
        Assert.True(oldLastModified <= DateTimeOffset.UtcNow, $"Expected {oldLastModified} <= {DateTimeOffset.UtcNow}");

        Task.Delay(1).Wait();

        realm.Write(() =>
        {
            embedded.DynamicApi.Set("LastModified", DateTimeOffset.UtcNow);
            embedded.Int = 111;
        });

        Assert.Equal(111, embedded.Int);
        Assert.True(embedded.DynamicApi.Get<DateTimeOffset>("LastModified") > oldLastModified, $"Expected {embedded.DynamicApi.Get<DateTimeOffset>("LastModified")} > {oldLastModified}");
    }

    [Fact]
    public void GetInstance_WithTypedSchemaWithMissingProperties_ThrowsException()
    {
        var personSchema = new ObjectSchema.Builder(typeof(Person));
        personSchema.Remove(nameof(Person.FirstName));

        var config = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { personSchema.Build() }
        };

        using var realm = GetRealm(config);

        var person = realm.Write(() => realm.Add(new Person
        {
            LastName = "Smith"
        }));

        var exGet = Assert.Throws<MissingMemberException>(() => _ = person.FirstName)!;
        Assert.Contains(nameof(Person), exGet.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Person.FirstName), exGet.Message, StringComparison.Ordinal);

        realm.Write(() =>
        {
            var exSet = Assert.Throws<MissingMemberException>(() => person.FirstName = "John")!;
            Assert.Contains(nameof(Person), exSet.Message, StringComparison.Ordinal);
            Assert.Contains(nameof(Person.FirstName), exSet.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void RealmWithFrozenObjects_WhenDeleted_DoesNotThrow()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        var realm = GetRealm(config);
        var frozenObj = realm.Write(() => realm.Add(new IntPropertyObject
        {
            Int = 1
        }).Freeze());

        frozenObj.Realm!.Dispose();
        realm.Dispose();

        Assert.True(frozenObj.Realm.IsClosed);
        Assert.True(realm.IsClosed);
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(config)));
    }

    [Fact]
    public void BeginWrite_CalledMultipleTimes_Throws()
    {
        using var realm = GetRealm();
        using var ts = realm.BeginWrite();

        Assert.Throws<RealmInvalidTransactionException>(() => realm.BeginWrite());
    }

    [Fact]
    public void Write_InsideAnActiveTransaction_Throws()
    {
        using var realm = GetRealm();
        using var ts = realm.BeginWrite();

        Assert.Throws<RealmInvalidTransactionException>(() => realm.Write(() => { }));
        Assert.Equal(TransactionState.Running, ts.State);
    }

    [Fact]
    public void WriteJoiningActiveTransaction_RollsBackWithTheOuterTransaction()
    {
        using var realm = GetRealm();

        // The documented pattern for shared code that may or may not run inside a transaction.
        static void WriteOrJoin(Realms.Realm r, Action action)
        {
            if (r.IsInTransaction)
            {
                action();
            }
            else
            {
                r.Write(action);
            }
        }

        WriteOrJoin(realm, () => realm.Add(new IntPrimaryKeyWithValueObject { Id = 1 }));
        Assert.Equal(1, realm.All<IntPrimaryKeyWithValueObject>().Count());

        using (var ts = realm.BeginWrite())
        {
            WriteOrJoin(realm, () => realm.Add(new IntPrimaryKeyWithValueObject { Id = 2 }));
            Assert.True(realm.IsInTransaction);
            Assert.Equal(2, realm.All<IntPrimaryKeyWithValueObject>().Count());

            // The inner write has no transaction of its own, so only the outer one can roll it back.
            ts.Rollback();
        }

        Assert.Equal(1, realm.All<IntPrimaryKeyWithValueObject>().Count());
    }

    [Fact]
    public void RealmDispose_DisposesActiveTransaction()
    {
        var realm = GetRealm();
        var ts = realm.BeginWrite();

        Assert.Equal(TransactionState.Running, ts.State);

        realm.Dispose();

        Assert.Equal(TransactionState.RolledBack, ts.State);
    }

    [Fact]
    public void Logger_ChangeLevel_ReflectedImmediately()
    {
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

        using var realm = GetRealm(Guid.NewGuid().ToString());

        Assert.Empty(logger.GetLog());

        // We're at info level, so we don't expect any statements.
        WriteAndVerifyLogs();

        RealmLogger.SetLogLevel(LogLevel.Debug);

        // We're at Debug level now, so we should see the write message.
        var expectedWriteLog = new Regex("Debug: DB: .* Commit of size [^ ]* done in [^ ]* us");
        WriteAndVerifyLogs(expectedWriteLog);

        // Revert back to Info level and make sure we don't log anything
        RealmLogger.SetLogLevel(LogLevel.Info);
        WriteAndVerifyLogs();

        void WriteAndVerifyLogs(Regex? expectedRegex = null)
        {
            logger.Clear();

            realm.Write(() =>
            {
                realm.Add(new IntPropertyObject());
            });

            if (expectedRegex == null)
            {
                Assert.Empty(logger.GetLog());
            }
            else
            {
                TestHelpers.AssertRegex(logger.GetLog(), expectedRegex);
            }
        }
    }

    [Fact]
    public void ParallelOpen_DoesNotThrow()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var path = Guid.NewGuid().ToString();

            var tasks = Enumerable.Range(0, 10).Select(_ =>
            {
                return Task.Run(() =>
                {
                    using var realm = GetRealm(path);
                });
            });

            await Task.WhenAll(tasks);
        });
    }

    [Fact]
    public void IsInTransaction_WhenInvokedOnADifferentThread_Throws()
    {
        var config = new RealmConfiguration(Guid.NewGuid().ToString());
        var realm = GetRealm(config);

        Task.Run(() =>
        {
            var ex = Assert.Throws<RealmException>(() => _ = realm.IsInTransaction)!;
            Assert.Contains("incorrect thread", ex.Message, StringComparison.Ordinal);
        }).Wait();
    }

    private const int DummyDataSize = 200;

    private static void AddDummyData(Realm realm)
    {
        for (var i = 0; i < DummyDataSize; i++)
        {
            realm.Write(() =>
            {
                realm.Add(new IntPrimaryKeyWithValueObject
                {
                    Id = i,
                    StringValue = "Super secret product " + i
                });
            });
        }

        for (var i = 0; i < DummyDataSize / 2; i++)
        {
            realm.Write(() =>
            {
                var item = realm.Find<IntPrimaryKeyWithValueObject>(2 * i)!;
                realm.Remove(item);
            });
        }
    }
}

public partial class LoneClass : TestRealmObject
{
    public partial string? Name { get; set; }
}
