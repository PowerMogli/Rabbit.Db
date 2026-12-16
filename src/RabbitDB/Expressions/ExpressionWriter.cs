// --------------------------------------------------------------------------------------------------------------------
// <copyright company="" file="ExpressionWriter.cs">
//   
// </copyright>
// <summary>
//   The expression writer.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

#region using directives

using System;
using System.Collections;
using System.Linq;
using System.Linq.Expressions;
using System.Text;

using RabbitDB.Contracts.Expressions;
using RabbitDB.Mapping;

#endregion

namespace RabbitDB.Expressions
{
    /// <summary>
    ///     The expression writer.
    /// </summary>
    /// <typeparam name="T">
    /// </typeparam>
    internal class ExpressionWriter<T> : ExpressionVisitor
    {
        #region Fields

        /// <summary>
        ///     The _expression build helper.
        /// </summary>
        private readonly IDbProviderExpressionBuildHelper _expressionBuildHelper;

        /// <summary>
        ///     The _parameter collection.
        /// </summary>
        private readonly ExpressionParameterCollection _parameterCollection;

        /// <summary>
        ///     The sql builder.
        /// </summary>
        private readonly StringBuilder _sqlBuilder = new StringBuilder();

        /// <summary>
        ///     The _table info.
        /// </summary>
        private readonly TableInfo _tableInfo;

        #endregion

        #region Construction

        /// <summary>
        ///     Initializes a new instance of the <see cref="ExpressionWriter{T}" /> class.
        /// </summary>
        /// <param name="expressionBuildHelper">
        ///     The expression build helper.
        /// </param>
        /// <param name="parameterCollection">
        ///     The parameter collection.
        /// </param>
        internal ExpressionWriter(
            IDbProviderExpressionBuildHelper expressionBuildHelper,
            ExpressionParameterCollection parameterCollection)
        {
            _expressionBuildHelper = expressionBuildHelper;
            _tableInfo = TableInfo<T>.GetTableInfo;
            _parameterCollection = parameterCollection ?? new ExpressionParameterCollection();
        }

        #endregion

        #region  Properties

        /// <summary>
        ///     Gets the parameters.
        /// </summary>
        internal object[] Parameters => _parameterCollection.ToArray();

        #endregion

        #region Public Methods

        /// <summary>
        ///     The write.
        /// </summary>
        /// <param name="criteria">
        ///     The criteria.
        /// </param>
        /// <returns>
        ///     The <see cref="string" />.
        /// </returns>
        public string Write(Expression<Func<T, object>> criteria)
        {
            Visit(criteria);
            return _sqlBuilder.ToString();
        }

        #endregion

        #region Internal Methods

        /// <summary>
        ///     The write.
        /// </summary>
        /// <param name="expression">
        ///     The expression.
        /// </param>
        /// <returns>
        ///     The <see cref="string" />.
        /// </returns>
        internal string Write(Expression<Func<T, bool>> expression)
        {
            VisitCondition(expression.Body);
            return _sqlBuilder.ToString();
        }

        #endregion

        #region Protected Methods

        /// <summary>
        ///     The visit binary.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// </exception>
        protected override Expression VisitBinary(BinaryExpression node)
        {
            bool joinsConditions = node.NodeType == ExpressionType.AndAlso
                                   || node.NodeType == ExpressionType.OrElse
                                   || ((node.NodeType == ExpressionType.And || node.NodeType == ExpressionType.Or) && node.Type == typeof(bool));

            _sqlBuilder.Append("(");
            if (joinsConditions)
            {
                VisitCondition(node.Left);
            }
            else
            {
                Visit(node.Left);
            }

            switch (node.NodeType)
            {
                case ExpressionType.And:
                case ExpressionType.AndAlso:
                    _sqlBuilder.Append(" AND ");
                    break;
                case ExpressionType.Or:
                case ExpressionType.OrElse:
                    _sqlBuilder.Append(" OR ");
                    break;
                case ExpressionType.Equal:

                    // wenn das rechts daneben null ist, dann "is"
                    if (node.Right.IsNullOrEmpty())
                    {
                        _sqlBuilder.Append(" IS ");
                        break;
                    }

                    _sqlBuilder.Append(" = ");
                    break;
                case ExpressionType.NotEqual:

                    // wenn das rechts daneben null ist, dann "is not"
                    if (node.Right.IsNullOrEmpty())
                    {
                        _sqlBuilder.Append(" IS NOT ");
                        break;
                    }

                    _sqlBuilder.Append(" <> ");
                    break;
                case ExpressionType.LessThan:
                    _sqlBuilder.Append(" < ");
                    break;
                case ExpressionType.LessThanOrEqual:
                    _sqlBuilder.Append(" <= ");
                    break;
                case ExpressionType.GreaterThan:
                    _sqlBuilder.Append(" > ");
                    break;
                case ExpressionType.GreaterThanOrEqual:
                    _sqlBuilder.Append(" >= ");
                    break;
                case ExpressionType.Add:
                    _sqlBuilder.Append(" + ");
                    break;
                case ExpressionType.Subtract:
                    _sqlBuilder.Append(" - ");
                    break;
                case ExpressionType.Multiply:
                    _sqlBuilder.Append(" * ");
                    break;
                case ExpressionType.Divide:
                    _sqlBuilder.Append(" / ");
                    break;
                default:
                    throw new NotSupportedException($"The binary operator '{node.NodeType}' is not supported");
            }

            if (joinsConditions)
            {
                VisitCondition(node.Right);
            }
            else
            {
                Visit(node.Right);
            }

            _sqlBuilder.Append(")");

            return node;
        }

