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
        // If that line is changed, make sure to update the non-generic CreateQuery below!
        return new RealmResults<T>(_realm, Metadata, this, expression);
    }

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
