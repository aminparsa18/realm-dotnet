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
    public partial class IgnoreObjectNullabilityClass : IRealmObject
    {
        public partial IgnoreObjectNullabilityClass? NullableObject { get; set; }

        public partial IgnoreObjectNullabilityClass NonNullableObject { get; set; }

        public partial IList<IgnoreObjectNullabilityClass> ListNonNullableObject { get; }

        public partial IList<IgnoreObjectNullabilityClass?> ListNullableObject { get; }

        public partial ISet<IgnoreObjectNullabilityClass> SetNonNullableObject { get; }

        public partial ISet<IgnoreObjectNullabilityClass?> SetNullableObject { get; }

        public partial IDictionary<string, IgnoreObjectNullabilityClass> DictionaryNonNullableObject { get; }

        public partial IDictionary<string, IgnoreObjectNullabilityClass> DictionaryNullableObject { get; }

        [Realms.Backlink(nameof(NullableObject))]
        public partial IQueryable<IgnoreObjectNullabilityClass?> BacklinkNullableObject { get; }

        [Realms.Backlink(nameof(NullableObject))]
        public partial IQueryable<IgnoreObjectNullabilityClass> BacklinkNonNullableObject { get; }
    }
#nullable disable
}
