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
using System.Linq;
using Realms;

namespace SourceGeneratorPlayground
{
    public partial class Person : IRealmObject
    {
        private string surname = "";

        [PrimaryKey]
        public partial Guid Id { set; get; }

        public partial string? Name { get; set; }

        [Realms.Backlink(nameof(Dog.Owner))]
        public partial IQueryable<Dog> Dogs { get; }

        //Ignored properties
        public string Supername => $"Super{Name}";

        public string Surname { get => surname; set => surname = value; }

        public Person()
        {
            Id = Guid.NewGuid();
        }
    }

    public partial class Dog : IRealmObject
    {
        public partial string? Name { get; set; }

        public partial Person? Owner { get; set; }
    }
}
