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

using System.Linq;
using System.Linq.Expressions;

namespace Realms;

/// <summary>
/// Removes boolean constants from predicates after <see cref="PartialEvaluator"/> has turned captured values
/// into constants, so that <c>Where(p => showAll || p.IsActive)</c> becomes either <c>true</c> or <c>p.IsActive</c>.
/// </summary>
/// <remarks>
/// Realm Core has no query node for a constant, and an empty group adds no condition, so a constant left inside
/// <c>&amp;&amp;</c>, <c>||</c> or <c>!</c> would otherwise be dropped and change the meaning of the query.
/// After simplification a boolean constant can only be a whole predicate, which
/// <see cref="RealmResultsVisitor"/> handles. Query predicates have no side effects, so dropping an operand
/// is safe regardless of its position.
/// </remarks>
internal sealed class PredicateSimplifier : ExpressionVisitor
{
    private static readonly PredicateSimplifier Instance = new();

    public static Expression Simplify(Expression expression) => Instance.Visit(expression)!;

    protected override Expression VisitBinary(BinaryExpression node)
    {
        var visited = base.VisitBinary(node);
        if (visited is not BinaryExpression binary)
        {
            return visited;
        }

        var left = AsBoolConstant(binary.Left);
        var right = AsBoolConstant(binary.Right);

        switch (binary.NodeType)
        {
            // 4 < p.Age is p.Age > 4: the translators expect the property on the left.
            case ExpressionType.Equal or ExpressionType.NotEqual or ExpressionType.LessThan or ExpressionType.LessThanOrEqual
                or ExpressionType.GreaterThan or ExpressionType.GreaterThanOrEqual
                when binary.Left is ConstantExpression && binary.Right is not ConstantExpression:
                return Expression.MakeBinary(Mirror(binary.NodeType), binary.Right, binary.Left, binary.IsLiftedToNull, binary.Method, binary.Conversion);
            case ExpressionType.AndAlso:
                if (left == false || right == false)
                {
                    return Constant(false);
                }

                if (left == true)
                {
                    return binary.Right;
                }

                if (right == true)
                {
                    return binary.Left;
                }

                break;
            case ExpressionType.OrElse:
                if (left == true || right == true)
                {
                    return Constant(true);
                }

                if (left == false)
                {
                    return binary.Right;
                }

                if (right == false)
                {
                    return binary.Left;
                }

                break;
        }

        return binary;
    }

    protected override Expression VisitUnary(UnaryExpression node)
    {
        var visited = base.VisitUnary(node);
        if (visited.NodeType == ExpressionType.Not && AsBoolConstant(((UnaryExpression)visited).Operand) is bool value)
        {
            return Constant(!value);
        }

        // !(!x) is x. All(predicate) negates the predicate, so this is common there.
        if (visited is UnaryExpression { NodeType: ExpressionType.Not, Operand: UnaryExpression { NodeType: ExpressionType.Not } inner })
        {
            return inner.Operand;
        }

        return visited;
    }

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        var visited = base.VisitMethodCall(node);

        // values.Contains(p.X) with an empty collection matches nothing. Folding it here lets the surrounding
        // && / || / ! simplify; Core has no node for false.
        if (visited is MethodCallExpression call &&
            RealmResultsVisitor.TryGetInClause(call, out var values, out _) &&
            !values.Cast<object?>().Any())
        {
            return Constant(false);
        }

        return visited;
    }

    protected override Expression VisitConditional(ConditionalExpression node)
    {
        var visited = base.VisitConditional(node);
        if (visited is ConditionalExpression conditional && AsBoolConstant(conditional.Test) is bool test)
        {
            return test ? conditional.IfTrue : conditional.IfFalse;
        }

        return visited;
    }

    private static ExpressionType Mirror(ExpressionType comparison) => comparison switch
    {
        ExpressionType.LessThan => ExpressionType.GreaterThan,
        ExpressionType.LessThanOrEqual => ExpressionType.GreaterThanOrEqual,
        ExpressionType.GreaterThan => ExpressionType.LessThan,
        ExpressionType.GreaterThanOrEqual => ExpressionType.LessThanOrEqual,
        _ => comparison,
    };

    private static bool? AsBoolConstant(Expression expression) =>
        expression is ConstantExpression { Value: bool value } constant && constant.Type == typeof(bool) ? value : null;

    private static ConstantExpression Constant(bool value) => Expression.Constant(value, typeof(bool));
}
