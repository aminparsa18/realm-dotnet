////////////////////////////////////////////////////////////////////////////
//
// Copyright 2021 Realm Inc.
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
using BenchmarkDotNet.Attributes;
using Realms;
using Realms.Schema;

namespace PerformanceTests
{
    /// <summary>
    /// Measures what an app pays once at startup: turning the model classes into a schema, and creating a new
    /// Realm file with that schema. The models cover every property type.
    /// </summary>
    public partial class SchemaTests
    {
        private readonly List<string> _createdFiles = new();

        private Type[] _schemaClasses = null!;

        [GlobalSetup]
        public void Setup()
        {
            _schemaClasses = typeof(SchemaTests).GetNestedTypes().Where(t => typeof(IRealmObjectBase).IsAssignableFrom(t)).ToArray();
            if (_schemaClasses.Length == 0)
            {
                throw new InvalidOperationException("No model classes were found; the benchmark would measure an empty schema.");
            }
        }

        [IterationCleanup]
        public void DeleteCreatedFiles()
        {
            foreach (var path in _createdFiles)
            {
                BenchmarkEnvironment.DeleteRealm(new RealmConfiguration(path));
            }

            _createdFiles.Clear();
        }

        [Benchmark(Description = "Convert the C# model classes (all property types) to a Realm schema")]
        public RealmSchema CreateSchema()
        {
            return new RealmSchema.Builder(_schemaClasses).Build();
        }

        [Benchmark(Description = "Create a new Realm file with a schema containing all property types, then close it")]
        public void CreateRealm()
        {
            var path = BenchmarkEnvironment.NewPath("schema", "realm");
            _createdFiles.Add(path);

            using var realm = Realm.GetInstance(new RealmConfiguration(path)
            {
                Schema = _schemaClasses,
            });
        }

        [Explicit]
        public partial class Embedded : IEmbeddedObject
        {
            public partial string? SomeProperty { get; set; }

            [Backlink(nameof(LinkTypesObject.EmbeddedLink))]
            public partial IQueryable<LinkTypesObject> BacklinksLink { get; }
        }

        [Explicit]
        public partial class CounterTypesObject : IRealmObject
        {
            public partial RealmInteger<byte> ByteCounter { get; set; }

            public partial RealmInteger<short> ShortCounter { get; set; }

            public partial RealmInteger<int> IntCounter { get; set; }

            public partial RealmInteger<long> LongCounter { get; set; }

            public partial RealmInteger<byte>? OptionalByteCounter { get; set; }

            public partial RealmInteger<short>? OptionalShortCounter { get; set; }

            public partial RealmInteger<int>? OptionalIntCounter { get; set; }

            public partial RealmInteger<long>? OptionalLongCounter { get; set; }
        }

        [Explicit]
        public partial class LinkTypesObject : IRealmObject
        {
            public partial LinkTypesObject? SingleLink { get; set; }

            public partial IList<RequiredTypesObject> ListLink { get; }

            public partial ISet<RequiredTypesObject> SetLink { get; }

            public partial IDictionary<string, RequiredTypesObject?> DictionaryLink { get; }

            [Backlink(nameof(SingleLink))]
            public partial IQueryable<LinkTypesObject> BacklinksLink { get; }

            public partial Embedded? EmbeddedLink { get; set; }

            public partial IList<Embedded> EmbeddedList { get; }

            public partial IDictionary<string, Embedded?> EmbeddedDict { get; }

            public partial RealmValue RealmValueProp { get; set; }

            public partial IList<RealmValue> RealmValueList { get; }

            public partial ISet<RealmValue> RealmValueSet { get; }

            public partial IDictionary<string, RealmValue> RealmValueDict { get; }
        }

        [Explicit]
        public partial class RequiredTypesObject : IRealmObject
        {
            public partial char CharProperty { get; set; }

            public partial byte ByteProperty { get; set; }

