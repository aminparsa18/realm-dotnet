////////////////////////////////////////////////////////////////////////////
//
// Copyright 2023 Realm Inc.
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

using System.Collections.Generic;
using System.Linq;
using Realms;

namespace SourceGeneratorAssemblyToProcess
{
#nullable enable
    public partial class NullableClass : IRealmObject
    {
        public partial int NonNullableInt { get; set; }

        public partial int? NullableInt { get; set; }

        public partial string NonNullableString { get; set; }

        public partial string? NullableString { get; set; }

        public partial byte[] NonNullableData { get; set; }

        public partial byte[]? NullableData { get; set; }

        public partial IList<int?> CollectionOfNullableInt { get; }

        public partial IList<int> CollectionOfNonNullableInt { get; }

        public partial IList<string?> CollectionOfNullableString { get; }

        public partial IList<string> CollectionOfNonNullableString { get; }

        public partial RealmInteger<int> NonNullableRealmInt { get; set; }

        public partial RealmInteger<int>?  NullableRealmInt { get; set; }

        public partial NullableClass? NullableObject { get; set; }

        public partial IList<NullableClass> ListNonNullabeObject { get; }

        public partial ISet<NullableClass> SetNonNullableObject { get; }

        public partial IDictionary<string, NullableClass?> DictionaryNullableObject { get; }

        public partial RealmValue NonNullableRealmValue { get; set; }

        [Realms.Backlink(nameof(NullableObject))]
        public partial IQueryable<NullableClass> Backlink { get; }
    }
#nullable disable
}
