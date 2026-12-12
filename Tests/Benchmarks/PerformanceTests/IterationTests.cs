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
using BenchmarkDotNet.Attributes;
using Realms;

namespace PerformanceTests
{
    /// <summary>
    /// This suite evaluates performance of object allocation by iterating over a large results set.
    /// It's intended to diagnose regressions in case we want to restructure ownership semantics of SharedRealmHandle.
    /// </summary>
    public partial class IterationTests : BenchmarkBase
    {
        private const int GcCollections = 10;

        [Params(1000, 10_000)]
        public int ObjectCount { get; set; }

        protected override Type[] SchemaTypes => new[] { typeof(IterationClass) };

        protected override void SeedData()
        {
            _realm.Write(() =>
            {
                for (var i = 0; i < ObjectCount; i++)
                {
                    _realm.Add(new IterationClass { Value = i });
                }
            });
        }

        [Benchmark(Description = "Iterate all objects of a table")]
        public long Iteration()
        {
            long sum = 0;
            foreach (var value in _realm.All<IterationClass>())
            {
                sum += value.Value;
            }

            return sum;
        }

        [Benchmark(Description = "Iterate all objects of a table, with 10 forced full GCs while iterating")]
        public long Iteration_WithGC()
        {
            long sum = 0;
            var i = 0;
            var gcEvery = ObjectCount / GcCollections;

            foreach (var value in _realm.All<IterationClass>())
            {
                sum += value.Value;
                if (++i % gcEvery == 0)
                {
                    GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
                }
            }

            return sum;
        }

        private sealed partial class IterationClass : IRealmObject
        {
            public partial int Value { get; set; }
        }
    }
}
