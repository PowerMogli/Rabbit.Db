namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The MySQL characters: names in backticks (double quotes are strings unless ANSI_QUOTES is on).
    /// </summary>
    internal class MySqlCharacters : SqlCharacters
    {
        internal override string LeftDelimiter => "`";

        internal override string RightDelimiter => "`";
    }
}
