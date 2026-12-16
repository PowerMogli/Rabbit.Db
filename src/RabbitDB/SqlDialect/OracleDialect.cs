using System.Data;

using RabbitDB.Contracts.Expressions;
using RabbitDB.Contracts.Query;
using RabbitDB.Contracts.Storage;
using RabbitDB.Expressions;

namespace RabbitDB.SqlDialect
{
    /// <summary>
    ///     The Oracle dialect (Oracle Database 23ai or later, for BOOLEAN columns; ODP.NET managed driver).
    /// </summary>
    internal class OracleDialect : SqlDialect
    {
        // Oracle returns the new key only through an output parameter.
        private const string NewIdParameter = "rabbit_new_id";

        private IDbProviderExpressionBuildHelper _builderHelper;

        internal OracleDialect(IDbProvider dbProvider)
            : base(RabbitDB.SqlDialect.SqlCharacters.OracleCharacters, dbProvider)
        {
        }

        public override IDbProviderExpressionBuildHelper BuilderHelper => _builderHelper ??= new OracleExpressionBuilderHelper(SqlCharacters);

        internal override string ScopeIdentity => " RETURNING {0} INTO :" + NewIdParameter;

        internal override object ExecuteInsert(IQuery query)
        {
            IDbCommand dbCommand = DbProvider.PrepareCommand(query, this);
            if (!dbCommand.CommandText.EndsWith(":" + NewIdParameter))
            {
                DbCommandExecutor.ExecuteCommand(dbCommand);
                return null;
            }

            IDbDataParameter newId = dbCommand.CreateParameter();
            newId.ParameterName = NewIdParameter;
            newId.DbType = DbType.Int64;
            newId.Direction = ParameterDirection.Output;
            dbCommand.Parameters.Add(newId);

            DbCommandExecutor.ExecuteCommand(dbCommand);

            return newId.Value;
        }
    }
}
