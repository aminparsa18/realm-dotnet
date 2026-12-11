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
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using Realms.Helpers;

namespace Realms;

/// <summary>
/// Translates a predicate that the per-node query handle cannot express (collection and backlink operators,
/// conditionals on a property) into Realm's string query language. The result is applied with the same native
/// call as <c>Filter</c>, so no new native code is involved.
/// </summary>
internal sealed class QueryStringTranslator
{
    private readonly Realm _realm;
    private readonly List<QueryArgument> _arguments;
    private readonly Dictionary<ParameterExpression, Scope> _scopes = new();
    private int _subqueryCount;

    internal QueryStringTranslator(Realm realm, List<QueryArgument> arguments)
    {
        _realm = realm;
        _arguments = arguments;
    }

    private readonly record struct Scope(string Path, string Quantifier);

    /// <summary>
    /// Whether the predicate uses something only the string translation can express: an operator or member on a
    /// collection reachable from the query parameter, or a conditional whose test reads a property.
    /// </summary>
    internal static bool RequiresQueryString(LambdaExpression lambda)
    {
        var detector = new Detector();
        detector.Visit(lambda.Body);
        return detector.Found;
    }

    internal string TranslatePredicate(LambdaExpression lambda)
    {
        _scopes[lambda.Parameters[0]] = new Scope(string.Empty, string.Empty);
        return Predicate(lambda.Body);
    }

    private string Predicate(Expression node)
    {
        node = Unwrap(node);
        switch (node)
        {
            case ConstantExpression { Value: bool b }:
                return b ? "TRUEPREDICATE" : "FALSEPREDICATE";

            case UnaryExpression { NodeType: ExpressionType.Not } not:
                return $"NOT ({Predicate(not.Operand)})";

            case BinaryExpression { NodeType: ExpressionType.AndAlso } and:
                return $"({Predicate(and.Left)} AND {Predicate(and.Right)})";

            case BinaryExpression { NodeType: ExpressionType.OrElse } or:
                return $"({Predicate(or.Left)} OR {Predicate(or.Right)})";

            case BinaryExpression binary:
                return Comparison(binary);

            case ConditionalExpression conditional when conditional.Type == typeof(bool):
                var test = Predicate(conditional.Test);
                return $"(({test} AND {Predicate(conditional.IfTrue)}) OR (NOT ({test}) AND {Predicate(conditional.IfFalse)}))";

            case MemberExpression member when member.Type == typeof(bool):
                return $"{Operand(member, null, out _)} == {AddArgument(true, typeof(bool))}";

            case MethodCallExpression call:
                return MethodCall(call);

            default:
                throw new NotSupportedException($"The expression '{node}' is not supported in a query that uses collection operators.");
        }
    }

    private string Comparison(BinaryExpression node)
    {
        var op = node.NodeType switch
        {
            ExpressionType.Equal => "==",
            ExpressionType.NotEqual => "!=",
            ExpressionType.LessThan => "<",
            ExpressionType.LessThanOrEqual => "<=",
            ExpressionType.GreaterThan => ">",
            ExpressionType.GreaterThanOrEqual => ">=",
            _ => throw new NotSupportedException($"The binary operator '{node.NodeType}' is not supported"),
        };

        // Translate the non-constant side first so the constant is converted to its type.
        if (Unwrap(node.Left) is ConstantExpression)
        {
            var right = Operand(node.Right, null, out var rightType);
            return $"{Operand(node.Left, rightType, out _)} {op} {right}";
        }

        var left = Operand(node.Left, null, out var leftType);
        return $"{left} {op} {Operand(node.Right, leftType, out _)}";
    }

    private string MethodCall(MethodCallExpression call)
    {
        var method = call.Method;

        if (method.DeclaringType == typeof(string))
        {
            return StringMethod(call);
        }

        if (method.DeclaringType == typeof(QueryMethods))
        {
            return QueryMethod(call);
        }

        var source = GetCollectionSource(call);
        if (source != null && IsRootedAtParameter(source))
        {
            return CollectionPredicate(call, source);
        }

        if (RealmResultsVisitor.TryGetInClause(call, out var values, out var item))
        {
            var itemText = Operand(item, null, out var itemType);
            var clauses = values.Cast<object?>().Select(v => $"{itemText} == {AddArgument(v, itemType)}").ToList();
            return clauses.Count == 0 ? "FALSEPREDICATE" : $"({string.Join(" OR ", clauses)})";
        }

        throw new NotSupportedException($"The method '{method.Name}' is not supported in a query predicate.");
    }

