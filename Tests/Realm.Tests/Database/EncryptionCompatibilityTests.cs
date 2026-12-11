////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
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
using System.Linq;
using Realms.Exceptions;
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Encrypted files are written with AES-256-CBC and HMAC. Earlier builds of the Android native library used OpenSSL for
/// this, the current one uses Mbed TLS. These tests make sure that files stay readable and writable across that change.
/// </summary>
public class EncryptionCompatibilityTests : RealmTest
{
    private const string FixtureName = "encrypted-openssl-build.realm";

    // 300 Person objects written by the OpenSSL-based Android build, see CreateFixtureConfiguration for the key.
    private const int FixtureObjectCount = 300;

    private static RealmConfigurationBase CreateFixtureConfiguration(byte[]? key = null)
    {
        var config = RealmConfiguration.DefaultConfiguration;
        config.Schema = new[] { typeof(Person) };
        config.EncryptionKey = key ?? TestHelpers.GetEncryptionKey(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16);
        return config;
    }

    [Fact]
    public void Open_WhenFileWasEncryptedByAnotherBuild_ReadsAllObjects()
    {
        var config = CreateFixtureConfiguration();
        TestHelpers.CopyBundledFileToDocuments(FixtureName, config.DatabasePath);

        using var realm = GetRealm(config);

        var people = realm.All<Person>().ToList();
        Assert.Equal(FixtureObjectCount, people.Count);

        foreach (var person in people)
        {
            var i = int.Parse(person.FirstName!.Substring("First".Length), System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(new string('x', 100) + i, person.LastName);
            Assert.Equal(i * 1000L, person.Salary);
            Assert.Equal(i * 0.5f, person.Score);
            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1_000_000_000L + i), person.Birthday);
            Assert.Equal(new byte[] { (byte)i, 1, 2, 3 }, person.PublicCertificateBytes);
        }
    }

    [Fact]
    public void Write_WhenFileWasEncryptedByAnotherBuild_PersistsAcrossReopen()
    {
        var config = CreateFixtureConfiguration();
        TestHelpers.CopyBundledFileToDocuments(FixtureName, config.DatabasePath);

        using (var realm = GetRealm(config))
        {
            realm.Write(() =>
            {
                realm.RemoveRange(realm.All<Person>().Where(p => p.Salary < 100_000));
                realm.Add(new Person { FirstName = "Added", LastName = new string('y', 5000) });
            });
        }

        using (var realm = GetRealm(config))
        {
            Assert.Equal(FixtureObjectCount - 100 + 1, realm.All<Person>().Count());
            var added = realm.All<Person>().Single(p => p.FirstName == "Added");
            Assert.Equal(new string('y', 5000), added.LastName);
        }
    }

    [Theory]
    [InlineData(0)] // the AES key half: the page HMACs still verify, but the decrypted header is garbage
    [InlineData(40)] // the HMAC key half: the page HMACs do not verify
    public void Open_WhenFileWasEncryptedByAnotherBuild_WithWrongKey_Throws(int differingByteIndex)
    {
        var key = TestHelpers.GetEncryptionKey(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16);
        key[differingByteIndex] ^= 0xFF;

        var config = CreateFixtureConfiguration(key);
        TestHelpers.CopyBundledFileToDocuments(FixtureName, config.DatabasePath);

        Assert.ThrowsAny<RealmException>(() => GetRealm(config));
    }
}
