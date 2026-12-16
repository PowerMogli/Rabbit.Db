using System;

using RabbitDB.Contracts.SqlDialect;

namespace RabbitDB.Expressions
{
    /// <summary>
    ///     The Oracle expression builder helper.
    /// </summary>
    internal class OracleExpressionBuilderHelper : ExpressionBuildHelper
    {
        internal OracleExpressionBuilderHelper(ISqlCharacters sqlCharacters)
            : base(sqlCharacters)
        {
        }

        // Oracle allows only %, _ and the escape character itself after the escape character (ORA-01424).
        public override string EscapeLike(string value)
        {
            return value.Replace("!", "!!")
                        .Replace("%", "!%")
                        .Replace("_", "!_");
        }

        public override string Length(string column)
        {
            return $"length({EscapeName(column)})";
        }

        public override string Substring(string column, int pos, int length)
        {
            if (string.IsNullOrWhiteSpace(column))
            {
                throw new ArgumentNullException(nameof(column));
            }

            return $"substr({EscapeName(column)}, {pos + 1}, {length})";
        }
    }
}
