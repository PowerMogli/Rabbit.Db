using System.Linq;

using RabbitDB.Contracts.Expressions;
using RabbitDB.Contracts.Mapping;
using RabbitDB.Contracts.Storage;
using RabbitDB.Expressions;

namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The MySQL dialect (MySqlConnector, which runs several statements in one command).
    /// </summary>
    internal class MySqlDialect : SqlDialect
    {
        private IDbProviderExpressionBuildHelper _builderHelper;

        internal MySqlDialect(IDbProvider dbProvider)
            : base(RabbitDB.SqlDialect.SqlCharacters.MySqlCharacters, dbProvider)
        {
        }

        public override IDbProviderExpressionBuildHelper BuilderHelper => _builderHelper ??= new MySqlExpressionBuilderHelper(SqlCharacters);

        internal override string ScopeIdentity => "; SELECT LAST_INSERT_ID()";

        public override string ResolveScopeIdentity(ITableInfo tableInfo) =>
            tableInfo.Columns.Any(column => column.ColumnAttribute.AutoNumber) ? ScopeIdentity : string.Empty;
    }
}
