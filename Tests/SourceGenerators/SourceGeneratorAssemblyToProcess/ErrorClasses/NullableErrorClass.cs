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
    public partial class NullableErrorClass : IRealmObject
    {
        public partial IList<string>? NullableCollection { get; }

        public partial NullableErrorClass NonNullableObject { get; set; }

        public partial RealmValue? NullableRealmValue { get; set; }

        public partial NullableErrorClass? NullableObject { get; set; }

        [Realms.Backlink(nameof(NullableObject))]
        public partial IQueryable<NullableErrorClass>? NullableBacklink { get; }

        public partial IList<NullableErrorClass?> ListNullableObject { get; }

        public partial IList<NullableErrorClass?> SetNullableObject { get; }

        public partial IDictionary<string, NullableErrorClass> DictionaryNonNullableObject { get; }

        [Realms.Backlink(nameof(NullableObject))]
        public partial IQueryable<NullableErrorClass?> BacklinkOfNullableObject { get; }
    }
}
