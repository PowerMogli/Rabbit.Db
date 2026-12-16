using RabbitDB.Contracts.SqlDialect;

namespace RabbitDB.Expressions
{
    /// <summary>
    ///     The MySQL expression builder helper.
    /// </summary>
    internal class MySqlExpressionBuilderHelper : ExpressionBuildHelper
    {
        internal MySqlExpressionBuilderHelper(ISqlCharacters sqlCharacters)
            : base(sqlCharacters)
        {
        }

        // LENGTH counts bytes in MySQL; string.Length counts characters.
        public override string Length(string column)
        {
            return $"char_length({EscapeName(column)})";
        }
    }
}
