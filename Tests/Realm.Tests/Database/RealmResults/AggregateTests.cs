////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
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
using Xunit;

namespace Realms.Tests.Database;

/// <summary>
/// Sum, Min, Max, Average and LongCount. Every expectation is computed with LINQ to Objects over the same values.
/// </summary>
[Preserve(AllMembers = true)]
public class AggregateTests : RealmInstanceTest
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private sealed record Row(int I, long L, float F, double D, decimal M, DateTimeOffset T, int? NI, double? ND, DateTimeOffset? NT);

    private static readonly Row[] Rows =
    {
        new(3, 30, 1.5f, 2.5, 1.25m, T0, 10, 1.0, T0.AddHours(1)),
        new(-1, 10, 2.5f, 0.5, 2.75m, T0.AddDays(1), null, 3.0, null),
        new(8, 20, 0f, 4.0, 0m, T0.AddDays(-1), 4, null, T0.AddDays(2)),
    };

    protected override void CustomSetUp()
    {
        base.CustomSetUp();

        _realm.Write(() =>
        {
            foreach (var r in Rows)
            {
                _realm.Add(new AllTypesObject
                {
                    RequiredStringProperty = string.Empty,
                    Int32Property = r.I,
                    Int64Property = r.L,
                    SingleProperty = r.F,
                    DoubleProperty = r.D,
                    DecimalProperty = r.M,
                    DateTimeOffsetProperty = r.T,
                    NullableInt32Property = r.NI,
                    NullableDoubleProperty = r.ND,
                    NullableDateTimeOffsetProperty = r.NT,
                });
            }

            var rex = _realm.Add(new Dog { Name = "Rex", Age = 1 });
            var fido = _realm.Add(new Dog { Name = "Fido", Age = 5 });
            _realm.Add(new Owner { Name = "Alice", TopDog = rex });
            _realm.Add(new Owner { Name = "Bob", TopDog = fido });
            _realm.Add(new Owner { Name = "Nobody" });
        });
    }

    private IQueryable<AllTypesObject> All => _realm.All<AllTypesObject>();

    [Fact]
    public void Sum_AllNumericTypes()
    {
        Assert.Equal(Rows.Sum(r => r.I), All.Sum(a => a.Int32Property));
        Assert.Equal(Rows.Sum(r => r.L), All.Sum(a => a.Int64Property));
        Assert.Equal(Rows.Sum(r => r.F), All.Sum(a => a.SingleProperty));
        Assert.Equal(Rows.Sum(r => r.D), All.Sum(a => a.DoubleProperty));
        Assert.Equal(Rows.Sum(r => r.M), All.Sum(a => a.DecimalProperty));
        Assert.Equal(Rows.Sum(r => r.NI), All.Sum(a => a.NullableInt32Property));
        Assert.Equal(Rows.Sum(r => r.ND), All.Sum(a => a.NullableDoubleProperty));
    }

    [Fact]
    public void MinMax_AllTypes()
    {
        Assert.Equal(Rows.Min(r => r.I), All.Min(a => a.Int32Property));
        Assert.Equal(Rows.Max(r => r.L), All.Max(a => a.Int64Property));
        Assert.Equal(Rows.Min(r => r.F), All.Min(a => a.SingleProperty));
        Assert.Equal(Rows.Max(r => r.D), All.Max(a => a.DoubleProperty));
        Assert.Equal(Rows.Min(r => r.M), All.Min(a => a.DecimalProperty));
        Assert.Equal(Rows.Min(r => r.T), All.Min(a => a.DateTimeOffsetProperty));
        Assert.Equal(Rows.Max(r => r.T), All.Max(a => a.DateTimeOffsetProperty));
        Assert.Equal(Rows.Min(r => r.NI), All.Min(a => a.NullableInt32Property));
        Assert.Equal(Rows.Max(r => r.ND), All.Max(a => a.NullableDoubleProperty));
        Assert.Equal(Rows.Min(r => r.NT), All.Min(a => a.NullableDateTimeOffsetProperty));
        Assert.Equal(Rows.Max(r => r.NT), All.Max(a => a.NullableDateTimeOffsetProperty));
    }

    [Fact]
    public void Average_AllNumericTypes()
    {
        Assert.Equal(Rows.Average(r => r.I), All.Average(a => a.Int32Property));
        Assert.Equal(Rows.Average(r => r.L), All.Average(a => a.Int64Property));
        Assert.Equal(Rows.Average(r => r.F), All.Average(a => a.SingleProperty));
        Assert.Equal(Rows.Average(r => r.D), All.Average(a => a.DoubleProperty));
        Assert.Equal(Rows.Average(r => r.M), All.Average(a => a.DecimalProperty));
        Assert.Equal(Rows.Average(r => r.NI), All.Average(a => a.NullableInt32Property));
        Assert.Equal(Rows.Average(r => r.ND), All.Average(a => a.NullableDoubleProperty));
    }

    [Fact]
    public void Aggregates_RespectWhereTakeAndCollectionPredicates()
    {
        Assert.Equal(Rows.Where(r => r.I > 0).Sum(r => r.L), All.Where(a => a.Int32Property > 0).Sum(a => a.Int64Property));

        var sorted = Rows.OrderBy(r => r.I).Take(2);
        Assert.Equal(sorted.Sum(r => r.L), All.OrderBy(a => a.Int32Property).Take(2).Sum(a => a.Int64Property));

        var dogs = _realm.All<Dog>();
        Assert.Equal(2, _realm.All<Owner>().Where(o => o.TopDog != null).Count());
        Assert.Equal(6, dogs.Sum(d => d.Age));
    }

    [Fact]
    public void Aggregates_OverEmptyResults_MatchLinq()
    {
        var none = All.Where(a => a.Int32Property > 1000);
        Assert.Equal(0, none.Sum(a => a.Int32Property));
        Assert.Equal(0, none.Sum(a => a.NullableInt32Property));
        Assert.Null(none.Average(a => a.NullableInt32Property));
        Assert.Null(none.Min(a => a.NullableInt32Property));
        Assert.Throws<InvalidOperationException>(() => none.Average(a => a.Int32Property));
        Assert.Throws<InvalidOperationException>(() => none.Min(a => a.Int32Property));
        Assert.Throws<InvalidOperationException>(() => none.Max(a => a.DateTimeOffsetProperty));
    }

    [Fact]
    public void Aggregates_OverLinkedProperty()
    {
        var owners = _realm.All<Owner>().Where(o => o.TopDog != null);
        Assert.Equal(5, owners.Max(o => o.TopDog!.Age));
        Assert.Equal(6, owners.Sum(o => o.TopDog!.Age));
    }

    [Fact]
    public void Aggregates_AreComputedWhenCalled()
    {
        var query = All.Where(a => a.Int32Property > 0);
        Assert.Equal(11, query.Sum(a => a.Int32Property));

        _realm.Write(() => _realm.Add(new AllTypesObject { RequiredStringProperty = string.Empty, Int32Property = 4 }));
        Assert.Equal(15, query.Sum(a => a.Int32Property));
    }

    [Fact]
    public void LongCount_ReturnsLong()
    {
        Assert.Equal(3L, All.LongCount());
        Assert.Equal(2L, All.LongCount(a => a.Int32Property > 0));
        Assert.Equal(0L, All.LongCount(a => a.Int32Property > 100));
    }

    [Fact]
    public void Aggregate_OverComputedExpression_Throws()
    {
        var ex = Assert.Throws<NotSupportedException>(() => All.Sum(a => a.Int32Property * 2));
        Assert.Contains("persisted numeric property", ex.Message);
    }
}
