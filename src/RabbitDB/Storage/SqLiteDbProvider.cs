namespace RabbitDB.Storage
{
    /// <summary>
    ///     The SQLite db provider (Microsoft.Data.Sqlite).
    /// </summary>
    internal class SqLiteDbProvider : TransactionalDbProvider
    {
        internal SqLiteDbProvider(string connectionString)
            : base(connectionString)
        {
        }

        /// <summary>
        ///     Gets the invariant name to register the driver's factory under in DbProviderFactories.
        /// </summary>
        public override string ProviderName => "Microsoft.Data.Sqlite";
    }
}