    private string StringMethod(MethodCallExpression call)
    {
        var method = call.Method;
        if (method.Name == nameof(string.IsNullOrEmpty))
        {
            var text = Operand(call.Arguments[0], null, out _);
            return $"({text} == NULL OR {text} == {AddArgument(string.Empty, typeof(string))})";
        }

        var op = method.Name switch
        {
            nameof(string.Contains) => "CONTAINS",
            nameof(string.StartsWith) => "BEGINSWITH",
            nameof(string.EndsWith) => "ENDSWITH",
            nameof(string.Equals) => "==",
            _ => throw new NotSupportedException($"The method '{method.Name}' is not supported in a query predicate."),
        };

        if (call.Object == null)
        {
            throw new NotSupportedException($"The method '{method}' is not supported in a query predicate.");
        }

        var caseSensitive = call.Arguments.Count < 2 || GetCaseSensitivity(call);
        var target = Operand(call.Object, null, out _);
        var value = Operand(call.Arguments[0], typeof(string), out _);
        return $"{target} {op}{(caseSensitive ? string.Empty : "[c]")} {value}";
    }

    private string QueryMethod(MethodCallExpression call)
    {
        var target = Operand(call.Arguments[0], null, out _);
        var value = Operand(call.Arguments[1], typeof(string), out _);
        switch (call.Method.Name)
        {
            case nameof(QueryMethods.Contains):
                return $"{target} CONTAINS{(GetCaseSensitivity(call) ? string.Empty : "[c]")} {value}";
            case nameof(QueryMethods.Like):
                var caseSensitive = !RealmResultsVisitor.TryExtractConstantValue(call.Arguments[2], out var flag) || flag is not false;
                return $"{target} LIKE{(caseSensitive ? string.Empty : "[c]")} {value}";
            case nameof(QueryMethods.FullTextSearch):
                return $"{target} TEXT {value}";
            default:
                throw new NotSupportedException($"The method '{call.Method.Name}' is not supported in a query predicate.");
        }
    }

    private static bool GetCaseSensitivity(MethodCallExpression call)
    {
        if (!RealmResultsVisitor.TryExtractConstantValue(call.Arguments[^1], out var argument) || argument is not StringComparison comparison)
        {
            throw new NotSupportedException($"The method '{call.Method}' has to be invoked with a string and StringComparison constant arguments.");
        }

        return comparison switch
        {
            StringComparison.Ordinal => true,
            StringComparison.OrdinalIgnoreCase => false,
            _ => throw new NotSupportedException($"The comparison {comparison} is not yet supported. Use {StringComparison.Ordinal} or {StringComparison.OrdinalIgnoreCase}."),
        };
    }

    // Any/All/Contains/Count with a predicate on a collection or backlinks property.
    private string CollectionPredicate(MethodCallExpression call, Expression source)
    {
        var path = Path(source);
        var elementType = GetElementType(source.Type);
        var predicate = GetLambdaArgument(call);
        var isObject = typeof(IRealmObjectBase).IsAssignableFrom(elementType);

        switch (call.Method.Name)
        {
            case nameof(Enumerable.Any):
                if (predicate == null)
                {
                    return $"{path}.@count > 0";
                }

                return isObject
                    ? $"{Subquery(path, predicate, negate: false)} > 0"
                    : PrimitiveQuantifier("ANY", path, predicate);

            case nameof(Enumerable.All):
                if (predicate == null)
                {
                    throw new NotSupportedException("All requires a predicate.");
                }

                return isObject
                    ? $"{Subquery(path, predicate, negate: true)} == 0"
                    : PrimitiveQuantifier("ALL", path, predicate);

            case nameof(Enumerable.Contains):
                return $"ANY {path} == {Operand(call.Arguments[^1], elementType, out _)}";

            default:
                throw new NotSupportedException($"The method '{call.Method.Name}' is not supported on a collection inside a query predicate. Supported: Any, All, Count, Contains.");
        }
    }

