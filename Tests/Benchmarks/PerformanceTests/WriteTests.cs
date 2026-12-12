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
    /// <summary>
    /// Commits write transactions that add <see cref="ObjectCount"/> objects with a binary or string payload of a given size.
    /// The objects are created in the iteration setup, because an object that was added once is managed and
    /// adding it again is a no-op. Each iteration starts from an empty table, so the file does not keep growing.
    /// </summary>
    public abstract partial class WriteTests : BenchmarkBase
    {
        private InsertClass[] _batch = null!;

        [Params(10, 100)]
        public int ObjectCount { get; set; }

        protected const int MaxObjectCount = 100;

        protected override Type[] SchemaTypes => new[] { typeof(InsertClass) };

        /// <summary>Gets a fresh, unmanaged object that carries payload number <paramref name="index"/> of the current size.</summary>
        protected abstract InsertClass CreateObject(int index);

        [IterationSetup]
        public void PrepareBatch()
        {
            _realm.Write(() => _realm.RemoveAll<InsertClass>());
            _batch = Enumerable.Range(0, ObjectCount).Select(CreateObject).ToArray();
        }

        [Benchmark(Description = "Write ObjectCount objects with a payload of the size in the size column, in one committed transaction")]
        public void Write()
        {
            _realm.Write(() =>
            {
                _realm.Add(_batch);
            });
        }

        protected partial class InsertClass : IRealmObject
        {
            public partial string? StringValue { get; set; }

            public partial bool BoolValue { get; set; }

            public partial int IntValue { get; set; }

            public partial DateTimeOffset DateValue { get; set; }

            public partial byte[]? Bytes { get; set; }
        }
    }

    public partial class EmptyWriteTests : BenchmarkBase
    {
        protected override Type[] SchemaTypes => new[] { typeof(Dummy) };

        [Benchmark(Description = "Commit an empty write transaction")]
        public void Write()
        {
            using var transaction = _realm.BeginWrite();
            transaction.Commit();
        }

        private sealed partial class Dummy : IRealmObject
        {
            public partial int Value { get; set; }
        }
    }

    [InvocationCount(1)]
    public class BinaryWriteTests : WriteTests
    {
        private const int Bytes_128B = 128;
        private const int Bytes_1KB = 1024;
        private const int Bytes_100KB = 100 * 1024;

        private byte[][] _payloads = null!;

        [Params(Bytes_128B, Bytes_1KB, Bytes_100KB)]
        public int BinarySize { get; set; }

        protected override void SeedData()
        {
            _payloads = Enumerable.Range(0, MaxObjectCount).Select(_ => _faker.Random.Bytes(BinarySize)).ToArray();
        }

        protected override InsertClass CreateObject(int index) => new() { Bytes = _payloads[index] };
    }

    [InvocationCount(1)]
    public class StringWriteTests : WriteTests
    {
        private string[] _payloads = null!;

        [Params(20, 200)]
        public int StringLength { get; set; }

        protected override void SeedData()
        {
            _payloads = Enumerable.Range(0, MaxObjectCount).Select(_ => _faker.Random.Utf16String(StringLength, StringLength)).ToArray();
        }

        protected override InsertClass CreateObject(int index) => new() { StringValue = _payloads[index] };
    }
}
