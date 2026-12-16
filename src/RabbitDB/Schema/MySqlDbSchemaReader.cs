using System;
using System.Collections.Generic;
using System.Data;

using RabbitDB.Contracts.Schema;
using RabbitDB.Query;
using RabbitDB.Utils;

namespace RabbitDB.Schema
{
    /// <summary>
    ///     Reads a table's schema from MySQL's information_schema, in the connection's database.
    /// </summary>
    internal class MySqlDbSchemaReader : DbSchemaReader
    {
        private const string SqlColumn = @"SELECT COLUMN_NAME, IS_NULLABLE, DATA_TYPE, COLUMN_TYPE, COLUMN_DEFAULT, EXTRA,
                CHARACTER_MAXIMUM_LENGTH, NUMERIC_PRECISION
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName
            ORDER BY ORDINAL_POSITION";

        private const string SqlPrimaryKey = @"SELECT COLUMN_NAME
            FROM information_schema.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName AND CONSTRAINT_NAME = 'PRIMARY'
            ORDER BY ORDINAL_POSITION";

        private const string SqlTable = @"SELECT TABLE_NAME, TABLE_SCHEMA, TABLE_TYPE
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName";

        private static readonly Dictionary<string, DbType> DbTypes = new Dictionary<string, DbType>(StringComparer.OrdinalIgnoreCase)
        {
            { "tinyint", DbType.SByte },
            { "smallint", DbType.Int16 },
            { "mediumint", DbType.Int32 },
            { "int", DbType.Int32 },
            { "bigint", DbType.Int64 },
            { "decimal", DbType.Decimal },
            { "float", DbType.Single },
            { "double", DbType.Double },
            { "char", DbType.StringFixedLength },
            { "varchar", DbType.String },
            { "tinytext", DbType.String },
            { "text", DbType.String },
            { "mediumtext", DbType.String },
            { "longtext", DbType.String },
            { "json", DbType.String },
            { "binary", DbType.Binary },
            { "varbinary", DbType.Binary },
            { "tinyblob", DbType.Binary },
            { "blob", DbType.Binary },
            { "mediumblob", DbType.Binary },
            { "longblob", DbType.Binary },
            { "date", DbType.Date },
            { "datetime", DbType.DateTime },
            { "timestamp", DbType.DateTime },
            { "time", DbType.Time }
        };

        internal MySqlDbSchemaReader(SqlDialect.SqlDialect sqlDialect)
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
                        Name = SqlTools.GetDbValue<string>(dataReader["COLUMN_NAME"])
                    };
                    dbColumn.PropertyName = DbSchemaCleaner.CleanUp(dbColumn.Name);

                    // MySQL's boolean is tinyint(1).
                    dbColumn.DbType = string.Equals(SqlTools.GetDbValue<string>(dataReader["COLUMN_TYPE"]), "tinyint(1)", StringComparison.OrdinalIgnoreCase)
                        ? DbType.Boolean
                        : DbTypes.TryGetValue(SqlTools.GetDbValue<string>(dataReader["DATA_TYPE"]), out DbType dbType)
                            ? dbType
                            : DbType.Object;
                    dbColumn.Size = ToInt(dataReader["CHARACTER_MAXIMUM_LENGTH"]);
                    dbColumn.Precision = ToInt(dataReader["NUMERIC_PRECISION"]);
                    dbColumn.DefaultValue = SqlTools.GetDbValue<string>(dataReader["COLUMN_DEFAULT"]);
                    dbColumn.IsNullable = SqlTools.GetDbValue<string>(dataReader["IS_NULLABLE"]) == "YES";
                    dbColumn.IsAutoIncrement = SqlTools.GetDbValue<string>(dataReader["EXTRA"])?.Contains("auto_increment", StringComparison.OrdinalIgnoreCase) ?? false;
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
                    IsView = string.Equals(SqlTools.GetDbValue<string>(dataReader["TABLE_TYPE"]), "VIEW", StringComparison.OrdinalIgnoreCase)
                };
                dbTable.CleanName = DbSchemaCleaner.CleanUp(dbTable.Name);

                return dbTable;
            }
        }

        private static SqlQuery Query(string sql, string tableName) =>
            new SqlQuery(sql, QueryParameterCollection.Create(new object[] { new { tableName } }));

        // information_schema returns unsigned 64-bit lengths; longtext's 4294967295 does not fit an int.
        private static int ToInt(object value) =>
            Convert.IsDBNull(value) ? 0 : (int)Math.Min(Convert.ToInt64(value), int.MaxValue);
    }
}
