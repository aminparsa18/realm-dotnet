using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;
using Xunit.v3;

namespace Realms.Tests
{
    /// <summary>
    /// xUnit data attribute with NUnit's <c>[TestCaseSource]</c> semantics: the source is a static field, property or
    /// parameterless method (any visibility, also on base types) returning a sequence. An <c>object[]</c> item is spread
    /// over the parameters, any other item is passed as the single argument.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class TestCaseSourceAttribute : DataAttribute
    {
        public TestCaseSourceAttribute(string sourceName)
            : this(null, sourceName)
        {
        }

        public TestCaseSourceAttribute(Type? sourceType, string sourceName)
        {
            SourceType = sourceType;
            SourceName = sourceName;
        }

        public Type? SourceType { get; }

        public string SourceName { get; }

        public override ValueTask<IReadOnlyCollection<ITheoryDataRow>> GetData(MethodInfo testMethod, DisposalTracker disposalTracker)
        {
            var parameters = testMethod.GetParameters();
            var sourceType = SourceType ?? testMethod.ReflectedType ?? testMethod.DeclaringType!;

            IReadOnlyCollection<ITheoryDataRow> rows = DataSourceHelpers.GetSourceValues(sourceType, SourceName)
                .Select(item => (ITheoryDataRow)new TheoryDataRow(DataSourceHelpers.ToArguments(item, parameters)))
                .ToArray();

            return new(rows);
        }

        public override bool SupportsDiscoveryEnumeration() => false;
    }

    /// <summary>
    /// The values a parameter of a <see cref="CombinatorialAttribute"/> test takes (NUnit's <c>[Values]</c>).
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class ValuesAttribute : Attribute
    {
        public ValuesAttribute(params object?[]? values)
        {
            Values = values ?? new object?[] { null };
        }

        public object?[] Values { get; }
    }

    /// <summary>
    /// A static member providing the values a parameter of a <see cref="CombinatorialAttribute"/> test takes
    /// (NUnit's <c>[ValueSource]</c>).
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class ValueSourceAttribute : Attribute
    {
        public ValueSourceAttribute(string sourceName)
            : this(null, sourceName)
        {
        }

        public ValueSourceAttribute(Type? sourceType, string sourceName)
        {
            SourceType = sourceType;
            SourceName = sourceName;
        }

        public Type? SourceType { get; }

        public string SourceName { get; }
    }

    /// <summary>
    /// Runs the test for every combination of its parameter values, taken from <see cref="ValuesAttribute"/> and
    /// <see cref="ValueSourceAttribute"/>, or every value of a <c>bool</c> or enum parameter without either
    /// (NUnit's default combinatorial behavior).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class CombinatorialAttribute : DataAttribute
    {
        public override ValueTask<IReadOnlyCollection<ITheoryDataRow>> GetData(MethodInfo testMethod, DisposalTracker disposalTracker)
        {
            var parameters = testMethod.GetParameters();
            var sourceType = testMethod.ReflectedType ?? testMethod.DeclaringType!;

            var valueSets = parameters
                .Select(p => GetParameterValues(p, sourceType).Select(v => DataSourceHelpers.ConvertArgument(v, p.ParameterType)).ToArray())
                .ToArray();

            IEnumerable<object?[]> combinations = new[] { Array.Empty<object?>() };
            foreach (var set in valueSets)
            {
                combinations = combinations.SelectMany(prefix => set.Select(value => prefix.Append(value).ToArray())).ToArray();
            }

            IReadOnlyCollection<ITheoryDataRow> rows = combinations.Select(args => (ITheoryDataRow)new TheoryDataRow(args)).ToArray();
            return new(rows);
        }

        public override bool SupportsDiscoveryEnumeration() => false;

        private static IEnumerable<object?> GetParameterValues(ParameterInfo parameter, Type sourceType)
        {
            if (parameter.GetCustomAttribute<ValuesAttribute>() is { } values)
            {
                return values.Values;
            }

            if (parameter.GetCustomAttribute<ValueSourceAttribute>() is { } source)
            {
                return DataSourceHelpers.GetSourceValues(source.SourceType ?? sourceType, source.SourceName);
            }

            var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
            if (type == typeof(bool))
            {
                return new object?[] { true, false };
            }

            if (type.IsEnum)
            {
                return Enum.GetValues(type).Cast<object?>();
            }

            throw new InvalidOperationException($"Parameter '{parameter.Name}' of {parameter.Member.DeclaringType?.Name}.{parameter.Member.Name} has no [Values] or [ValueSource].");
        }
    }

    internal static class DataSourceHelpers
    {
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static IEnumerable<object?> GetSourceValues(Type type, string name)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                object? value;
                if (current.GetField(name, StaticMembers) is { } field)
                {
                    value = field.GetValue(null);
                }
                else if (current.GetProperty(name, StaticMembers) is { } property)
                {
                    value = property.GetValue(null);
                }
                else if (current.GetMethod(name, StaticMembers, null, Type.EmptyTypes, null) is { } method)
                {
                    value = method.Invoke(null, null);
                }
                else
                {
                    continue;
                }

                return value is IEnumerable enumerable and not string
                    ? enumerable.Cast<object?>().ToArray()
                    : throw new InvalidOperationException($"Data source {current.Name}.{name} must return a sequence, but returned {value?.GetType().Name ?? "null"}.");
            }

            throw new InvalidOperationException($"Data source '{name}' was not found as a static field, property or parameterless method on {type.Name} or its base types.");
        }

        public static object?[] ToArguments(object? item, ParameterInfo[] parameters)
        {
            object?[] args;
            if (item is ITheoryDataRow row)
            {
                args = row.GetData();
            }
            else if (item?.GetType().FullName?.StartsWith("NUnit.Framework.TestCaseData", StringComparison.Ordinal) == true
                && item.GetType().GetProperty("Arguments")?.GetValue(item) is object?[] testCaseArgs)
            {
                args = testCaseArgs;
            }
            else if (item is object?[] array && !(parameters.Length == 1 && parameters[0].ParameterType.IsInstanceOfType(array)))
            {
                args = array;
            }
            else
            {
                args = new[] { item };
            }

            return args.Select((a, i) => i < parameters.Length ? ConvertArgument(a, parameters[i].ParameterType) : a).ToArray();
        }

        /// <summary>
        /// Converts between numeric types the way NUnit does (e.g. an <c>int</c> literal for a <c>long</c> parameter).
        /// </summary>
        public static object? ConvertArgument(object? value, Type targetType)
        {
            if (value == null || targetType.IsInstanceOfType(value))
            {
                return value;
            }

            var type = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (value is IConvertible && (type.IsPrimitive || type == typeof(decimal)) && value.GetType() != typeof(string))
            {
                return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
            }

            return value;
        }
    }
}
