// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DbPersister.cs" company="">
//   
// </copyright>
// <summary>
//   The db persister.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using RabbitDB.Contracts.Query;
using RabbitDB.Contracts.SqlDialect;
using RabbitDB.Contracts.Storage;

namespace RabbitDB.Storage
{
    using RabbitDB.Mapping;
    using RabbitDB.Query;
    using RabbitDB.SqlBuilder;
    using RabbitDB.Utils;

    /// <summary>
    /// The db persister.
    /// </summary>
    internal class DbPersister : IDbPersister
    {
        #region Fields

        /// <summary>
        /// The _db command executor: the dialect, which also knows how its engine returns a new autonumber value.
        /// </summary>
        private readonly SqlDialect.SqlDialect _dbCommandExecutor;

        /// <summary>
        /// The sql dialect the statements are written in.
        /// </summary>
        private readonly ISqlDialect _sqlDialect;

        #endregion

        #region Constructors and Destructors

        /// <summary>
        /// Initializes a new instance of the <see cref="DbPersister"/> class.
        /// </summary>
        /// <param name="sqlDialect">
        /// The sql dialect, which also executes the commands.
        /// </param>
        internal DbPersister(SqlDialect.SqlDialect sqlDialect)
        {
            _dbCommandExecutor = sqlDialect;
            _sqlDialect = sqlDialect;
        }

        #endregion

        #region Public Methods and Operators

        /// <summary>
        /// The delete.
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <typeparam name="TEntity">
        /// </typeparam>
        public void Delete<TEntity>(TEntity entity)
        {
            var tableInfo = TableInfo<TEntity>.GetTableInfo;
            var deleteStatement = SqlBuilder<TEntity>.DeleteStatement(_sqlDialect);
            var arguments = QueryParameterCollection.Create<TEntity>(tableInfo.GetPrimaryKeyValues(entity));

            _dbCommandExecutor.ExecuteCommand(new SqlQuery(deleteStatement, arguments));
        }

        /// <summary>
        /// The insert.
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <typeparam name="TEntity">
        /// </typeparam>
        public void Insert<TEntity>(TEntity entity)
        {
            var tableInfo = TableInfo<TEntity>.GetTableInfo;
            var insertStatement = SqlBuilder<TEntity>.InsertStatement(_sqlDialect);
            var arguments =
                QueryParameterCollection.Create<TEntity>(
                    new EntityArgumentsReader().GetEntityArguments(entity, tableInfo, includePrimaryKeys: true));

            var insertId = _dbCommandExecutor.ExecuteInsert(new SqlQuery(insertStatement, arguments));
            tableInfo.SetAutoNumber(entity, insertId);
        }

        /// <summary>
        /// The update.
        /// </summary>
        /// <param name="query">
        /// The query.
        /// </param>
        /// <typeparam name="TEntity">
        /// </typeparam>
        public void Update<TEntity>(IQuery query)
        {
            _dbCommandExecutor.ExecuteCommand(query);
        }

        #endregion
    }
}