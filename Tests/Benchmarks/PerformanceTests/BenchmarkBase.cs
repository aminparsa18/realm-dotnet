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
using Bogus;
using Realms;

namespace PerformanceTests
{
    /// <summary>
    /// Base class for the Realm-only micro benchmarks: opens one Realm per benchmark case, seeds it, and deletes it again.
    /// </summary>
    public abstract class BenchmarkBase
    {
        protected readonly Faker _faker = new Faker();

        protected Realm _realm = null!;

        static BenchmarkBase()
        {
            Randomizer.Seed = new Random(12345);
        }

        /// <summary>
        /// Gets the model classes of this benchmark. The schema is always listed explicitly so that a benchmark does not
        /// pay for (or get influenced by) the model classes of all the other benchmarks in this assembly.
        /// </summary>
        protected abstract Type[] SchemaTypes { get; }

        [GlobalSetup]
        public void Setup()
        {
            _realm = Realm.GetInstance(new RealmConfiguration(BenchmarkEnvironment.NewPath("realm", "realm"))
            {
                Schema = SchemaTypes,
            });
            SeedData();
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            CleanupCore();

            var config = _realm.Config;
            _realm.Dispose();
            BenchmarkEnvironment.DeleteRealm(config);
        }

        protected virtual void SeedData()
        {
        }

        protected virtual void CleanupCore()
        {
        }
    }
}
