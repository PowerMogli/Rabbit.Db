namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The Oracle characters: placeholders are :name, the parameters themselves carry the bare name.
    /// </summary>
    internal class OracleCharacters : SqlCharacters
    {
        public override string ParameterPrefix => string.Empty;

        public override string PlaceholderPrefix => ":";
    }
}
