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
using Realms.Exceptions;
using Xunit;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database
{
    [Preserve(AllMembers = true)]
    public class ConfigurationTests : RealmInstanceTest
    {
        protected override bool OverrideDefaultConfig => false;

        [Fact]
        public void DefaultConfigurationShouldHaveValidPath()
        {
            // Arrange
            var config = RealmConfiguration.DefaultConfiguration;

            // Assert
            Assert.True(Path.IsPathRooted(config.DatabasePath));
        }

        [Fact]
        public void CanSetConfigurationPartialPath()
        {
            // Arrange
            var config = ((RealmConfiguration)RealmConfiguration.DefaultConfiguration).ConfigWithPath("jan" + Path.DirectorySeparatorChar + "docs" + Path.DirectorySeparatorChar);

            // Assert
            Assert.True(Path.IsPathRooted(config.DatabasePath));
            Assert.EndsWith(Path.Combine("jan", "docs", "default.realm"), config.DatabasePath, StringComparison.Ordinal);
        }

        [Fact]
        public void PathIsCanonicalised()
        {
            // Arrange
            var config = ((RealmConfiguration)RealmConfiguration.DefaultConfiguration).ConfigWithPath(Path.Combine("..", "Documents", "fred.realm"));

            // Assert
            Assert.True(Path.IsPathRooted(config.DatabasePath));
            Assert.EndsWith(Path.Combine("Documents", "fred.realm"), config.DatabasePath, StringComparison.Ordinal);
            Assert.DoesNotContain("..", config.DatabasePath, StringComparison.Ordinal);  // our use of relative up and down again was normalised out
        }

        [Fact]
        public void CanOverrideConfigurationFilename()
        {
            // Arrange
            var config = new RealmConfiguration();
            var config2 = config.ConfigWithPath("fred.realm");

            // Assert
            Assert.EndsWith("fred.realm", config2.DatabasePath, StringComparison.Ordinal);
        }

        [Fact]
        public void CanSetDefaultConfiguration()
        {
            // Arrange
            var config = new RealmConfiguration();
            RealmConfiguration.DefaultConfiguration = config.ConfigWithPath("fred.realm");

            // Assert
            Assert.EndsWith("fred.realm", RealmConfiguration.DefaultConfiguration.DatabasePath, StringComparison.Ordinal);
        }

        [Fact]
        public void EncryptionKeyMustBe64Bytes()
        {
            // Arrange
            var config = new RealmConfiguration();
            var smallKey = new byte[] { 1, 2, 3 };
            var bigKey = new byte[656];

            // Assert
            Assert.Throws<FormatException>(() => config.EncryptionKey = smallKey);
            Assert.Throws<FormatException>(() => config.EncryptionKey = bigKey);
        }

        [Fact]
        public void ValidEncryptionKeyAccepted()
        {
            // Arrange
            var config = new RealmConfiguration();

            // Assert
            Assert.Null(Record.Exception(() => config.EncryptionKey = TestHelpers.GetEncryptionKey()));
            Assert.Null(Record.Exception(() => config.EncryptionKey = null));
        }

        [Fact]
        public void UnableToOpenWithNoKey()
        {
            // Arrange
            _configuration.EncryptionKey = TestHelpers.GetEncryptionKey();
            using (GetRealm(_configuration))
            {
            }

            _configuration.EncryptionKey = null;

            // Assert
            Assert.Throws<RealmInvalidDatabaseException>(() => GetRealm(_configuration));
        }

        [Fact]
        public void UnableToOpenWithKeyIfNotEncrypted()
        {
            // Arrange
            using (GetRealm(_configuration))
            {
            }

            _configuration.EncryptionKey = TestHelpers.GetEncryptionKey();

            // Assert
            Assert.Throws<RealmInvalidDatabaseException>(() => GetRealm(_configuration));
        }

        [Fact]
        public void UnableToOpenWithDifferentKey()
        {
            // Arrange
            _configuration.EncryptionKey = TestHelpers.GetEncryptionKey();

            using (GetRealm(_configuration))
            {
            }

            _configuration.EncryptionKey[0] = 42;

            // Assert
            Assert.Throws<RealmInvalidDatabaseException>(() => GetRealm(_configuration));
        }

        [Fact]
        public void AbleToReopenEncryptedWithSameKey()
        {
            // Arrange
            _configuration.EncryptionKey = TestHelpers.GetEncryptionKey(42);

            using (GetRealm(_configuration))
            {
            }

            var config2 = new RealmConfiguration(_configuration.DatabasePath)
            {
                EncryptionKey = TestHelpers.GetEncryptionKey(42)
            };

            // Assert
            Assert.Null(Record.Exception(() =>
            {
                using (GetRealm(config2))
                {
                }
            }));
        }

        [Fact]
        public void ReadOnlyFilesMustExist()
        {
            // Arrange
            _configuration.IsReadOnly = true;

            // Assert
            Assert.Throws<RealmFileNotFoundException>(() => GetRealm(_configuration));
        }

        [Fact]
        public void ReadOnlyRealmsWillNotAutoMigrate()
        {
            // Arrange
            _configuration.IsReadOnly = true;
            _configuration.SchemaVersion = 42;
            TestHelpers.CopyBundledFileToDocuments("ForMigrationsToCopyAndMigrate.realm", Path.GetFileName(_configuration.DatabasePath));

            // Assert
            Assert.Throws<RealmMigrationNeededException>(() => GetRealm(_configuration));
        }

        [Fact]
        public void ReadOnlyRealmsArentWritable()
        {
            _configuration.SchemaVersion = 0;  // must set version before file can be opened readOnly
            using (var openToCreate = GetRealm(_configuration))
            {
                openToCreate.Write(() =>
                {
                    openToCreate.Add(new Person());
                });
            }

            _configuration.IsReadOnly = true;

            using var openedReadonly = GetRealm(_configuration);

            Assert.Throws<RealmInvalidTransactionException>(() =>
            {
                openedReadonly.Write(() =>
                {
                    openedReadonly.Add(new Person());
                });
            });
        }

        [Fact]
        public void DuplicateClassNames_ThrowsException()
        {
            var ex = Assert.Throws<ArgumentException>(() => _ = new RealmConfiguration
            {
                Schema = new[]
                {
                    typeof(Foo.DuplicateClass),
                    typeof(Bar.DuplicateClass)
                }
            })!;

            Assert.Contains("Foo.DuplicateClass", ex.Message, StringComparison.Ordinal);
            Assert.Contains("Bar.DuplicateClass", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Configuration_WhenCreatedFromMultipleThreads_DoesntThrow()
        {
            TestHelpers.RunAsyncTest(async () =>
            {
                var tasks = Enumerable.Range(0, 10).Select(_ => Task.Run(() =>
                {
                    return new RealmConfiguration
                    {
                        Schema = new[] { typeof(Person), typeof(AllTypesObject), typeof(ListsObject), typeof(CollectionsObject) }
                    };
                }));

                await Task.WhenAll(tasks);
            });
        }
    }
}

namespace Foo
{
    [Realms.Explicit]
    public partial class DuplicateClass : TestRealmObject
    {
        public partial int IntValue { get; set; }
    }
}

namespace Bar
{
    [Realms.Explicit]
    public partial class DuplicateClass : TestRealmObject
    {
        public partial string? StringValue { get; set; }
    }
}