        /// <summary>
        ///     The visit constant.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// </exception>
        protected override Expression VisitConstant(ConstantExpression node)
        {
            if (node.Value is IQueryable)
            {
                return node;
            }

            if (node.Value == null)
            {
                _sqlBuilder.Append("NULL");
                return node;
            }

            // Every value goes as a parameter: no quoting rules, and bool stays bool (PostgreSQL has no boolean = integer).
            _sqlBuilder.Append("@" + _parameterCollection.NextIndex);
            _parameterCollection.Add(node.Value);

            return node;
        }

        /// <summary>
        ///     A value built in the filter, such as new DateTime(...), goes as one parameter.
        /// </summary>
        protected override Expression VisitNew(NewExpression node)
        {
            _sqlBuilder.Append("@" + _parameterCollection.NextIndex);
            _parameterCollection.Add(node.GetValue());

            return node;
        }

        /// <summary>
        ///     The visit member.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.InvolvesParameter())
            {
                HandleParameter(node);
            }
            else
            {
                _sqlBuilder.Append("@" + _parameterCollection.NextIndex);
                _parameterCollection.Add(node.GetValue());
            }

            return node;
        }

        /// <summary>
        ///     The visit method call.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.InvolvesParameter())
            {
                HandleParameter(node);
            }
            else
            {
                _sqlBuilder.Append("@" + _parameterCollection.NextIndex);
                _parameterCollection.Add(node.GetValue());
            }

