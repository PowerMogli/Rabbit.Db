namespace RabbitDB.Storage
{
    /// <summary>
    ///     The MySQL db provider (MySqlConnector).
    /// </summary>
    internal class MySqlDbProvider : TransactionalDbProvider
    {
        internal MySqlDbProvider(string connectionString)
            : base(connectionString)
        {
        }

        /// <summary>
        ///     Gets the invariant name to register the driver's factory under in DbProviderFactories.
        /// </summary>
        public override string ProviderName => "MySqlConnector";
    }
}
