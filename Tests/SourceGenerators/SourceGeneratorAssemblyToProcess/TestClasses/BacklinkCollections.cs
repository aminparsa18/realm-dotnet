////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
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

namespace SourceGeneratorPlayground
{
    public partial class BacklinkTarget : IRealmObject
    {
        [Backlink(nameof(BacklinkSource.Link))]
        public partial IQueryable<BacklinkSource> FromLink { get; }

        [Backlink(nameof(BacklinkSource.List))]
        public partial IQueryable<BacklinkSource> FromList { get; }

        [Backlink(nameof(BacklinkSource.Set))]
        public partial IQueryable<BacklinkSource> FromSet { get; }

        [Backlink(nameof(BacklinkSource.Dictionary))]
        public partial IQueryable<BacklinkSource> FromDictionary { get; }
    }

    public partial class BacklinkSource : IRealmObject
    {
        public partial BacklinkTarget? Link { get; set; }

        public partial IList<BacklinkTarget> List { get; }

        public partial ISet<BacklinkTarget> Set { get; }

        public partial IDictionary<string, BacklinkTarget?> Dictionary { get; }
    }
}
