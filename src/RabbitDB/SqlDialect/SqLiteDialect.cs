using RabbitDB.Contracts.Expressions;
using RabbitDB.Contracts.Storage;
using RabbitDB.Expressions;

namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The SQLite dialect (SQLite 3.35 or later, for "returning").
    /// </summary>
    internal class SqLiteDialect : SqlDialect
    {
        private IDbProviderExpressionBuildHelper _builderHelper;

        internal SqLiteDialect(IDbProvider dbProvider)
            : base(RabbitDB.SqlDialect.SqlCharacters.SqLiteCharacters, dbProvider)
        {
        }

        public override IDbProviderExpressionBuildHelper BuilderHelper => _builderHelper ??= new SqLiteExpressionBuilderHelper(SqlCharacters);

        internal override string ScopeIdentity => " returning {0}";
    }
}
