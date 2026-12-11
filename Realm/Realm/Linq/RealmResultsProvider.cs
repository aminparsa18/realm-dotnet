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
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Realms;

internal class RealmResultsProvider : IQueryProvider
{
    private readonly Realm _realm;
    private readonly Metadata? _metadata;

    private Metadata Metadata => _metadata ?? throw new NotSupportedException("Realm queries are not supported on collections of primitives");

    internal RealmResultsProvider(Realm realm, Metadata? metadata)
    {
        _realm = realm;
        _metadata = metadata;
    }

    internal RealmResultsVisitor MakeVisitor() => new RealmResultsVisitor(_realm, Metadata);

    // Enumeration and scalar operators (Count, Any, First, ...) must see the same expression, or the same
    // predicate can be accepted by one and rejected or translated differently by the other.
    internal static Expression PrepareExpression(Expression expression) =>
        PredicateSimplifier.Simplify(PartialEvaluator.EvaluateIndependentSubtrees(expression));

    public IQueryable<T> CreateQuery<T>(Expression expression)
    {
        if (expression is MethodCallExpression { Method.Name: nameof(Queryable.Select), Arguments.Count: 2 } select &&
            select.Method.DeclaringType == typeof(Queryable) &&
            !RealmResultsVisitor.IsIdentitySelector((LambdaExpression)StripQuotes(select.Arguments[1])))
        {
            return CreateProjection<T>(select);
        }

        if (expression is MethodCallExpression { Method.Name: nameof(Queryable.DefaultIfEmpty) } defaultIfEmpty &&
            defaultIfEmpty.Method.DeclaringType == typeof(Queryable))
        {
            return CreateDefaultIfEmpty<T>(defaultIfEmpty);
        }

        // If that line is changed, make sure to update the non-generic CreateQuery below!
        return new RealmResults<T>(_realm, Metadata, this, expression);
    }

    private static Expression StripQuotes(Expression e)
    {
        while (e.NodeType == ExpressionType.Quote)
        {
            e = ((UnaryExpression)e).Operand;
        }

        return e;
    }

    // Select(x => x.Prop) over a Realm query. The result is a sequence of plain values, evaluated again each time it
    // is enumerated; every operator applied after Select runs in memory over those values.
    private IQueryable<T> CreateProjection<T>(MethodCallExpression select)
    {
        const string Unsupported = "Select is supported with a single persisted property, a path through links, or the object itself, for example Select(d => d.Name). To project a computed value or several properties, materialize the query first with ToList() or AsEnumerable() and use LINQ to objects.";

        var lambda = (LambdaExpression)StripQuotes(select.Arguments[1]);
        var body = lambda.Body;
        while (body.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked)
        {
            body = ((UnaryExpression)body).Operand;
        }

        if (lambda.Parameters.Count != 1 || body is not MemberExpression || IsCollection(body.Type))
        {
            throw new NotSupportedException(Unsupported);
        }

        var names = MakeVisitor().GetPersistedPath(body);

        var source = select.Arguments[0];
        IEnumerable<T> Iterate()
        {
            foreach (IRealmObjectBase obj in (IEnumerable)CreateQuery(source))
            {
                yield return RealmResultsVisitor.ReadPath(obj, names).As<T>();
            }
        }

        return Iterate().AsQueryable();
    }

    // DefaultIfEmpty() / DefaultIfEmpty(value): the rows of the query, or a single default when there are none. The
    // default can be null, which a Realm collection cannot contain, so the result is an in-memory sequence that is
    // evaluated again each time it is enumerated.
    private IQueryable<T> CreateDefaultIfEmpty<T>(MethodCallExpression call)
    {
        T? defaultValue = default;
        if (call.Arguments.Count == 2)
        {
            if (!RealmResultsVisitor.TryExtractConstantValue(call.Arguments[1], out var value))
            {
                throw new NotSupportedException($"The method '{call.Method}' has to be invoked with a constant or closure variable.");
            }

            defaultValue = (T?)value;
        }

        var source = call.Arguments[0];
        IEnumerable<T?> Iterate()
        {
            var any = false;
            foreach (var item in CreateQuery<T>(source))
            {
                any = true;
                yield return item;
            }

            if (!any)
            {
                yield return defaultValue;
            }
        }

        return Iterate().AsQueryable()!;
    }

    private static bool IsCollection(Type type) => type != typeof(string) && type != typeof(byte[]) && typeof(IEnumerable).IsAssignableFrom(type);

    // Queryable operators call the generic CreateQuery<T>; this overload is only reached by callers that build queries
    // from a non-generic IQueryable. Realm query results are always over model types, which are reference types, so
    // RealmResults<T> uses the shared canonical code that CreateQuery<T> already compiles.
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "RealmResults<T> elements are model types (reference types), which use shared generic code.")]
    public IQueryable CreateQuery(Expression expression)
    {
        var elementType = GetElementType(expression.Type);
        try
        {
            var resultsType = typeof(RealmResults<>).MakeGenericType(elementType);
            var ctor = resultsType.GetTypeInfo().DeclaredConstructors.Single(c => c.GetParameters().Length == 4);
            return (IQueryable)ctor.Invoke(new object[] { _realm, Metadata, this, expression });
        }
        catch (TargetInvocationException tie)
        {
            throw tie.InnerException ?? tie;
        }
    }

    private static Type GetElementType(Type queryableType)
    {
        if (queryableType.IsGenericType && typeof(IQueryable).IsAssignableFrom(queryableType) && queryableType.GetGenericArguments() is [var elementType])
        {
            return elementType;
        }

        throw new NotSupportedException($"Cannot create a Realm query from an expression of type {queryableType}.");
    }

    public T Execute<T>(Expression expression) => (T)Execute(expression)!;

    public object? Execute(Expression expression)
    {
        expression = PrepareExpression(expression);
        var v = MakeVisitor();
        var visitResult = v.Visit(expression);
        var constExp = visitResult as ConstantExpression;
        return constExp?.Value;
    }
}
