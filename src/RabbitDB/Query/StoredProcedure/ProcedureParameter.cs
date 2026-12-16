using System.Data;

namespace RabbitDB.Query.StoredProcedure
{
    // Provider-neutral value holder: DbCommandCompiler copies name, type, value and size into the command's own parameter.
    internal sealed class ProcedureParameter : IDbDataParameter
    {
        public DbType DbType { get; set; }

        public ParameterDirection Direction { get; set; } = ParameterDirection.Input;

        public bool IsNullable => false;

        public string ParameterName { get; set; }

        public string SourceColumn { get; set; }

        public DataRowVersion SourceVersion { get; set; } = DataRowVersion.Current;

        public object Value { get; set; }

        public byte Precision { get; set; }

        public byte Scale { get; set; }

        public int Size { get; set; }
    }
}