            public partial short Int16Property { get; set; }

            public partial int Int32Property { get; set; }

            public partial long Int64Property { get; set; }

            public partial float SingleProperty { get; set; }

            public partial double DoubleProperty { get; set; }

            public partial bool BooleanProperty { get; set; }

            public partial DateTimeOffset DateTimeOffsetProperty { get; set; }

            public partial decimal DecimalProperty { get; set; }

            public partial decimal Decimal128Property { get; set; }

            public partial ObjectId ObjectIdProperty { get; set; }

            public partial Guid GuidProperty { get; set; }

            public partial string StringProperty { get; set; }

            public partial byte[] ByteArrayProperty { get; set; }
        }

        [Explicit]
        public partial class RequiredListTypesObject : IRealmObject
        {
            public partial IList<char> CharProperty { get; }

            public partial IList<byte> ByteProperty { get; }

            public partial IList<short> Int16Property { get; }

            public partial IList<int> Int32Property { get; }

            public partial IList<long> Int64Property { get; }

            public partial IList<float> SingleProperty { get; }

            public partial IList<double> DoubleProperty { get; }

            public partial IList<bool> BooleanProperty { get; }

            public partial IList<DateTimeOffset> DateTimeOffsetProperty { get; }

            public partial IList<decimal> DecimalProperty { get; }

            public partial IList<decimal> Decimal128Property { get; }

            public partial IList<ObjectId> ObjectIdProperty { get; }

            public partial IList<Guid> GuidProperty { get; }

            public partial IList<string> StringProperty { get; }

            public partial IList<byte[]> ByteArrayProperty { get; }
        }

        [Explicit]
        public partial class RequiredSetTypesObject : IRealmObject
        {
            public partial ISet<char> CharProperty { get; }

            public partial ISet<byte> ByteProperty { get; }

            public partial ISet<short> Int16Property { get; }

            public partial ISet<int> Int32Property { get; }

            public partial ISet<long> Int64Property { get; }

            public partial ISet<float> SingleProperty { get; }

            public partial ISet<double> DoubleProperty { get; }

            public partial ISet<bool> BooleanProperty { get; }

            public partial ISet<DateTimeOffset> DateTimeOffsetProperty { get; }

            public partial ISet<decimal> DecimalProperty { get; }

            public partial ISet<decimal> Decimal128Property { get; }

            public partial ISet<ObjectId> ObjectIdProperty { get; }

            public partial ISet<Guid> GuidProperty { get; }

            public partial ISet<string> StringProperty { get; }

            public partial ISet<byte[]> ByteArrayProperty { get; }
        }

        [Explicit]
        public partial class RequiredDictionaryTypesObject : IRealmObject
        {
            public partial IDictionary<string, char> CharProperty { get; }

            public partial IDictionary<string, byte> ByteProperty { get; }

            public partial IDictionary<string, short> Int16Property { get; }

            public partial IDictionary<string, int> Int32Property { get; }

            public partial IDictionary<string, long> Int64Property { get; }

            public partial IDictionary<string, float> SingleProperty { get; }

            public partial IDictionary<string, double> DoubleProperty { get; }

            public partial IDictionary<string, bool> BooleanProperty { get; }

            public partial IDictionary<string, DateTimeOffset> DateTimeOffsetProperty { get; }

            public partial IDictionary<string, decimal> DecimalProperty { get; }

            public partial IDictionary<string, decimal> Decimal128Property { get; }

            public partial IDictionary<string, ObjectId> ObjectIdProperty { get; }

            public partial IDictionary<string, Guid> GuidProperty { get; }

            public partial IDictionary<string, string> StringProperty { get; }

            public partial IDictionary<string, byte[]> ByteArrayProperty { get; }
        }

        [Explicit]
        public partial class OptionalTypesObject : IRealmObject
        {
            public partial char? CharProperty { get; set; }

            public partial byte? ByteProperty { get; set; }

