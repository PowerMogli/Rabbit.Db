// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IDbProvider.cs" company="">
//   
// </copyright>
// <summary>
//   The DbProvider interface.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using System;
using System.Data;

using RabbitDB.Contracts.Query;
using RabbitDB.Contracts.SqlDialect;

namespace RabbitDB.Contracts.Storage
{
    /// <summary>
    /// The DbProvider interface.
    /// </summary>
    internal interface IDbProvider : IDisposable
    {
        #region Public Properties

        /// <summary>
        /// Gets the provider name.
        /// </summary>
        string ProviderName { get; }

        #endregion

        #region Public Methods and Operators

        /// <summary>
        /// The create command.
        /// </summary>
        /// <returns>
        /// The <see cref="IDbCommand"/>.
        /// </returns>
        /// <summary>
        ///     Ends the provider for good: rolls back an open transaction and closes the connection.
        ///     Dispose only releases what a single command used and keeps a running transaction.
        /// </summary>
        void Close();

        IDbCommand CreateCommand();

        /// <summary>
        /// The create connection.
        /// </summary>
        void CreateConnection();

        /// <summary>
        /// The prepare command.
        /// </summary>
        /// <param name="query">
        /// The query.
        /// </param>
        /// <param name="sqlDialect">
        /// The sql dialect.
        /// </param>
        /// <returns>
        /// The <see cref="IDbCommand"/>.
        /// </returns>
        IDbCommand PrepareCommand(IQuery query, ISqlDialect sqlDialect);

        /// <summary>
        ///     The DbType to set on the driver's parameter for one RabbitDB chose (a driver may not support every DbType).
        /// </summary>
        DbType ToProviderDbType(DbType dbType);

        #endregion
    }
}