////////////////////////////////////////////////////////////////////////////
//
// Copyright 2020 Realm Inc.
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
using System.Linq;
using BenchmarkDotNet.Attributes;
using Realms;

namespace PerformanceTests
{
    public partial class QueryTests : BenchmarkBase
    {
        [Params(100, 1000, 10_000)]
        public int ObjectCount { get; set; }

        protected override Type[] SchemaTypes => new[] { typeof(QueryClass) };

        protected override void SeedData()
        {
            _realm.Write(() =>
            {
                for (var i = 0; i < ObjectCount; i++)
                {
                    _realm.Add(new QueryClass
                    {
                        StringValue = _faker.Random.Utf16String(40, 40),
                        BoolValue = i % 2 == 0,
                        IntValue = _faker.Random.Int(),
                    });
                }
            });
        }

        [Benchmark(Description = "Count the objects of a query that matches half of the objects (see ObjectCount)")]
        public int Count()
        {
            return _realm.All<QueryClass>().Where(c => c.BoolValue).Count();
        }

        [Benchmark(Description = "Enumerate the results of a query that matches half of the objects (see ObjectCount)")]
        public object Enumerate()
        {
            return _realm.All<QueryClass>().Where(c => c.BoolValue).ToArray();
        }

        private sealed partial class QueryClass : IRealmObject
        {
            public partial string? StringValue { get; set; }

            public partial bool BoolValue { get; set; }

            public partial int IntValue { get; set; }
        }
    }
}
