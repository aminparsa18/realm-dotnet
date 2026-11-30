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

using TestRealmObject = Realms.IRealmObject;
using System.Collections.Generic;
using System.Linq;

namespace Realms.Tests.Database
{
    public partial class TestNotificationObject : TestRealmObject
    {
        public partial string? StringProperty { get; set; }

        public partial int IntProperty { get; set; }

        public partial IList<TestNotificationObject> ListSameType { get; }

        public partial ISet<TestNotificationObject> SetSameType { get; }

        public partial IDictionary<string, TestNotificationObject?> DictionarySameType { get; }

        public partial TestNotificationObject? LinkSameType { get; set; }

        public partial IList<Person> ListDifferentType { get; }

        public partial ISet<Person> SetDifferentType { get; }

        public partial IDictionary<string, Person?> DictionaryDifferentType { get; }

        public partial IList<RemappedTypeObject> ListRemappedType { get; }

        public partial ISet<RemappedTypeObject> SetRemappedType { get; }

        public partial IDictionary<string, RemappedTypeObject?> DictionaryRemappedType { get; }

        public partial Person? LinkDifferentType { get; set; }

        public partial Owner? LinkAnotherType { get; set; }

        [Backlink(nameof(LinkSameType))]
        public partial IQueryable<TestNotificationObject> Backlink { get; }

        public partial EmbeddedIntPropertyObject? EmbeddedObject { get; set; }
    }
}