            return node;
        }

        /// <summary>
        ///     The visit unary.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        /// <exception cref="NotSupportedException">
        /// </exception>
        protected override Expression VisitUnary(UnaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.Not:
                    if (node.Operand.BelongsToParameter()
                        && node.Operand.NodeType == ExpressionType.MemberAccess)
                    {
                        MemberExpression operand = node.Operand as MemberExpression;
                        if (operand != null && operand.Type != typeof(bool))
                        {
                            break;
                        }

                        Expression nex = EqualityFromUnary(node);

                        Visit(nex);

                        break;
                    }

                    _sqlBuilder.Append("NOT ");
                    Visit(node.Operand);
                    break;
                case ExpressionType.Convert:
                    Visit(node.Operand);
                    break;
                default:
                    throw new NotSupportedException($"The unary operator '{node.NodeType}' is not supported");
            }

            return node;
        }

        #endregion

        #region Private Methods

        /// <summary>
        ///     The equality from unary.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        private static Expression EqualityFromUnary(UnaryExpression node)
        {
            return Expression.Equal(node.Operand, Expression.Constant(node.NodeType != ExpressionType.Not));
        }

        /// <summary>
        ///     Visits an expression that stands as a condition: a bool member alone becomes "column = true",
        ///     as SQL Server's bit column is no condition by itself.
        /// </summary>
        private void VisitCondition(Expression node)
        {
            Visit(node is MemberExpression member && member.Type == typeof(bool) && member.BelongsToParameter()
                      ? Expression.Equal(member, Expression.Constant(true))
                      : node);
        }

        /// <summary>
        ///     The handle contains.
        /// </summary>
        /// <param name="meth">
        ///     The meth.
        /// </param>
        /// <exception cref="NotSupportedException">
        /// </exception>
        private void HandleContains(MethodCallExpression meth)
        {
            Expression listExpression = meth.Arguments.Count == 1 ? meth.Object : meth.Arguments[0];
            int pIdx = meth.Arguments.Count == 1 ? 0 : 1;

            // C# 14 binds array.Contains(x) to MemoryExtensions.Contains(span, x): read the array the span wraps.
            if (listExpression is MethodCallExpression { Method.Name: "op_Implicit" } conversion && IsSpan(conversion.Type))
            {
                listExpression = conversion.Arguments[0];
            }

            IList list = listExpression.GetValue() as IList;
            if (list == null)
            {
                throw new NotSupportedException("Contains must be invoked on a IList (array or List)");
            }

            // "IN ()" is no valid SQL: an empty list matches no row.
            if (list.Count == 0)
            {
                _sqlBuilder.Append("1 = 0");
                return;
            }

            var param = meth.Arguments[pIdx] as MemberExpression;
            string column = _expressionBuildHelper.EscapeName(_tableInfo.ResolveColumnName(param.Member.Name));

            // As in C#, a null in the list matches null; "IN (NULL)" would match nothing.
            object[] values = list.Cast<object>().Where(value => value != null).ToArray();
            bool hasNull = values.Length < list.Count;

            if (values.Length == 0)
            {
                _sqlBuilder.Append(column).Append(" IS NULL");
                return;
            }

            _sqlBuilder.Append(hasNull ? "(" : string.Empty).Append(column).Append(" IN (");

            // shortcut: one parameter per element, so SQL Server takes at most about 2100; use a table-valued parameter if longer lists are needed.
            for (int i = 0; i < values.Length; i++)
            {
                _sqlBuilder.Append(i == 0 ? "@" : ", @").Append(_parameterCollection.NextIndex);
                _parameterCollection.Add(values[i]);
            }

            _sqlBuilder.Append(hasNull ? ") OR " + column + " IS NULL)" : ")");
        }

        private static bool IsSpan(Type type)
        {
            return type.IsGenericType
                   && (type.GetGenericTypeDefinition() == typeof(ReadOnlySpan<>) || type.GetGenericTypeDefinition() == typeof(Span<>));
        }

        /// <summary>
        ///     The handle parameter.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        /// <exception cref="NotSupportedException">
        /// </exception>
        private void HandleParameter(MethodCallExpression node)
        {
            if (node.HasParameterArgument())
            {
                if (node.Method.Name != "Contains")
                {
                    throw new NotSupportedException();
                }

                HandleContains(node);
                return;
            }

            if (!node.BelongsToParameter())
            {
                return;
            }

            if (node.Object != null && node.Object.Type == typeof(string))
            {
                HandleParamStringFunctions(node);
            }
        }

        /// <summary>
        ///     The handle parameter.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        private void HandleParameter(MemberExpression node)
        {
            if (!node.BelongsToParameter())
            {
                return;
            }

            if (node.Expression.NodeType == ExpressionType.Parameter)
            {
                var propertyInfo =
                    _tableInfo.Columns.FirstOrDefault(column => column.Name == node.Member.Name);
                if (propertyInfo != null)
                {
                    _sqlBuilder.Append(
                        _expressionBuildHelper.EscapeName(propertyInfo.ColumnAttribute.ColumnName));
                }
            }
            else
            {
                HandleParameterSubProperty(node);
            }
        }

        /// <summary>
        ///     The handle parameter sub property.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        private void HandleParameterSubProperty(MemberExpression node)
        {
            if (node.Expression.Type == typeof(string))
            {
                HandleStringProperties(node);
            }
        }

        /// <summary>
        ///     The handle param string functions.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        private void HandleParamStringFunctions(MethodCallExpression node)
        {
            var memberExpression = (MemberExpression)node.Object;
            if (memberExpression == null)
            {
                return;
            }

            var memberName = _tableInfo.ResolveColumnName(memberExpression.Member.Name);
            var arg = node.Arguments.Count > 0 ? node.Arguments[0].GetValue() : null;
            string value = null;
            switch (node.Method.Name)
            {
                case "StartsWith":
                    value = Like(memberName, EscapeLike(arg) + "%");
                    break;
                case "EndsWith":
                    value = Like(memberName, "%" + EscapeLike(arg));
                    break;
                case "Contains":
                    value = Like(memberName, "%" + EscapeLike(arg) + "%");
                    break;
                case "ToUpper":
                case "ToUpperInvariant":
                    value = _expressionBuildHelper.ToUpper(memberName);
                    break;
                case "ToLower":
                case "ToLowerInvariant":
                    value = _expressionBuildHelper.ToLower(memberName);
                    break;
                case "Substring":
                    value = _expressionBuildHelper.Substring(
                        memberName,
                        (int)arg,
                        (int)node.Arguments[1].GetValue());
                    break;
            }

            _sqlBuilder.Append(value);
        }

        /// <summary>
        ///     Writes "column LIKE @n ESCAPE '!'" and adds the pattern as parameter @n.
        /// </summary>
        private string Like(string memberName, string pattern)
        {
            string like = $"{_expressionBuildHelper.EscapeName(memberName)} LIKE @{_parameterCollection.NextIndex} ESCAPE '!'";
            _parameterCollection.Add(pattern);
            return like;
        }

        /// <summary>
        ///     Escapes LIKE's wildcards (% and _, on SQL Server also [) and the escape character, so the value matches literally.
        /// </summary>
        private static string EscapeLike(object value)
        {
            return Convert.ToString(value)
                          .Replace("!", "!!")
                          .Replace("%", "!%")
                          .Replace("_", "!_")
                          .Replace("[", "![");
        }

        /// <summary>
        ///     The handle string properties.
        /// </summary>
        /// <param name="node">
        ///     The node.
        /// </param>
        private void HandleStringProperties(MemberExpression node)
        {
            var name = _tableInfo.ResolveColumnName(((MemberExpression)node.Expression).Member.Name);
            switch (node.Member.Name)
            {
                case "Length":
                    _sqlBuilder.Append(_expressionBuildHelper.Length(name));
                    break;
            }
        }

        /// <summary>
        ///     The strip quotes.
        /// </summary>
        /// <param name="expression">
        ///     The expression.
        /// </param>
        /// <returns>
        ///     The <see cref="Expression" />.
        /// </returns>
        private static Expression StripQuotes(Expression expression)
        {
            while (expression.NodeType == ExpressionType.Quote)
            {
                expression = ((UnaryExpression)expression).Operand;
            }

            return expression;
        }

        #endregion
    }
}