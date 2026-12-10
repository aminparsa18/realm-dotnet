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

using System.Collections.Generic;
using System.Linq;
using Realms;

namespace SourceGeneratorPlayground
{
    public partial class UnsupportedBacklink : IRealmObject
    {
        [Backlink("WrongPropertyName")]
        public partial IQueryable<BacklinkObj> WrongBacklinkProp { get; }

        [Backlink(nameof(BacklinkObj.InverseLink))]
        public partial IQueryable<BacklinkObj> CorrectBacklinkProp { get; }

        [Backlink(nameof(BacklinkObj.DictionaryOfOtherType))]
        public partial IQueryable<BacklinkObj> WrongDictionaryBacklinkProp { get; }

        public IQueryable<string> IgnoredBacklink { get; }
    }

    public partial class BacklinkObj : IRealmObject
    {
        public partial int Id { get; set; }

        [PrimaryKey]
        public partial UnsupportedBacklink? InverseLink { get; set; }

        public partial IDictionary<string, BacklinkObj?> DictionaryOfOtherType { get; }
    }
}