    private string Subquery(string path, LambdaExpression predicate, bool negate)
    {
        var variable = $"$x{++_subqueryCount}";
        _scopes[predicate.Parameters[0]] = new Scope(variable, string.Empty);
        var body = Predicate(predicate.Body);
        return $"SUBQUERY({path}, {variable}, {(negate ? $"NOT ({body})" : body)}).@count";
    }

    private string PrimitiveQuantifier(string quantifier, string path, LambdaExpression predicate)
    {
        var body = Unwrap(predicate.Body);
        if (body is not (BinaryExpression { NodeType: not (ExpressionType.AndAlso or ExpressionType.OrElse) } or MethodCallExpression))
        {
            throw new NotSupportedException($"A predicate on a collection of primitive values must be a single comparison. Unable to process '{predicate}'.");
        }

        _scopes[predicate.Parameters[0]] = new Scope(path, quantifier);
        return Predicate(body);
    }

    private string Operand(Expression node, Type? hint, out Type type)
    {
        node = Unwrap(node);
        type = node.Type;

        switch (node)
        {
            case ConstantExpression constant:
                return AddArgument(constant.Value, hint);

            case ParameterExpression parameter:
                return Path(parameter);

            case MemberExpression { Member.Name: "Count" or "Length" } member when IsRootedAtParameter(member.Expression) && member.Expression!.Type.IsAssignableTo(typeof(IEnumerable)):
                type = typeof(int);
                return $"{Path(member.Expression!)}.@count";

            case MemberExpression { Member.Name: "Length" } stringLength when IsRootedAtParameter(stringLength.Expression) && stringLength.Expression!.Type == typeof(string):
                type = typeof(int);
                return $"{Path(stringLength.Expression!)}.@size";

            case MemberExpression member when IsRootedAtParameter(member):
                return Path(member);

            case MethodCallExpression { Method.Name: nameof(Enumerable.Count) or nameof(Enumerable.LongCount) } count when GetCollectionSource(count) is { } source && IsRootedAtParameter(source):
                type = count.Method.ReturnType;
                var lambda = GetLambdaArgument(count);
                if (lambda == null)
                {
                    return $"{Path(source)}.@count";
                }

                if (!typeof(IRealmObjectBase).IsAssignableFrom(GetElementType(source.Type)))
                {
                    throw new NotSupportedException("Count with a predicate is only supported on collections of Realm objects.");
                }

                return Subquery(Path(source), lambda, negate: false);

            default:
                throw new NotSupportedException($"The expression '{node}' is not supported in a query that uses collection operators. Use a persisted property or a captured value.");
        }
    }

    private string Path(Expression node)
    {
        node = Unwrap(node);
        if (node is ParameterExpression parameter)
        {
            if (!_scopes.TryGetValue(parameter, out var scope))
            {
                throw new NotSupportedException($"The parameter '{parameter.Name}' is not part of the query.");
            }

            var text = scope.Path.Length == 0 ? throw new NotSupportedException("The query object itself cannot be used as a value here.") : scope.Path;
            return scope.Quantifier.Length == 0 ? text : $"{scope.Quantifier} {text}";
        }

        if (node is MemberExpression member && member.Expression != null)
        {
            if (member.Member.DeclaringType == typeof(RealmValue))
            {
                throw new NotSupportedException($"Members of RealmValue cannot be used in a query that uses collection operators. Unable to process '{node}'.");
            }

            var parent = Unwrap(member.Expression);
            var name = member.Member.GetMappedOrOriginalName();
            EnsurePersisted(parent.Type, name, node);
            if (parent is ParameterExpression root)
            {
                if (!_scopes.TryGetValue(root, out var scope))
                {
                    throw new NotSupportedException($"The parameter '{root.Name}' is not part of the query.");
                }

                var prefix = scope.Path.Length == 0 ? string.Empty : $"{scope.Path}.";
                return $"{prefix}{name}";
            }

            if (!typeof(IRealmObjectBase).IsAssignableFrom(parent.Type))
            {
                throw new NotSupportedException($"Only links to other Realm objects can be traversed in a query. Unable to process '{node}'.");
            }

            return $"{Path(parent)}.{name}";
        }

        throw new NotSupportedException($"The expression '{node}' is not a persisted property.");
    }

