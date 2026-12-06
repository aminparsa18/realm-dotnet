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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class InMemoryTests : RealmTest
{
    private InMemoryConfiguration _config = null!;

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _config = new InMemoryConfiguration(Guid.NewGuid().ToString());
    }

    [Fact]
    public void InMemoryRealm_WhenDeleted_RemovesAuxiliaryFiles()
    {
        using (var realm = GetRealm(_config))
        {
            realm.Write(() => realm.Add(new IntPropertyObject
            {
                Int = 42
            }));

            Assert.True(File.Exists(_config.DatabasePath));
            Assert.Equal(42, realm.All<IntPropertyObject>().Single().Int);
        }

        Assert.False(File.Exists(_config.DatabasePath));

        using (var realm = GetRealm(_config))
        {
            Assert.True(File.Exists(_config.DatabasePath));
            Assert.Empty(realm.All<IntPropertyObject>());
        }
    }

    [Fact]
    public void InMemoryRealm_ReceivesNotifications()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var tcs = new TaskCompletionSource<ChangeSet>();

            using var realm = GetRealm(_config);

            var query = realm.All<IntPropertyObject>();
            using var token = query.SubscribeForNotifications((sender, changes) =>
            {
                if (changes != null)
                {
                    tcs.TrySetResult(changes);
                }
            });

            await Task.Delay(100);

            await Task.Run(() =>
            {
                using var otherRealm = GetRealm(_config);
                otherRealm.Write(() => otherRealm.Add(new IntPropertyObject
                {
                    Int = 42
                }));
            });

            var backgroundChanges = await tcs.Task;

            Assert.NotEmpty(backgroundChanges.InsertedIndices);
            Assert.Empty(backgroundChanges.DeletedIndices);
            Assert.Empty(backgroundChanges.ModifiedIndices);
            Assert.Equal(0, backgroundChanges.InsertedIndices[0]);
        });
    }

    [Fact]
    public void InMemoryRealm_WhenMultipleInstancesOpen_DoesntDeleteData()
    {
        var first = GetRealm(_config);
        var second = GetRealm(_config);

        first.Write(() => first.Add(new IntPropertyObject
        {
            Int = 42
        }));

        Assert.True(File.Exists(_config.DatabasePath));
        Assert.Equal(42, second.All<IntPropertyObject>().Single().Int);

        first.Dispose();

        Assert.True(File.Exists(_config.DatabasePath));
        Assert.Equal(42, second.All<IntPropertyObject>().Single().Int);

        second.Dispose();

        Assert.False(File.Exists(_config.DatabasePath));
    }

    [Fact]
    public void InMemoryRealm_WhenGarbageCollected_DeletesData()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            await TestHelpers.EnsureObjectsAreCollected(() =>
            {
                var realm = Realm.GetInstance(_config);
                realm.Write(() => realm.Add(new IntPropertyObject
                {
                    Int = 42
                }));

                return new[] { realm };
            });

            // Sometimes it takes a little while for the file to be deleted
            await Task.Delay(200);

            Assert.False(File.Exists(_config.DatabasePath));

            using var realm2 = GetRealm(_config);
            Assert.Empty(realm2.All<IntPropertyObject>());
        });
    }

    [Fact]
    public void InMemoryRealmWithFrozenObjects_WhenDeleted_DoesNotThrow()
    {
        var realm = GetRealm(_config);
        var frozenObj = realm.Write(() =>
        {
            return realm.Add(new IntPropertyObject
            {
                Int = 1
            }).Freeze();
        });

        frozenObj.Realm!.Dispose();
        realm.Dispose();

        Assert.True(frozenObj.Realm.IsClosed);
        Assert.True(realm.IsClosed);
        Assert.Null(Record.Exception(() => Realm.DeleteRealm(_config)));
    }

    [Fact]
    public void InMemoryConfiguration_Identifier_ReturnsSuppliedValue()
    {
        var config = new InMemoryConfiguration("foo-bar");
        Assert.Equal("foo-bar", config.Identifier);
    }

    [Fact]
    public void InMemoryConfiguration_WithAbsolutePathIdentifier_UsesThatLocation()
    {
        var directory = Path.Combine(InteropConfig.GetDefaultStorageFolder("No writable folder"), Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);

        try
        {
            var identifier = Path.Combine(directory, "custom-in-memory");
            var config = new InMemoryConfiguration(identifier);

            Assert.Equal(identifier, config.Identifier);
            Assert.Equal(identifier, config.DatabasePath);

            using (var realm = GetRealm(config))
            {
                realm.Write(() => realm.Add(new IntPropertyObject { Int = 42 }));

                Assert.True(File.Exists(identifier));

                using var secondInstance = GetRealm(config);
                Assert.Equal(42, secondInstance.All<IntPropertyObject>().Single().Int);
            }

            Assert.False(File.Exists(identifier));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void InMemoryConfiguration_GetInstanceAsync()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            var asyncRealm = await GetRealmAsync(_config);

            asyncRealm.Write(() => asyncRealm.Add(new IntPropertyObject
            {
                Int = 42
            }));

            Assert.True(File.Exists(_config.DatabasePath));

            var syncRealm = GetRealm(_config);
            Assert.Equal(42, syncRealm.All<IntPropertyObject>().Single().Int);
        });
    }
}
