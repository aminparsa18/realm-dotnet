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
using System.Collections.Generic;
using System.Linq;

namespace Realms;

/// <summary>
/// Computes Sum, Min, Max and Average over a property of the matching objects. Realm Core's wrapper does not
/// expose aggregates over a whole result set, so the values are read one by one (zero-copy) and aggregated with
/// the matching LINQ to Objects operator, which keeps its exact semantics: nulls are ignored, an empty sequence sums
/// to zero and throws for Min, Max and Average over a non-nullable type, and integer sums are checked for overflow.
/// </summary>
internal static class AggregateOperators
{
    internal static bool IsAggregate(string methodName) =>
        methodName is nameof(Queryable.Sum) or nameof(Queryable.Min) or nameof(Queryable.Max) or nameof(Queryable.Average);

    /// <summary>
    /// Whether <paramref name="type"/> can be aggregated by <paramref name="op"/>.
    /// </summary>
    internal static bool IsSupported(string op, Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        if (op is nameof(Queryable.Min) or nameof(Queryable.Max) && underlying == typeof(DateTimeOffset))
        {
            return true;
        }

        return underlying == typeof(int) || underlying == typeof(long) || underlying == typeof(float) ||
               underlying == typeof(double) || underlying == typeof(decimal);
    }

    internal static object? Compute(string op, Type propertyType, IEnumerable<RealmValue> values)
    {
        if (propertyType == typeof(int))
        {
            return Numeric(op, values.Select(v => v.As<int>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(int?))
        {
            return Numeric(op, values.Select(v => v.As<int?>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(long))
        {
            return Numeric(op, values.Select(v => v.As<long>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(long?))
        {
            return Numeric(op, values.Select(v => v.As<long?>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(float))
        {
            return Numeric(op, values.Select(v => v.As<float>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(float?))
        {
            return Numeric(op, values.Select(v => v.As<float?>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(double))
        {
            return Numeric(op, values.Select(v => v.As<double>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(double?))
        {
            return Numeric(op, values.Select(v => v.As<double?>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(decimal))
        {
            return Numeric(op, values.Select(v => v.As<decimal>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(decimal?))
        {
            return Numeric(op, values.Select(v => v.As<decimal?>()), Enumerable.Sum, Enumerable.Min, Enumerable.Max, Enumerable.Average);
        }

        if (propertyType == typeof(DateTimeOffset))
        {
            return Ordered(op, values.Select(v => v.As<DateTimeOffset>()));
        }

        if (propertyType == typeof(DateTimeOffset?))
        {
            return Ordered(op, values.Select(v => v.As<DateTimeOffset?>()));
        }

        throw new NotSupportedException($"{op} is not supported for properties of type {propertyType.Name}.");
    }

    private static object? Numeric<T, TSum, TAverage>(
        string op,
        IEnumerable<T> values,
        Func<IEnumerable<T>, TSum> sum,
        Func<IEnumerable<T>, T> min,
        Func<IEnumerable<T>, T> max,
        Func<IEnumerable<T>, TAverage> average) => op switch
        {
            nameof(Queryable.Sum) => sum(values),
            nameof(Queryable.Min) => min(values),
            nameof(Queryable.Max) => max(values),
            nameof(Queryable.Average) => average(values),
            _ => throw new NotSupportedException($"The aggregate '{op}' is not supported."),
        };

    private static object? Ordered<T>(string op, IEnumerable<T> values) => op switch
    {
        nameof(Queryable.Min) => values.Min(),
        nameof(Queryable.Max) => values.Max(),
        _ => throw new NotSupportedException($"{op} is not supported for properties of type {typeof(T).Name}."),
    };
}
