using RabbitDB.Contracts.SqlDialect;

namespace RabbitDB.Expressions
{
    /// <summary>
    ///     The SQLite expression builder helper; substring() is the base one (SQLite 3.34 or later).
    /// </summary>
    internal class SqLiteExpressionBuilderHelper : ExpressionBuildHelper
    {
        internal SqLiteExpressionBuilderHelper(ISqlCharacters sqlCharacters)
            : base(sqlCharacters)
        {
        }

        public override string Length(string column)
        {
            return $"length({EscapeName(column)})";
        }
    }
}
