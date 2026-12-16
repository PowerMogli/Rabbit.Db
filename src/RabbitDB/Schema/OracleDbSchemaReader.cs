using System;
using System.Collections.Generic;
using System.Data;

using RabbitDB.Contracts.Schema;
using RabbitDB.Query;
using RabbitDB.Utils;

namespace RabbitDB.Schema
{
    /// <summary>
    ///     Reads a table's schema from Oracle's data dictionary, in the connection's own schema (USER_ views).
    /// </summary>
    internal class OracleDbSchemaReader : DbSchemaReader
    {
        // DATA_DEFAULT is a LONG column, and RabbitDB no longer uses defaults: it is not read.
        private const string SqlColumn = @"SELECT COLUMN_NAME, DATA_TYPE, CHAR_LENGTH, DATA_PRECISION, DATA_SCALE, NULLABLE, IDENTITY_COLUMN
            FROM USER_TAB_COLUMNS
            WHERE TABLE_NAME = :tableName
            ORDER BY COLUMN_ID";

        private const string SqlPrimaryKey = @"SELECT cc.COLUMN_NAME
            FROM USER_CONSTRAINTS c
            JOIN USER_CONS_COLUMNS cc ON cc.CONSTRAINT_NAME = c.CONSTRAINT_NAME
            WHERE c.TABLE_NAME = :tableName AND c.CONSTRAINT_TYPE = 'P'
            ORDER BY cc.POSITION";

        private const string SqlTable = @"SELECT TABLE_NAME, 'TABLE' AS TABLE_TYPE, SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA') AS TABLE_SCHEMA
                FROM USER_TABLES WHERE TABLE_NAME = :tableName
            UNION ALL
            SELECT VIEW_NAME, 'VIEW', SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA')
                FROM USER_VIEWS WHERE VIEW_NAME = :tableName";

        internal OracleDbSchemaReader(SqlDialect.SqlDialect sqlDialect)
            : base(sqlDialect)
        {
        }

        protected override List<IDbColumn> GetColumns(DbTable dbTable)
        {
            List<IDbColumn> columns = new List<IDbColumn>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(Query(SqlColumn, dbTable.Name)))
            {
                while (dataReader.Read())
                {
                    DbColumn dbColumn = new DbColumn
                    {
                        Name = SqlTools.GetDbValue<string>(dataReader["COLUMN_NAME"]),
                        DbType = ToDbType(
                            SqlTools.GetDbValue<string>(dataReader["DATA_TYPE"]),
                            ToNullableInt(dataReader["DATA_PRECISION"]),
                            ToNullableInt(dataReader["DATA_SCALE"])),
                        Size = ToNullableInt(dataReader["CHAR_LENGTH"]) ?? 0,
                        Precision = ToNullableInt(dataReader["DATA_PRECISION"]) ?? 0,
                        IsNullable = SqlTools.GetDbValue<string>(dataReader["NULLABLE"]) == "Y",
                        IsAutoIncrement = SqlTools.GetDbValue<string>(dataReader["IDENTITY_COLUMN"]) == "YES"
                    };
                    dbColumn.PropertyName = DbSchemaCleaner.CleanUp(dbColumn.Name);
                    columns.Add(dbColumn);
                }
            }

            return columns;
        }

        protected override List<string> GetPrimaryKeys(string table)
        {
            List<string> primaryKeys = new List<string>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(Query(SqlPrimaryKey, table)))
            {
                while (dataReader.Read())
                {
                    primaryKeys.Add(SqlTools.GetDbValue<string>(dataReader["COLUMN_NAME"]));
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
                    Name = SqlTools.GetDbValue<string>(dataReader["TABLE_NAME"]),
                    Schema = SqlTools.GetDbValue<string>(dataReader["TABLE_SCHEMA"]),
                    IsView = SqlTools.GetDbValue<string>(dataReader["TABLE_TYPE"]) == "VIEW"
                };
                dbTable.CleanName = DbSchemaCleaner.CleanUp(dbTable.Name);

                return dbTable;
            }
        }

        private static SqlQuery Query(string sql, string tableName) =>
            new SqlQuery(sql, QueryParameterCollection.Create(new object[] { new { tableName } }));

        // The dictionary returns NUMBER columns as decimal.
        private static int? ToNullableInt(object value) =>
            Convert.IsDBNull(value) ? null : Convert.ToInt32(value);

        private static DbType ToDbType(string dataType, int? precision, int? scale)
        {
            // TIMESTAMP(6), TIMESTAMP(6) WITH TIME ZONE, INTERVAL ...: the name up to the first parenthesis.
            string type = dataType.Split('(')[0];

            switch (type)
            {
                case "NUMBER":
                    if (scale != 0 || precision == null) return DbType.Decimal;
                    return precision <= 9 ? DbType.Int32 : precision <= 18 ? DbType.Int64 : DbType.Decimal;
                case "BINARY_FLOAT":
                    return DbType.Single;
                case "BINARY_DOUBLE":
                case "FLOAT":
                    return DbType.Double;
                case "CHAR":
                case "NCHAR":
                    return DbType.StringFixedLength;
                case "VARCHAR2":
                case "NVARCHAR2":
                case "CLOB":
                case "NCLOB":
                    return DbType.String;
                case "DATE":
                case "TIMESTAMP":
                    return DbType.DateTime;
                case "RAW":
                case "BLOB":
                    return DbType.Binary;
                case "BOOLEAN":
                    return DbType.Boolean;
                default:
                    return DbType.Object;
            }
        }
    }
}
