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
using System.Collections.Generic;
using System.Linq;
using MongoDB.Bson;
using Realms.Logging;
using Xunit;
using TestEmbeddedObject = Realms.IEmbeddedObject;
using TestRealmObject = Realms.IRealmObject;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class GuidRepresentationMigrationTests : RealmTest
{
    private RealmConfiguration _configuration = null!;

    [Fact]
    public void Migration_FlipGuid_ShouldProduceCorrectRepresentation()
    {
        var guid = Guid.NewGuid();
        var expected = GuidConverter.ToBytes(guid, GuidRepresentation.Standard);
        var actual = guid.ToByteArray();

        NativeCommon.Initialize(); // ensure we can find the wrappers binary
        NativeCommon.flip_guid_for_testing(actual);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [Combinatorial]
    public void Migration_FromLittleEndianGuidFile([Values(true, false)] bool useLegacyRepresentation)
    {
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

#pragma warning disable CS0618 // Type or member is obsolete
        Realm.UseLegacyGuidRepresentation = useLegacyRepresentation;
#pragma warning restore CS0618 // Type or member is obsolete

        TestHelpers.CopyBundledFileToDocuments("guids.realm", _configuration.DatabasePath);

        var expected = GetGuidObjects().ToArray();
        using var realm = GetRealm(_configuration);

        var actual = realm.All<GuidType>().ToArray();

        Assert.Equal(expected.Length, actual.Length);

        foreach (var expectedObj in expected)
        {
            var actualObj = actual.Single(o => o.Id == expectedObj.Id);

            AssertEqual(expectedObj, actualObj);

            var actualFound = realm.Find<GuidType>(expectedObj.Id);
            Assert.Equal(actualFound, actualObj);
        }

        if (useLegacyRepresentation)
        {
            Assert.DoesNotContain("Guid", logger.GetLog(), StringComparison.Ordinal);
        }
        else
        {
            Assert.Contains("found to contain Guid values in little-endian format and was automatically migrated", logger.GetLog(), StringComparison.Ordinal);
        }
    }

    [Theory]
    [Combinatorial]
    public void PopulatingANewFile([Values(true, false)] bool useLegacyRepresentation)
    {
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

#pragma warning disable CS0618 // Type or member is obsolete
        Realm.UseLegacyGuidRepresentation = useLegacyRepresentation;
#pragma warning restore CS0618 // Type or member is obsolete

        var expected = GetGuidObjects().ToArray();
        using var realm = GetRealm(_configuration);

        realm.Write(() =>
        {
            realm.Add(GetGuidObjects());
        });

        var actual = realm.All<GuidType>().ToArray();

        Assert.Equal(expected.Length, actual.Length);

        foreach (var expectedObj in expected)
        {
            var actualObj = actual.Single(o => o.Id == expectedObj.Id);

            AssertEqual(expectedObj, actualObj);

            var actualFound = realm.Find<GuidType>(expectedObj.Id);
            Assert.Equal(actualFound, actualObj);
        }

        Assert.DoesNotContain("Guid", logger.GetLog(), StringComparison.Ordinal);
    }

    [Theory]
    [Combinatorial]
    public void GuidRepresentationMatchesQuery([Values(true, false)] bool useLegacyRepresentation)
    {
#pragma warning disable CS0618 // Type or member is obsolete
        Realm.UseLegacyGuidRepresentation = useLegacyRepresentation;
#pragma warning restore CS0618 // Type or member is obsolete

        using var realm = GetRealm(_configuration);

        var guidString = "43f327c6-686d-4066-b7a6-f8b05be7057f";
        var guid = Guid.Parse(guidString);
        var query = (RealmResults<GuidType>)realm.All<GuidType>().Where(t => t.RegularProperty == guid);
        var description = query.ResultsHandle.Description;

        AssertQueryDescription(description, guidString, useLegacyRepresentation);
    }

    [Fact]
    public void UnmigratedRealm_WhenOpenedAsReadonly_LogsAMessageAndDoesntChangeFile()
    {
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;
        TestHelpers.CopyBundledFileToDocuments("guids.realm", _configuration.DatabasePath);

        _configuration.IsReadOnly = true;

        var expected = GetGuidObjects().ToArray();
        using var realm = GetRealm(_configuration);

        var actual = realm.All<GuidType>().ToArray();

        Assert.Equal(expected.Length, actual.Length);

        foreach (var expectedObj in expected)
        {
            // We haven't migrated the file, so we don't expect to find the correct
            // value.
            Assert.True(actual.All(o => o.Id != expectedObj.Id));

            var flippedId = FlipGuid(expectedObj.Id);

            var actualObj = actual.Single(o => o.Id == flippedId);
            Assert.Equal(FlipGuid(expectedObj.RegularProperty), actualObj.RegularProperty);

            var actualFound = realm.Find<GuidType>(expectedObj.Id);
            Assert.Null(realm.Find<GuidType>(expectedObj.Id));
            Assert.Equal(actualObj, realm.Find<GuidType>(flippedId));
        }

        Assert.Contains("may contain legacy Guid values but is opened as readonly so it cannot be migrated", logger.GetLog(), StringComparison.Ordinal);
    }

    [Fact]
    public void MigratedRealm_WhenOpenedAsReadonly_DoesntDoAnything()
    {
        TestHelpers.CopyBundledFileToDocuments("guids.realm", _configuration.DatabasePath);

        using (var realm = GetRealm(_configuration))
        {
            // Open the Realm to migrate it
        }

        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

        _configuration.IsReadOnly = true;

        var expected = GetGuidObjects().ToArray();
        using var readonlyRealm = GetRealm(_configuration);

        var actual = readonlyRealm.All<GuidType>().ToArray();

        Assert.Equal(expected.Length, actual.Length);

        foreach (var expectedObj in expected)
        {
            var actualObj = actual.Single(o => o.Id == expectedObj.Id);

            AssertEqual(expectedObj, actualObj);

            var actualFound = readonlyRealm.Find<GuidType>(expectedObj.Id);
            Assert.Equal(actualFound, actualObj);
        }

        Assert.DoesNotContain("Guid", logger.GetLog(), StringComparison.Ordinal);
    }

    [Fact]
    public void Migration_FromLittleEndian_WhenContainingAmbiguousGuids_LogsWarning()
    {
        // This tests that a file that doesn't appear to have little-endian guids is not migrated
        // See comment in guid_representation_migration.cpp/flip_guid
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

        TestHelpers.CopyBundledFileToDocuments("bad-guids.realm", _configuration.DatabasePath);

        using var realm = GetRealm(_configuration);

        var actual = realm.All<GuidType>().ToArray();

        Assert.Equal(1, actual.Length);

        // This is the guid that we stored. When we migrate, we expect that we won't touch it
        // but we start reading Guids in the new representation, so we should see it getting flipped.
        // This is a bug, but the expectation is that there's a very low probability of it occurring
        // and the alternative is worse.
        var expectedGuid = Guid.Parse("28dde607-8e34-4741-a9ce-0b777d2d39a1");
        var actualGuid = actual.Single().Id;

        Assert.NotEqual(expectedGuid, actualGuid);
        Assert.Equal(FlipGuid(expectedGuid), actualGuid);

        Assert.Contains("not marked as having migrated its Guid values, but none of the values appeared to be in little-endian", logger.GetLog(), StringComparison.Ordinal);
    }

    [Fact]
    public void Migration_FromLittleEndian_WhenContainingBothGoodAndBadGuids_LogsWarning()
    {
        // This tests that a file that contains both ambiguous (xxxxxxxx-xxxx-4x4x-xxxx-xxxxxxxx) and unambiguous guids
        // does get migrated.
        // See comment in guid_representation_migration.cpp/flip_guid
        var logger = new RealmLogger.InMemoryLogger();
        RealmLogger.Default = logger;

        TestHelpers.CopyBundledFileToDocuments("mixed-guids.realm", _configuration.DatabasePath);

        using var realm = GetRealm(_configuration);

        var actual = realm.All<GuidType>().ToArray();

        Assert.Equal(2, actual.Length);

        var expectedBadGuid = Guid.Parse("28dde607-8e34-4741-a9ce-0b777d2d39a1");
        var expectedGoodGuid = Guid.Parse("78e97bb2-e5fa-4256-856f-e6e304e79f3a");

        var actualGood = realm.Find<GuidType>(expectedGoodGuid);
        Assert.NotNull(actualGood);
        Assert.Equal(expectedGoodGuid, actualGood!.Id);

        var actualBad = realm.Find<GuidType>(expectedBadGuid);
        Assert.NotNull(actualBad);
        Assert.Equal(expectedBadGuid, actualBad!.Id);

        Assert.Contains("found to contain Guid values in little-endian format and was automatically migrated", logger.GetLog(), StringComparison.Ordinal);
    }

    protected override void CustomSetUp()
    {
        _configuration = new RealmConfiguration(Guid.NewGuid().ToString())
        {
            Schema = new[] { typeof(GuidType), typeof(EmbeddedGuidType) }
        };
    }

    private static void AssertQueryDescription(string query, string guidString, bool useLegacyRepresentation)
    {
        if (useLegacyRepresentation)
        {
            // Flip the byte order by converting to byte array using little endian but read it as big endian
            guidString = FlipGuid(Guid.Parse(guidString)).ToString();
        }

        Assert.Contains(guidString, query, StringComparison.Ordinal);
    }

    private static void AssertEqual(GuidType expected, GuidType actual)
    {
        Assert.Equal(expected.Id, actual.Id);

        Assert.Equal(expected.RegularProperty, actual.RegularProperty);
        Assert.Equal(actual.GuidList, expected.GuidList);
        AssertEx.Equivalent(actual.GuidSet, expected.GuidSet);
        AssertEx.Equivalent(actual.GuidDict, expected.GuidDict);

        Assert.Equal(expected.OptionalProperty, actual.OptionalProperty);
        Assert.Equal(actual.OptionalList, expected.OptionalList);
        AssertEx.Equivalent(actual.OptionalSet, expected.OptionalSet);
        AssertEx.Equivalent(actual.OptionalDict, expected.OptionalDict);

        Assert.Equal(expected.MixedProperty, actual.MixedProperty);
        Assert.Equal(actual.MixedList, expected.MixedList);
        AssertEx.Equivalent(actual.MixedSet, expected.MixedSet);
        AssertEx.Equivalent(actual.MixedDict, expected.MixedDict);

        Assert.Equal(expected.LinkProperty?.Id, actual.LinkProperty?.Id);

        var actualEmbedded = actual.EmbeddedProperty;
        var expectedEmbedded = expected.EmbeddedProperty;

        if (actualEmbedded == null)
        {
            Assert.Null(expectedEmbedded);
        }
        else
        {
            Assert.Equal(expectedEmbedded!.RegularProperty, actualEmbedded.RegularProperty);
            Assert.Equal(actualEmbedded.GuidList, expectedEmbedded.GuidList);
            AssertEx.Equivalent(actualEmbedded.GuidSet, expectedEmbedded.GuidSet);
            AssertEx.Equivalent(actualEmbedded.GuidDict, expectedEmbedded.GuidDict);

            Assert.Equal(expectedEmbedded.OptionalProperty, actualEmbedded.OptionalProperty);
            Assert.Equal(actualEmbedded.OptionalList, expectedEmbedded.OptionalList);
            AssertEx.Equivalent(actualEmbedded.OptionalSet, expectedEmbedded.OptionalSet);
            AssertEx.Equivalent(actualEmbedded.OptionalDict, expectedEmbedded.OptionalDict);

            Assert.Equal(expectedEmbedded.MixedProperty, actualEmbedded.MixedProperty);
            Assert.Equal(actualEmbedded.MixedList, expectedEmbedded.MixedList);
            AssertEx.Equivalent(actualEmbedded.MixedSet, expectedEmbedded.MixedSet);
            AssertEx.Equivalent(actualEmbedded.MixedDict, expectedEmbedded.MixedDict);

            Assert.Equal(expectedEmbedded.LinkProperty?.Id, actualEmbedded.LinkProperty?.Id);
        }
    }

    private static IEnumerable<GuidType> GetGuidObjects()
    {
        var embedded1 = new EmbeddedGuidType
        {
            RegularProperty = Guid.Parse("64073484-5c31-4dcc-8276-282a448f760b"),
            GuidList =
            {
                Guid.Parse("f3c7428c-6fcb-4a25-a4e0-9eef5d695b6d"),
                Guid.Parse("78e97bb2-e5fa-4256-856f-e6e304e79f3a"),
            },
            GuidSet =
            {
                Guid.Parse("5ba8da18-4e97-4aa3-aabc-314d34616f1f"),
                Guid.Parse("76c5ff1c-2f75-40c3-af22-e9f35d901c36"),
            },
            GuidDict =
            {
                { "a", Guid.Parse("0771ea3c-19ec-479c-b109-db258266ffc2") },
                { "b", Guid.Parse("4ad92d5b-27a8-46d2-aed9-e0b14f25a19e") }
            },
            OptionalProperty = Guid.Parse("2d45c27e-440c-4713-9d2a-e5756487a293"),
            OptionalList =
            {
                Guid.Parse("b9199da2-4d7e-4c67-9ab9-ecdc9a7e0380"),
                null,
            },
            OptionalSet =
            {
                Guid.Parse("6b544e76-537c-43ee-9664-a3bc4e842632"),
                null
            },
            OptionalDict =
            {
                { "c", Guid.Parse("a0a7eabc-8877-443d-98ce-a4f29a16379d") },
                { "d", null }
            },
            MixedProperty = Guid.Parse("de5a5cbc-a41e-472a-9a73-a4f8d98ece82"),
            MixedSet =
            {
                Guid.Parse("2bed1e3d-56c4-453b-acfd-013827caa8b0"),
                Guid.Parse("5eb30478-7dde-41e2-bad9-10d4ba713ed0").ToString(),
                1.23456
            },
            MixedList =
            {
                Guid.Parse("6362a871-d61a-4882-bb44-dc79b0456794"),
                "abc",
                999
            },
            MixedDict =
            {
                { "a", Guid.Parse("03ddf81b-6ff6-4b74-8172-421b3cf1c638") },
                { "b", new DateTimeOffset(637798379974738110, offset: TimeSpan.Zero) }
            },
        };

        var first = new GuidType
        {
            Id = Guid.Parse("f8f37f1f-26c5-415e-b45c-12dbdc8478c8"),
            RegularProperty = Guid.Parse("527bf8dc-5452-493b-a091-f098d986f120"),
            GuidList =
            {
                Guid.Parse("b897f2dc-e5aa-4328-8789-77a40e4b7bcf"),
                Guid.Parse("d9d02d70-5d89-45cb-8ce8-04f54fb7d9fc"),
            },
            GuidSet =
            {
                Guid.Parse("00000000-0000-0000-0000-000000000000"),
                Guid.Parse("64073484-5c31-4dcc-8276-282a448f760b"),
            },
            GuidDict =
            {
                { "a", Guid.Parse("f3c7428c-6fcb-4a25-a4e0-9eef5d695b6d") },
                { "b", Guid.Parse("78e97bb2-e5fa-4256-856f-e6e304e79f3a") }
            },
            OptionalProperty = Guid.Parse("00000000-0000-0000-0000-000000000000"),
            OptionalList =
            {
                Guid.Parse("09367b97-4ecf-4391-ae4a-44d85f8dc27f"),
                null,
            },
            OptionalSet =
            {
                Guid.Parse("e89d691a-fed9-4a6f-9028-566c06dee2fc"),
                null
            },
            OptionalDict =
            {
                { "c", Guid.Parse("6700d95f-5e49-4331-bae0-03b9b0994549") },
                { "d", null }
            },
            MixedProperty = Guid.Parse("5ba8da18-4e97-4aa3-aabc-314d34616f1f"),
            MixedSet =
            {
                Guid.Parse("76c5ff1c-2f75-40c3-af22-e9f35d901c36"),
                Guid.Parse("0771ea3c-19ec-479c-b109-db258266ffc2").ToString(),
                1.23456
            },
            MixedList =
            {
                Guid.Parse("4ad92d5b-27a8-46d2-aed9-e0b14f25a19e"),
                "abc",
                999
            },
            MixedDict =
            {
                { "a", Guid.Parse("de5a5cbc-a41e-472a-9a73-a4f8d98ece82") },
                { "b", new DateTimeOffset(637798379974738110, offset: TimeSpan.Zero) }
            },
            EmbeddedProperty = embedded1
        };

        yield return first;

        var embedded2 = new EmbeddedGuidType
        {
            RegularProperty = Guid.Parse("2bed1e3d-56c4-453b-acfd-013827caa8b0"),
            GuidList =
            {
                Guid.Parse("5eb30478-7dde-41e2-bad9-10d4ba713ed0"),
                Guid.Parse("6362a871-d61a-4882-bb44-dc79b0456794"),
            },
            GuidSet =
            {
                Guid.Parse("03ddf81b-6ff6-4b74-8172-421b3cf1c638"),
                Guid.Parse("f8f37f1f-26c5-415e-b45c-12dbdc8478c8"),
            },
            GuidDict =
            {
                { "a", Guid.Parse("527bf8dc-5452-493b-a091-f098d986f120") },
                { "b", Guid.Parse("b897f2dc-e5aa-4328-8789-77a40e4b7bcf") }
            },
            OptionalProperty = null,
            OptionalList =
            {
                null,
            },
            OptionalSet =
            {
                null
            },
            OptionalDict =
            {
                { "d", null }
            },
            MixedProperty = Guid.Parse("162a5dd1-48b5-47b3-8b6a-73ebdb9cce69"),
            MixedSet =
            {
                Guid.Parse("ee3ee889-78e3-40f3-89c7-02b43f571b42"),
                Guid.Parse("6f043170-fb5c-4a5c-bd06-72b4477a58a0").ToString(),
                1.23456
            },
            MixedList =
            {
                Guid.Parse("54d27013-7717-4bbf-9f68-17e05a4cf4d5"),
                "abc",
                999
            },
            MixedDict =
            {
                { "a", Guid.Parse("8a453631-dd37-4881-a292-5e83198b1bb5") },
                { "b", new DateTimeOffset(2022, 2, 7, 13, 39, 57, offset: TimeSpan.Zero) }
            },
            LinkProperty = first,
        };

        yield return new GuidType
        {
            Id = Guid.Parse("60325508-b005-46ae-8223-b9fae925b9d3"),
            LinkProperty = first,
            EmbeddedProperty = embedded2,
            OptionalProperty = null,
            OptionalList =
            {
                null,
            },
            OptionalSet =
            {
                null
            },
            OptionalDict =
            {
                { "d", null }
            },
        };
    }

    private static Guid FlipGuid(Guid guid) => GuidConverter.FromBytes(guid.ToByteArray(), GuidRepresentation.Standard);
}

[Explicit]
public partial class GuidType : TestRealmObject
{
    [PrimaryKey, MapTo("_id")]
    public partial Guid Id { get; set; }

    public partial Guid RegularProperty { get; set; }

    public partial IList<Guid> GuidList { get; }

    public partial ISet<Guid> GuidSet { get; }

    public partial IDictionary<string, Guid> GuidDict { get; }

    public partial Guid? OptionalProperty { get; set; }

    public partial IList<Guid?> OptionalList { get; }

    public partial ISet<Guid?> OptionalSet { get; }

    public partial IDictionary<string, Guid?> OptionalDict { get; }

    public partial GuidType? LinkProperty { get; set; }

    public partial RealmValue MixedProperty { get; set; }

    public partial IList<RealmValue> MixedList { get; }

    public partial ISet<RealmValue> MixedSet { get; }

    public partial IDictionary<string, RealmValue> MixedDict { get; }

    public partial EmbeddedGuidType? EmbeddedProperty { get; set; }
}

[Explicit]
public partial class EmbeddedGuidType : TestEmbeddedObject
{
    public partial Guid RegularProperty { get; set; }

    public partial IList<Guid> GuidList { get; }

    public partial ISet<Guid> GuidSet { get; }

    public partial IDictionary<string, Guid> GuidDict { get; }

    public partial Guid? OptionalProperty { get; set; }

    public partial IList<Guid?> OptionalList { get; }

    public partial ISet<Guid?> OptionalSet { get; }

    public partial IDictionary<string, Guid?> OptionalDict { get; }

    public partial GuidType? LinkProperty { get; set; }

    public partial RealmValue MixedProperty { get; set; }

    public partial IList<RealmValue> MixedList { get; }

    public partial ISet<RealmValue> MixedSet { get; }

    public partial IDictionary<string, RealmValue> MixedDict { get; }
}