    // Core would reject an unknown name with a parser error; report it the way the rest of the LINQ provider does.
    private void EnsurePersisted(Type ownerType, string? name, Expression node)
    {
        if (name == null ||
            !_realm.Metadata.TryGetValue(ownerType.GetMappedOrOriginalName(), out var metadata) ||
            !metadata.Schema.TryFindProperty(name, out _))
        {
            throw new NotSupportedException($"The member '{name}' is not a persisted property of {ownerType.Name}, so it cannot be used in a query.\nUnable to process '{node}'.");
        }
    }

    private string AddArgument(object? value, Type? hint)
    {
        if (value is null)
        {
            return "NULL";
        }

        if (value is char c && hint == typeof(string))
        {
            value = c.ToString();
        }

        var type = hint == null ? value.GetType() : Nullable.GetUnderlyingType(hint) ?? hint;
        RealmValue realmValue;
        if (value is IRealmObjectBase obj)
        {
            if (!obj.IsManaged || !obj.IsValid)
            {
                throw new NotSupportedException($"The objects used in a query should be managed Realm objects.\nUnable to process '{obj}'.");
            }

            realmValue = RealmValue.Object(obj);
        }
        else if (value is Enum or char)
        {
            realmValue = Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        else if (type == typeof(byte) || type == typeof(short) || type == typeof(int) || type == typeof(long) ||
                 type == typeof(RealmInteger<byte>) || type == typeof(RealmInteger<short>) || type == typeof(RealmInteger<int>) || type == typeof(RealmInteger<long>))
        {
            realmValue = Operator.Convert<long>(value);
        }
        else if (type == typeof(float))
        {
            realmValue = Operator.Convert<float>(value);
        }
        else if (type == typeof(double))
        {
            realmValue = Operator.Convert<double>(value);
        }
        else if (type == typeof(decimal))
        {
            realmValue = Operator.Convert<decimal>(value);
        }
        else
        {
            realmValue = Operator.Convert<RealmValue>(value);
        }

        _arguments.Add(realmValue);
        return $"${_arguments.Count - 1}";
    }

    private static Expression Unwrap(Expression node)
    {
        while (node.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked or ExpressionType.Quote or ExpressionType.TypeAs)
        {
            node = ((UnaryExpression)node).Operand;
        }

        return node;
    }

    private static bool IsRootedAtParameter(Expression? node)
    {
        while (node != null)
        {
            node = Unwrap(node);
            if (node is ParameterExpression)
            {
                return true;
            }

            node = (node as MemberExpression)?.Expression;
        }

        return false;
    }

    // The collection a LINQ or ICollection method is invoked on: the first argument of an extension method, or the instance.
    private static Expression? GetCollectionSource(MethodCallExpression call)
    {
        var source = call.Object ?? (call.Arguments.Count > 0 ? call.Arguments[0] : null);
        return source == null || source.Type == typeof(string) ? null : Unwrap(source);
    }

    private static LambdaExpression? GetLambdaArgument(MethodCallExpression call)
    {
        var last = call.Arguments.Count > 0 ? Unwrap(call.Arguments[^1]) : null;
        return last as LambdaExpression;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "The types are collection properties of Realm models, whose interfaces are already required by the generated model code.")]
    private static Type GetElementType(Type collectionType)
    {
        var enumerable = collectionType.IsGenericType && collectionType.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? collectionType
            : collectionType.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return enumerable?.GetGenericArguments()[0] ?? typeof(object);
    }

    private sealed class Detector : ExpressionVisitor
    {
        internal bool Found { get; private set; }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            var source = GetCollectionSource(node);
            if (source != null && IsRootedAtParameter(source) && source.Type.IsAssignableTo(typeof(IEnumerable)))
            {
                Found = true;
            }

            return base.VisitMethodCall(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            // A property of a linked object (p.Owner.Name): the query handle only reaches the object's own properties.
            if (node.Expression is MemberExpression link &&
                IsRootedAtParameter(link) &&
                typeof(IRealmObjectBase).IsAssignableFrom(link.Type))
            {
                Found = true;
            }

            if (node.Member.Name is "Count" or "Length" && node.Expression != null && IsRootedAtParameter(node.Expression) && node.Expression.Type.IsAssignableTo(typeof(IEnumerable)))
            {
                Found = true;
            }

            return base.VisitMember(node);
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            if (node.Type == typeof(bool))
            {
                Found = true;
            }

            return base.VisitConditional(node);
        }
    }
}
