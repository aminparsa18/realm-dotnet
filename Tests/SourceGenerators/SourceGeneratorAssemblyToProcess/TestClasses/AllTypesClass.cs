////////////////////////////////////////////////////////////////////////////
//
// Copyright 2022 Realm Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License")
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
using MongoDB.Bson;
using Realms;

namespace SourceGeneratorAssemblyToProcess
{
    public partial class AllTypesClass : IRealmObject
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

        public partial Decimal128 Decimal128Property { get; set; }

        public partial ObjectId ObjectIdProperty { get; set; }

        public partial Guid GuidProperty { get; set; }

        public partial string RequiredStringProperty { get; set; }

        public partial string? StringProperty { get; set; }

        public partial byte[] RequiredByteArrayProperty { get; set; }

        public partial byte[]? ByteArrayProperty { get; set; }

        public partial char? NullableCharProperty { get; set; }

        public partial byte? NullableByteProperty { get; set; }

        public partial short? NullableInt16Property { get; set; }

        public partial int? NullableInt32Property { get; set; }

        public partial long? NullableInt64Property { get; set; }

        public partial float? NullableSingleProperty { get; set; }

        public partial double? NullableDoubleProperty { get; set; }

        public partial bool? NullableBooleanProperty { get; set; }

        public partial DateTimeOffset? NullableDateTimeOffsetProperty { get; set; }

        public partial decimal? NullableDecimalProperty { get; set; }

        public partial Decimal128? NullableDecimal128Property { get; set; }

        public partial ObjectId? NullableObjectIdProperty { get; set; }

        public partial Guid? NullableGuidProperty { get; set; }

        public partial RealmInteger<byte> ByteCounterProperty { get; set; }

        public partial RealmInteger<short> Int16CounterProperty { get; set; }

        public partial RealmInteger<int> Int32CounterProperty { get; set; }

        public partial RealmInteger<long> Int64CounterProperty { get; set; }

        public partial RealmValue RealmValueProperty { get; set; }

        public partial AllTypesClass? ObjectProperty { get; set; }

        public partial IList<AllTypesClass> ObjectCollectionProperty { get; }

        public partial IList<int> IntCollectionProperty { get; }

        public partial IList<int?> NullableIntCollectionProperty { get; }

        public partial IList<string> StringCollectionProperty { get; }

        public partial IList<string> RequiredStringListProperty { get; }

        public partial ISet<string> RequiredStringSetProperty { get; }

        public partial IDictionary<string, string> RequiredStringDictionaryProperty { get; }

        public partial IList<string?> NonRequiredStringListProperty { get; }

        public partial ISet<string?> NonRequiredStringSetProperty { get; }

        public partial IDictionary<string, string?> NonRequiredStringDictionaryProperty { get; }

        public AllTypesClass()
        {
            RequiredStringProperty = "";
            RequiredByteArrayProperty = Array.Empty<byte>();
        }
    }
}
