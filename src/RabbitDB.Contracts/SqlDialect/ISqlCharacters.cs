namespace RabbitDB.Contracts.SqlDialect
{
    internal interface ISqlCharacters
    {
        #region  Properties

        string ParameterPrefix { get; }

        /// <summary>
        ///     Gets the prefix of a parameter's placeholder in SQL text (@name; Oracle :name).
        /// </summary>
        string PlaceholderPrefix { get; }

        #endregion

        #region Public Methods

        string EscapeName(string value);

        #endregion
    }
}