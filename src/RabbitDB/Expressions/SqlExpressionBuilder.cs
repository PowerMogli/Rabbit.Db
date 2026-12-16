// --------------------------------------------------------------------------------------------------------------------
// <copyright company="" file="SqlExpressionBuilder.cs">
//   
// </copyright>
// <summary>
//   The sql expression builder.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

#region using directives

using System;
using System.Linq.Expressions;
using System.Text;

using RabbitDB.Contracts.SqlDialect;
using RabbitDB.Mapping;
using RabbitDB.SqlBuilder;

#endregion

namespace RabbitDB.Expressions
{
    /// <summary>
    ///     The sql expression builder.
    /// </summary>
    /// <typeparam name="T">
    /// </typeparam>
    internal class SqlExpressionBuilder<T>
    {
        #region Fields

        /// <summary>
        ///     The _expression writer.
        /// </summary>
        private readonly ExpressionWriter<T> _expressionWriter;

        /// <summary>
        ///     The _sql dialect.
        /// </summary>
        private readonly ISqlDialect _sqlDialect;

        /// <summary>
        ///     The _table info.
        /// </summary>
        private readonly TableInfo _tableInfo;

        /// <summary>
        ///     The _has column.
        /// </summary>
        private bool _hasColumn;

        /// <summary>
        ///     The _parameter collection.
        /// </summary>
        private ExpressionParameterCollection _parameterCollection;

        /// <summary>
        ///     The _sql query.
        /// </summary>
        private StringBuilder _sqlQuery = new StringBuilder();

        /// <summary>
        ///     The _where.
        /// </summary>
        private bool _where;

        #endregion

        #region Construction

        /// <summary>
        ///     Initializes a new instance of the <see cref="SqlExpressionBuilder{T}" /> class.
        /// </summary>
        /// <param name="sqlDialect">
        ///     The sql dialect.
        /// </param>
        internal SqlExpressionBuilder(ISqlDialect sqlDialect)
        {
            _sqlDialect = sqlDialect;

            _tableInfo = TableInfo<T>.GetTableInfo;

            _expressionWriter = new ExpressionWriter<T>(sqlDialect.BuilderHelper, Parameters);
        }

        #endregion

        #region  Properties

        /// <summary>
        ///     Gets the parameters.
        /// </summary>
        internal ExpressionParameterCollection Parameters => _parameterCollection ?? (_parameterCollection = new ExpressionParameterCollection());

        #endregion

        #region Public Methods

        /// <summary>
        ///     The to string.
        /// </summary>
        /// <returns>
        ///     The <see cref="string" />.
        /// </returns>
        public override string ToString()
        {
            return _sqlQuery.ToString();
        }

        #endregion

        #region Internal Methods

        /// <summary>
        ///     The append.
        /// </summary>
        /// <param name="text">
        ///     The text.
        /// </param>
        internal void Append(string text)
        {
            _sqlQuery.Append(text);
        }

        /// <summary>
        ///     The create select.
        /// </summary>
        /// <param name="criteria">
        ///     The criteria.
        /// </param>
        internal void CreateSelect(Expression<Func<T, bool>> criteria)
        {
            WriteSelectAllColumns();
            Where(criteria);
        }

        /// <summary>
        ///     The end enumeration.
        /// </summary>
        /// <returns>
        ///     The
        ///     <see>
        ///         <cref>SqlExpressionBuilder</cref>
        ///     </see>
        ///     .
        /// </returns>
        internal void CreateSelectColumn<R>(Expression<Func<T, R>> selector, Expression<Func<T, bool>> criteria)
        {
            _sqlQuery.Append("SELECT ");
            WriteSelectColumn(selector);
            _sqlQuery.Append($" FROM {_sqlDialect.SqlCharacters.EscapeName(_tableInfo.SchemedTableName)}{_tableInfo.WithNolock}");
            Where(criteria);
        }

        internal SqlExpressionBuilder<T> EndEnumeration()
        {
            string query = _sqlQuery.ToString();

            int commaIndex = query.LastIndexOf(',');

            if (commaIndex < 0)
            {
                return this;
            }

            _sqlQuery = new StringBuilder(query.Substring(0, commaIndex));

            return this;
        }

        /// <summary>
        ///     The where.
        /// </summary>
        /// <param name="criteria">
        ///     The criteria.
        /// </param>
        /// <returns>
        ///     The
        ///     <see>
        ///         <cref>SqlExpressionBuilder</cref>
        ///     </see>
        ///     .
        /// </returns>
        internal SqlExpressionBuilder<T> Where(Expression<Func<T, bool>> criteria)
        {
            if (!_where)
            {
                _sqlQuery.Append(" WHERE ");
                _where = true;
            }
            else
            {
                _sqlQuery.Append(" AND ");
            }

            Write(criteria);

            return this;
        }

        /// <summary>
        ///     The write.
        /// </summary>
        /// <param name="criteria">
        ///     The criteria.
        /// </param>
        internal void Write(Expression<Func<T, bool>> criteria)
        {
            _sqlQuery.Append(_expressionWriter.Write(criteria));
        }

        /// <summary>
        ///     The write.
        /// </summary>
        /// <param name="statement">
        ///     The statement.
        /// </param>
        internal void Write(Expression<Func<T, object>> statement)
        {
            _sqlQuery.Append(_expressionWriter.Write(statement));
        }

        /// <summary>
        ///     The write select column.
        /// </summary>
        /// <param name="selector">
        ///     The selector.
        /// </param>
        /// <param name="alias">
        ///     The alias.
        /// </param>
        /// <typeparam name="R">
        /// </typeparam>
        /// <returns>
        ///     The
        ///     <see>
        ///         <cref>SqlExpressionBuilder</cref>
        ///     </see>
        ///     .
        /// </returns>
        internal SqlExpressionBuilder<T> WriteSelectColumn<R>(Expression<Func<T, R>> selector, string alias = null)
        {
            string name = selector.Body.GetPropertyName();
            if (_hasColumn)
            {
                _sqlQuery.Append(", ");
            }

            _sqlQuery.Append(_sqlDialect.SqlCharacters.EscapeName(_tableInfo.ResolveColumnName(name)));
            _hasColumn = true;

            if (alias != null)
            {
                _sqlQuery.Append($" AS {alias}");
            }

            return this;
        }

        #endregion

        #region Private Methods

        /// <summary>
        ///     The write select all columns.
        /// </summary>
        private void WriteSelectAllColumns()
        {
            SelectSqlBuilder sqlBuilder = new SelectSqlBuilder(_sqlDialect, _tableInfo);

            _sqlQuery.Append(sqlBuilder.GetBaseSelect());
        }

        #endregion
    }
}