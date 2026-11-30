////////////////////////////////////////////////////////////////////////////
//
// Copyright 2016 Realm Inc.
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
using System.Reflection;
using System.Threading.Tasks;
using Xunit;

namespace Realms.Tests.Database;

[Preserve(AllMembers = true)]
public class APITests
{
    [Theory]
    [InlineData(typeof(IRealmCollection<Person>))]
    [InlineData(typeof(RealmResults<Person>))]
    [InlineData(typeof(RealmList<Person>))]
    [InlineData(typeof(RealmSet<Person>))]
    public void RealmCollectionContravariance(Type type)
    {
        Assert.True(typeof(IRealmCollection<IRealmObjectBase>).IsAssignableFrom(type));
    }

    [Fact]
    public void RealmIntegerApi()
    {
        var five = new RealmInteger<long>(5);
        Assert.True(five == 5);
        Assert.True(five != 10);
        Assert.True(five.Equals(5));
        Assert.Equal(10, five + 5);
        Assert.False(five > 5);
        Assert.False(five < 5);
        Assert.True(five > 3);
        Assert.True(five < 7);
        Assert.Equal(1, five / 5);
        Assert.Equal(25, five * 5);
        Assert.Equal(2, five - 3);

        Assert.Throws<NotSupportedException>(() => five.Increment());
        Assert.Throws<NotSupportedException>(() => five.Decrement());
        Assert.Throws<NotSupportedException>(() => five.Increment(5));
        Assert.Throws<NotSupportedException>(() => five++);
        Assert.Throws<NotSupportedException>(() => five--);

        var ten = new RealmInteger<long>(10);
        Assert.False(five == ten);
        Assert.True(five != ten);
        Assert.NotEqual(10, five);
        Assert.True(ten > five);
        Assert.False(ten < five);
        Assert.True(five < ten);
        Assert.False(five > ten);
        Assert.Equal(15, ten + five);
        Assert.Equal(5, ten - five);
        Assert.Equal(-5, five - ten);
        Assert.Equal(50, five * ten);
        Assert.Equal(50, ten * five);
        Assert.Equal(2, ten / five);
        Assert.Equal(0.5, (double)five / ten);

        var fifteen = new RealmInteger<long>(15);

        var integers = new[]
        {
            fifteen,
            five,
            ten
        };

        Assert.Equal(new[] { five, ten, fifteen }, integers.OrderBy(i => i));
        Assert.Equal(new[] { fifteen, ten, five }, integers.OrderByDescending(i => i));
    }

    [Fact]
    public void TestTaskTimeout()
    {
        TestHelpers.RunAsyncTest(async () =>
        {
            await TestHelpers.AssertThrows<TimeoutException>(() => GetVoidTask().Timeout(10));

            var ex = await TestHelpers.AssertThrows<TimeoutException>(() => GetVoidTask().Timeout(10, detail: "some detail"));
            Assert.Contains("some detail", ex.Message, StringComparison.Ordinal);

            var errorTask = Task.FromException(new ArgumentException("invalid argument"));
            var ex2 = await TestHelpers.AssertThrows<ArgumentException>(() => GetVoidTask().Timeout(10, errorTask));
            Assert.Contains("invalid argument", ex2.Message, StringComparison.Ordinal);

            await TestHelpers.AssertThrows<TimeoutException>(() => GetIntTask().Timeout(10));

            var ex3 = await TestHelpers.AssertThrows<TimeoutException>(() => GetIntTask().Timeout(10, detail: "another detail"));
            Assert.Contains("another detail", ex3.Message, StringComparison.Ordinal);

            var ex4 = await TestHelpers.AssertThrows<ArgumentException>(() => GetFaultedIntTask().Timeout(1000));
            Assert.Contains("super invalid", ex4.Message, StringComparison.Ordinal);

            static async Task<int> GetIntTask()
            {
                await Task.Delay(100);
                return 5;
            }

            static Task GetVoidTask() => Task.Delay(100);

            static async Task<int> GetFaultedIntTask()
            {
                await Task.Delay(1);
                throw new ArgumentException("super invalid");
            }
        });
    }

    [Fact]
    public void TestQueryMethods()
    {
        Assert.Throws<NotSupportedException>(() => QueryMethods.Contains("foo", "bar", StringComparison.Ordinal));
        Assert.Throws<NotSupportedException>(() => QueryMethods.Like("foo", "bar"));
        Assert.Throws<NotSupportedException>(() => QueryMethods.FullTextSearch("foo", "bar"));
        Assert.Throws<NotSupportedException>(() => QueryMethods.GeoWithin(null, new GeoCircle((0, 0), 10)));

        // Sanity check that we've covered all methods above.
        Assert.Equal(4, typeof(QueryMethods).GetMethods(BindingFlags.Public | BindingFlags.Static).Length);
    }
}
