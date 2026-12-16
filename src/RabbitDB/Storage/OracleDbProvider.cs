using System.Data;

namespace RabbitDB.Storage
{
    /// <summary>
    ///     The Oracle db provider (Oracle.ManagedDataAccess.Core).
    /// </summary>
    internal class OracleDbProvider : TransactionalDbProvider
    {
        internal OracleDbProvider(string connectionString)
            : base(connectionString)
        {
        }

        /// <summary>
        ///     Gets the invariant name to register the driver's factory under in DbProviderFactories.
        /// </summary>
        public override string ProviderName => "Oracle.ManagedDataAccess.Client";

        /// <summary>
        ///     ODP.NET has no DateTime2; its DateTime is TIMESTAMP, which keeps the fraction.
        /// </summary>
        public override DbType ToProviderDbType(DbType dbType)
        {
            return dbType == DbType.DateTime2 ? DbType.DateTime : dbType;
        }

        /// <summary>
        ///     ODP.NET binds parameters by position unless told otherwise; RabbitDB names them.
        ///     Set by reflection, so the core keeps no reference to the driver.
        /// </summary>
        public override IDbCommand CreateCommand()
        {
            IDbCommand command = base.CreateCommand();
            command.GetType().GetProperty("BindByName")?.SetValue(command, true);
            return command;
        }
    }
}
