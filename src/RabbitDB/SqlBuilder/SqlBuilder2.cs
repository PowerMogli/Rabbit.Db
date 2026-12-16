// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SqlBuilder2.cs" company="">
//
// </copyright>
// <summary>
//   The sql builder.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace RabbitDB.SqlBuilder
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;

    using RabbitDB.Contracts.SqlDialect;
    using RabbitDB.Mapping;

    /// <summary>
    /// The statements of an entity type. Their text depends on the kind of dialect (quoting, reading an identity),
    /// not on its connection, so they are kept per dialect type.
    /// </summary>
    /// <typeparam name="TEntity">
    /// </typeparam>
    internal static class SqlBuilder<TEntity>
    {
        #region Fields

        private static readonly ConcurrentDictionary<Type, string> DeleteStatements = new ConcurrentDictionary<Type, string>();

        private static readonly ConcurrentDictionary<Type, string> InsertStatements = new ConcurrentDictionary<Type, string>();

        private static readonly ConcurrentDictionary<Type, string> SelectStatements = new ConcurrentDictionary<Type, string>();

        #endregion

        #region Methods

        /// <summary>
        /// The delete statement.
        /// </summary>
        internal static string DeleteStatement(ISqlDialect sqlDialect)
        {
            return DeleteStatements.GetOrAdd(sqlDialect.GetType(), _ => new DeleteSqlBuilder(sqlDialect, TableInfo<TEntity>.GetTableInfo).CreateStatement());
        }

        /// <summary>
        /// The insert statement.
        /// </summary>
        internal static string InsertStatement(ISqlDialect sqlDialect)
        {
            return InsertStatements.GetOrAdd(sqlDialect.GetType(), _ => new InsertSqlBuilder(sqlDialect, TableInfo<TEntity>.GetTableInfo).CreateStatement());
        }

        /// <summary>
        /// The select statement.
        /// </summary>
        internal static string SelectStatement(ISqlDialect sqlDialect)
        {
            return SelectStatements.GetOrAdd(sqlDialect.GetType(), _ => new SelectSqlBuilder(sqlDialect, TableInfo<TEntity>.GetTableInfo).CreateStatement());
        }

        /// <summary>
        /// The get update statement.
        /// </summary>
        /// <param name="sqlDialect">
        /// The sql dialect.
        /// </param>
        /// <param name="arguments">
        /// The arguments.
        /// </param>
        /// <returns>
        /// The <see cref="string"/>.
        /// </returns>
        internal static string CreateUpdateStatement(ISqlDialect sqlDialect, KeyValuePair<string, object>[] arguments)
        {
            return new UpdateSqlBuilder(sqlDialect, TableInfo<TEntity>.GetTableInfo, arguments).CreateStatement();
        }

        #endregion
    }
}
