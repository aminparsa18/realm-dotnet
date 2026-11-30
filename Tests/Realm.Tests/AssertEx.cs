////////////////////////////////////////////////////////////////////////////
//
// Copyright 2026 Realm Inc.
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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Realms.Tests;

/// <summary>
/// Assertions that xUnit does not provide.
/// </summary>
public static class AssertEx
{
    /// <summary>
    /// Verifies that two sequences hold the same items, each the same number of times, in any order.
    /// Items are compared with <see cref="AreEqual"/> unless a comparer is given.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="expected">The expected items.</param>
    /// <param name="actual">The actual items; the assertion fails if this is <c>null</c>.</param>
    /// <param name="comparer">Optional item comparer.</param>
    public static void Equivalent<T>(IEnumerable<T> expected, IEnumerable<T>? actual, IEqualityComparer<T>? comparer = null)
        => Equivalent(expected, actual, comparer == null ? (a, b) => AreEqual(a, b) : (a, b) => comparer.Equals(a, b));

    /// <summary>Verifies that two dictionaries or key/value sequences hold the same pairs, in any order.</summary>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="expected">The expected pairs.</param>
    /// <param name="actual">The actual pairs; the assertion fails if this is <c>null</c>.</param>
    /// <param name="valueComparer">Optional comparer for the values. Keys use the default equality.</param>
    public static void Equivalent<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> expected, IEnumerable<KeyValuePair<TKey, TValue>>? actual, IEqualityComparer<TValue>? valueComparer = null)
        => Equivalent(expected, actual, PairEquals<TKey, TValue>(valueComparer));

    /// <summary>Verifies that two sequences hold the same items, each the same number of times, in any order.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="expected">The expected items.</param>
    /// <param name="actual">The actual items; the assertion fails if this is <c>null</c>.</param>
    /// <param name="areEqual">Decides whether an expected item matches an actual one.</param>
    public static void Equivalent<T>(IEnumerable<T> expected, IEnumerable<T>? actual, Func<T, T, bool> areEqual)
    {
        Assert.NotNull(actual);
        var (missing, unexpected) = Diff(expected, actual, areEqual);
        if (missing.Count > 0 || unexpected.Count > 0)
        {
            Assert.Fail($"Collections are not equivalent.{Environment.NewLine}" +
                        $"Expected:   {Format(expected)}{Environment.NewLine}" +
                        $"Actual:     {Format(actual)}{Environment.NewLine}" +
                        $"Missing:    {Format(missing)}{Environment.NewLine}" +
                        $"Unexpected: {Format(unexpected)}");
        }
    }

    /// <summary>Verifies that two sequences do not hold the same items in any order.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="expected">The items <paramref name="actual"/> must not be equivalent to.</param>
    /// <param name="actual">The actual items.</param>
    public static void NotEquivalent<T>(IEnumerable<T> expected, IEnumerable<T> actual)
    {
        var (missing, unexpected) = Diff(expected, actual, (a, b) => AreEqual(a, b));
        if (missing.Count == 0 && unexpected.Count == 0)
        {
            Assert.Fail($"Expected collections not to be equivalent, but both are {Format(actual)}");
        }
    }

    private static Func<KeyValuePair<TKey, TValue>, KeyValuePair<TKey, TValue>, bool> PairEquals<TKey, TValue>(IEqualityComparer<TValue>? valueComparer)
        => (a, b) => AreEqual(a.Key, b.Key) && (valueComparer?.Equals(a.Value, b.Value) ?? AreEqual(a.Value, b.Value));

    /// <summary>
    /// The default item equality: sequences (other than strings) are compared element by element, so nested lists
    /// and byte arrays compare by content; everything else uses <see cref="object.Equals(object, object)"/>.
    /// </summary>
    private static bool AreEqual(object? a, object? b)
    {
        if (a is IEnumerable ea and not string && b is IEnumerable eb and not string)
        {
            var left = ea.Cast<object?>().ToList();
            var right = eb.Cast<object?>().ToList();
            return left.Count == right.Count && left.Zip(right).All(p => AreEqual(p.First, p.Second));
        }

        return Equals(a, b);
    }

    private static (List<T> Missing, List<T> Unexpected) Diff<T>(IEnumerable<T> expected, IEnumerable<T> actual, Func<T, T, bool> areEqual)
    {
        var missing = expected.ToList();
        var unexpected = new List<T>();
        foreach (var item in actual)
        {
            var index = missing.FindIndex(e => areEqual(e, item));
            if (index >= 0)
            {
                missing.RemoveAt(index);
            }
            else
            {
                unexpected.Add(item);
            }
        }

        return (missing, unexpected);
    }

    private static string Format<T>(IEnumerable<T> items)
    {
        var list = items.Take(51).Select(i => i is null ? "null" : i.ToString()).ToList();
        return "[" + string.Join(", ", list.Take(50)) + (list.Count > 50 ? ", ..." : string.Empty) + "]";
    }
}
