using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using RabbitDB.Contracts.Schema;
using RabbitDB.Query;
using RabbitDB.Utils;

namespace RabbitDB.Schema
{
    /// <summary>
    ///     Reads a table's schema from SQLite's catalog (sqlite_master, pragma_table_info).
    /// </summary>
    internal class SqLiteDbSchemaReader : DbSchemaReader
    {
        private const string SqlColumn = "SELECT name, type, \"notnull\", dflt_value, pk FROM pragma_table_info(@tableName) ORDER BY cid";

        private const string SqlPrimaryKey = "SELECT name FROM pragma_table_info(@tableName) WHERE pk > 0 ORDER BY pk";

        private const string SqlTable = "SELECT name, type FROM sqlite_master WHERE type IN ('table', 'view') AND name = @tableName";

        internal SqLiteDbSchemaReader(SqlDialect.SqlDialect sqlDialect)
            : base(sqlDialect)
        {
        }

        protected override List<IDbColumn> GetColumns(DbTable dbTable)
        {
            List<(DbColumn Column, string Type, long Pk)> rows = new List<(DbColumn, string, long)>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(Query(SqlColumn, dbTable.Name)))
            {
                while (dataReader.Read())
                {
                    string type = SqlTools.GetDbValue<string>(dataReader["type"]) ?? string.Empty;
                    DbColumn dbColumn = new DbColumn
                    {
                        Name = SqlTools.GetDbValue<string>(dataReader["name"]),
                        DbType = ToDbType(type),
                        DefaultValue = SqlTools.GetDbValue<string>(dataReader["dflt_value"]),
                        IsNullable = Convert.ToInt64(dataReader["notnull"]) == 0
                    };
                    dbColumn.PropertyName = DbSchemaCleaner.CleanUp(dbColumn.Name);

                    // No Size: SQLite does not enforce a declared length, so neither do we.
                    rows.Add((dbColumn, type, Convert.ToInt64(dataReader["pk"])));
                }
            }

            // A single INTEGER PRIMARY KEY column is an alias of the rowid, which SQLite fills.
            if (rows.Count(row => row.Pk > 0) == 1)
            {
                (DbColumn column, string type, _) = rows.Single(row => row.Pk > 0);
                column.IsAutoIncrement = string.Equals(type, "INTEGER", StringComparison.OrdinalIgnoreCase);
            }

            return rows.Select(row => (IDbColumn)row.Column).ToList();
        }

        protected override List<string> GetPrimaryKeys(string table)
        {
            List<string> primaryKeys = new List<string>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(Query(SqlPrimaryKey, table)))
            {
                while (dataReader.Read())
                {
                    primaryKeys.Add(SqlTools.GetDbValue<string>(dataReader["name"]));
                }
            }

            return primaryKeys;
        }

        protected override DbTable GetTable(string tableName)
        {
            using (IDataReader dataReader = SqlDialect.ExecuteReader(Query(SqlTable, tableName)))
            {
                if (!dataReader.Read())
                {
                    return new DbTable(tableName);
                }

                DbTable dbTable = new DbTable
                {
                    Name = SqlTools.GetDbValue<string>(dataReader["name"]),
                    Schema = "main",
                    IsView = SqlTools.GetDbValue<string>(dataReader["type"]) == "view"
                };
                dbTable.CleanName = DbSchemaCleaner.CleanUp(dbTable.Name);

                return dbTable;
            }
        }

        private static SqlQuery Query(string sql, string tableName) =>
            new SqlQuery(sql, QueryParameterCollection.Create(new object[] { new { tableName } }));

        // SQLite's type affinity rules (https://sqlite.org/datatype3.html#determination_of_column_affinity),
        // with BOOL and DATE/TIME split off the numeric affinity for the values .NET binds.
        private static DbType ToDbType(string type)
        {
            string upper = type.ToUpperInvariant();

            if (upper.Contains("INT")) return DbType.Int64;
            if (upper.Contains("CHAR") || upper.Contains("CLOB") || upper.Contains("TEXT")) return DbType.String;
            if (upper.Length == 0 || upper.Contains("BLOB")) return DbType.Binary;
            if (upper.Contains("REAL") || upper.Contains("FLOA") || upper.Contains("DOUB")) return DbType.Double;
            if (upper.Contains("BOOL")) return DbType.Boolean;
            if (upper.Contains("DATE") || upper.Contains("TIME")) return DbType.DateTime2;

            return DbType.Decimal;
        }
    }
}