            public partial short? Int16Property { get; set; }

            public partial int? Int32Property { get; set; }

            public partial long? Int64Property { get; set; }

            public partial float? SingleProperty { get; set; }

            public partial double? DoubleProperty { get; set; }

            public partial bool? BooleanProperty { get; set; }

            public partial DateTimeOffset? DateTimeOffsetProperty { get; set; }

            public partial decimal? DecimalProperty { get; set; }

            public partial decimal? Decimal128Property { get; set; }

            public partial ObjectId? ObjectIdProperty { get; set; }

            public partial Guid? GuidProperty { get; set; }

            public partial string? StringProperty { get; set; }

            public partial byte[]? ByteArrayProperty { get; set; }
        }

        [Explicit]
        public partial class OptionalListTypesObject : IRealmObject
        {
            public partial IList<char?> CharProperty { get; }

            public partial IList<byte?> ByteProperty { get; }

            public partial IList<short?> Int16Property { get; }

            public partial IList<int?> Int32Property { get; }

            public partial IList<long?> Int64Property { get; }

            public partial IList<float?> SingleProperty { get; }

            public partial IList<double?> DoubleProperty { get; }

            public partial IList<bool?> BooleanProperty { get; }

            public partial IList<DateTimeOffset?> DateTimeOffsetProperty { get; }

            public partial IList<decimal?> DecimalProperty { get; }

            public partial IList<decimal?> Decimal128Property { get; }

            public partial IList<ObjectId?> ObjectIdProperty { get; }

            public partial IList<Guid?> GuidProperty { get; }

            public partial IList<string?> StringProperty { get; }

            public partial IList<byte[]?> ByteArrayProperty { get; }
        }

        [Explicit]
        public partial class OptionalSetTypesObject : IRealmObject
        {
            public partial ISet<char?> CharProperty { get; }

            public partial ISet<byte?> ByteProperty { get; }

            public partial ISet<short?> Int16Property { get; }

            public partial ISet<int?> Int32Property { get; }

            public partial ISet<long?> Int64Property { get; }

            public partial ISet<float?> SingleProperty { get; }

            public partial ISet<double?> DoubleProperty { get; }

            public partial ISet<bool?> BooleanProperty { get; }

            public partial ISet<DateTimeOffset?> DateTimeOffsetProperty { get; }

            public partial ISet<decimal?> DecimalProperty { get; }

            public partial ISet<decimal?> Decimal128Property { get; }

            public partial ISet<ObjectId?> ObjectIdProperty { get; }

            public partial ISet<Guid?> GuidProperty { get; }

            public partial ISet<string?> StringProperty { get; }

            public partial ISet<byte[]?> ByteArrayProperty { get; }
        }

        [Explicit]
        public partial class OptionalDictionaryTypesObject : IRealmObject
        {
            public partial IDictionary<string, char?> CharProperty { get; }

            public partial IDictionary<string, byte?> ByteProperty { get; }

            public partial IDictionary<string, short?> Int16Property { get; }

            public partial IDictionary<string, int?> Int32Property { get; }

            public partial IDictionary<string, long?> Int64Property { get; }

            public partial IDictionary<string, float?> SingleProperty { get; }

            public partial IDictionary<string, double?> DoubleProperty { get; }

            public partial IDictionary<string, bool?> BooleanProperty { get; }

            public partial IDictionary<string, DateTimeOffset?> DateTimeOffsetProperty { get; }

            public partial IDictionary<string, decimal?> DecimalProperty { get; }

            public partial IDictionary<string, decimal?> Decimal128Property { get; }

            public partial IDictionary<string, ObjectId?> ObjectIdProperty { get; }

            public partial IDictionary<string, Guid?> GuidProperty { get; }

            public partial IDictionary<string, string?> StringProperty { get; }

            public partial IDictionary<string, byte[]?> ByteArrayProperty { get; }
        }
    }
}
