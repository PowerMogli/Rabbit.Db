// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SqlDialectFactory.cs" company="">
//   
// </copyright>
// <summary>
//   The sql dialect factory.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

#region using directives

using System;

using RabbitDB.Schema;
using RabbitDB.Storage;

#endregion

namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The sql dialect factory.
    /// </summary>
    internal static class SqlDialectFactory
    {
        #region Internal Methods

        /// <summary>
        ///     The create.
        /// </summary>
        /// <param name="dbEngine">
        ///     The db engine.
        /// </param>
        /// <param name="connectionString">
        ///     The connection string.
        /// </param>
        /// <returns>
        ///     The <see cref="SqlDialect" />.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// </exception>
        internal static SqlDialect Create(DbEngine dbEngine, string connectionString)
        {
            SqlDialect sqlDialect = null;

            switch (dbEngine)
            {
                case DbEngine.SqlServer:
                    sqlDialect = new MsSqlDialect(new SqlDbProvider(connectionString));
                    break;
                case DbEngine.SqlServerCe:
                    break;
                case DbEngine.MySql:
                    break;
                case DbEngine.PostgreSql:
                    sqlDialect = new PostgreSqlDialect(new PostgresDbProvider(connectionString));
                    break;
                case DbEngine.Oracle:
                    break;
                case DbEngine.SqLite:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(dbEngine));
            }

            return sqlDialect;
        }

        /// <summary>
        ///     Creates a schema reader for the database, or null for an engine without one.
        ///     It gets a dialect and connection of its own: it closes its connection after reading,
        ///     which must not close the connection (or end the command) of the session that triggered the read.
        /// </summary>
        internal static DbSchemaReader CreateSchemaReader(DbEngine dbEngine, string connectionString)
        {
            switch (dbEngine)
            {
                case DbEngine.SqlServer:
                    return new SqlDbSchemaReader(new MsSqlDialect(new SqlDbProvider(connectionString)));
                case DbEngine.PostgreSql:
                    return new PostgreSqlDbSchemaReader(new PostgreSqlDialect(new PostgresDbProvider(connectionString)));
                default:
                    return null;
            }
        }

        #endregion
    }
}