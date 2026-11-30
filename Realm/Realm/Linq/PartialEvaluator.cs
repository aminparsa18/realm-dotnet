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
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Realms
{
    /// <summary>
    /// Replaces every subtree that does not depend on a lambda parameter (captured closure variables,
    /// constant folding, method calls on captured values) with a <see cref="ConstantExpression"/>, so that
    /// <see cref="RealmResultsVisitor"/> only ever sees constants for values that come from the caller.
    /// </summary>
    /// <remarks>
    /// Replaces Remotion.Linq's <c>PartialEvaluatingExpressionVisitor.EvaluateIndependentSubtrees</c> with the
    /// same rules, which are:
    /// <list type="bullet">
    /// <item>A subtree is evaluatable unless it contains a <see cref="ParameterExpression"/> or a non-reducible extension node.</item>
    /// <item>A member access or method call whose instance/argument is an <see cref="IQueryable"/> is not evaluatable (it is query syntax).</item>
    /// <item>Lambdas are never replaced themselves, only their bodies are visited.</item>
    /// <item>Constants are never re-evaluated, except that an <see cref="IQueryable"/> constant whose
    /// <see cref="IQueryable.Expression"/> is not the constant itself is replaced by that expression (and processed again).
    /// The root results constant (<c>Expression == Constant(this)</c>) is therefore left untouched.</item>
    /// </list>
    /// </remarks>
    internal static class PartialEvaluator
    {
        public static Expression EvaluateIndependentSubtrees(Expression expression)
        {
            var finder = new EvaluatableFinder();
            finder.Visit(expression);
            return new Rewriter(finder.Evaluatable).Visit(expression)!;
        }

        private sealed class EvaluatableFinder : ExpressionVisitor
        {
            private bool _currentSubtreeEvaluatable;

            public HashSet<Expression> Evaluatable { get; } = new(ReferenceEqualityComparer.Instance);

            public override Expression? Visit(Expression? node)
            {
                if (node is null)
                {
                    return null;
                }

                var parentEvaluatable = _currentSubtreeEvaluatable;
                _currentSubtreeEvaluatable = !(node.NodeType == ExpressionType.Extension && !node.CanReduce);

                var result = base.Visit(node);

                if (_currentSubtreeEvaluatable)
                {
                    Evaluatable.Add(node);
                }

                // One non-evaluatable child makes every ancestor non-evaluatable.
                _currentSubtreeEvaluatable &= parentEvaluatable;
                return result;
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                _currentSubtreeEvaluatable = false;
                return node;
            }

            protected override Expression VisitMember(MemberExpression node)
            {
                if (IsQueryable(node.Expression))
                {
                    _currentSubtreeEvaluatable = false;
                }

                return base.VisitMember(node);
            }

            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                if (IsQueryable(node.Object) || node.Arguments.Any(IsQueryable))
                {
                    _currentSubtreeEvaluatable = false;
                }

                return base.VisitMethodCall(node);
            }

            // Same traversal as Remotion: bindings first, and the NewExpression is only analysed if the
            // bindings are still evaluatable.
            protected override Expression VisitMemberInit(MemberInitExpression node)
            {
                Visit(node.Bindings, VisitMemberBinding);
                if (_currentSubtreeEvaluatable)
                {
                    Visit(node.NewExpression);
                }

                return node;
            }

            protected override Expression VisitListInit(ListInitExpression node)
            {
                Visit(node.Initializers, VisitElementInit);
                if (_currentSubtreeEvaluatable)
                {
                    Visit(node.NewExpression);
                }

                return node;
            }

            private static bool IsQueryable(Expression? expression) =>
                expression is not null && typeof(IQueryable).IsAssignableFrom(expression.Type);
        }

        private sealed class Rewriter : ExpressionVisitor
        {
            private readonly HashSet<Expression> _evaluatable;

            public Rewriter(HashSet<Expression> evaluatable)
            {
                _evaluatable = evaluatable;
            }

            public override Expression? Visit(Expression? node)
            {
                if (node is null)
                {
                    return null;
                }

                if (node.NodeType == ExpressionType.Lambda || !_evaluatable.Contains(node))
                {
                    return base.Visit(node);
                }

                Expression evaluated;
                try
                {
                    evaluated = Evaluate(node);
                }
                catch (Exception)
                {
                    // Leave the subtree as is (children may still be evaluated) and let the query visitor decide.
                    return base.Visit(node);
                }

                // A different result (a folded constant, or the expression behind an IQueryable constant)
                // is analysed again, exactly like Remotion does.
                return evaluated != node ? EvaluateIndependentSubtrees(evaluated) : evaluated;
            }
        }

        private static Expression Evaluate(Expression subtree)
        {
            if (subtree is ConstantExpression constant)
            {
                return constant.Value is IQueryable queryable && queryable.Expression != constant
                    ? queryable.Expression
                    : constant;
            }

            return Expression.Constant(GetValue(subtree), subtree.Type);
        }

        // Reading fields and properties through reflection covers the common case (a captured variable or a
        // chain of members on it) without building and compiling a delegate, which is slow and, on platforms
        // without a JIT, falls back to the expression interpreter. Everything else is compiled.
        private static object? GetValue(Expression expression)
        {
            switch (expression)
            {
                case ConstantExpression constant:
                    return constant.Value;

                case MemberExpression { Member: FieldInfo field } member:
                    return field.GetValue(GetInstance(member));

                case MemberExpression { Member: PropertyInfo property } member when property.CanRead:
                    return property.GetValue(GetInstance(member));

                default:
                    return Expression.Lambda<Func<object?>>(Expression.Convert(expression, typeof(object))).Compile()();
            }
        }

        private static object? GetInstance(MemberExpression member)
        {
            if (member.Expression is null)
            {
                return null;
            }

            // Matches what compiled code does when dereferencing null: NullReferenceException.
            return GetValue(member.Expression) ?? throw new NullReferenceException();
        }
    }
}
