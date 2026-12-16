// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PostgreSqlDbSchemaReader.cs" company="">
//   
// </copyright>
// <summary>
//   The postgre sql db schema reader.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

#region using directives

using System;
using System.Collections.Generic;
using System.Data;

using RabbitDB.Contracts.Schema;
using RabbitDB.Query;
using RabbitDB.Utils;

#endregion

namespace RabbitDB.Schema
{
    /// <summary>
    ///     The postgre sql db schema reader.
    /// </summary>
    internal class PostgreSqlDbSchemaReader : DbSchemaReader
    {
        #region Fields

        /// <summary>
        ///     The sq l_ column.
        /// </summary>
        private const string SqlColumn = @"SELECT column_name, is_nullable, udt_name, column_default, is_identity,
                character_maximum_length, numeric_precision
			FROM information_schema.columns
			WHERE table_name=@tableName AND table_schema=@schemaName
			ORDER BY ordinal_position;";

        /// <summary>
        ///     The sq l_ primarykey.
        /// </summary>
        private const string SqlPrimarykey = @"SELECT kcu.column_name
			FROM information_schema.key_column_usage kcu
			JOIN information_schema.table_constraints tc
			ON kcu.constraint_name=tc.constraint_name AND kcu.constraint_schema=tc.constraint_schema
			WHERE lower(tc.constraint_type)='primary key'
			AND kcu.table_name=@tableName";

        /// <summary>
        ///     The sq l_ table.
        /// </summary>
        private const string SqlTable = @"SELECT table_name, table_schema, table_type
			FROM information_schema.tables
			WHERE (table_type='BASE TABLE' OR table_type='VIEW')
				AND table_schema NOT IN ('pg_catalog', 'information_schema')
				AND table_name=@tableName;";

        /// <summary>
        ///     DbTypes for PostgreSQL's type names (udt_name). Others map to DbType.Object, so Npgsql infers the type from the value.
        /// </summary>
        private static readonly Dictionary<string, DbType> DbTypes = new Dictionary<string, DbType>
        {
            { "bool", DbType.Boolean },
            { "int2", DbType.Int16 },
            { "int4", DbType.Int32 },
            { "int8", DbType.Int64 },
            { "float4", DbType.Single },
            { "float8", DbType.Double },
            { "numeric", DbType.Decimal },
            { "text", DbType.String },
            { "varchar", DbType.String },
            { "bpchar", DbType.StringFixedLength },
            { "uuid", DbType.Guid },
            { "bytea", DbType.Binary },
            { "date", DbType.Date },
            { "time", DbType.Time }
        };

        #endregion

        #region Construction

        /// <summary>
        ///     Initializes a new instance of the <see cref="PostgreSqlDbSchemaReader" /> class.
        /// </summary>
        /// <param name="sqlDialect">
        ///     The sql dialect.
        /// </param>
        internal PostgreSqlDbSchemaReader(SqlDialect.SqlDialect sqlDialect)
            : base(sqlDialect)
        {
        }

        #endregion

        #region Protected Methods

        /// <summary>
        ///     The get columns.
        /// </summary>
        /// <param name="dbTable">
        ///     The db table.
        /// </param>
        /// <returns>
        ///     The
        ///     <see>
        ///         <cref>List</cref>
        ///     </see>
        ///     .
        /// </returns>
        protected override List<IDbColumn> GetColumns(DbTable dbTable)
        {
            List<IDbColumn> columns = new List<IDbColumn>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(new SqlQuery(
                SqlColumn,
                QueryParameterCollection.Create(
                    new object[]
                    {
                        new
                        {
                            tableName = dbTable.Name,
                            schemaName = dbTable.Schema
                        }
                    }))))
            {
                while (dataReader.Read())
                {
                    DbColumn dbColumn = new DbColumn
                    {
                        Name = SqlTools.GetDbValue<string>(dataReader["column_name"])
                    };
                    dbColumn.PropertyName = DbSchemaCleaner.CleanUp(dbColumn.Name);
                    dbColumn.DbType = DbTypes.TryGetValue(SqlTools.GetDbValue<string>(dataReader["udt_name"]), out DbType dbType)
                        ? dbType
                        : DbType.Object;
                    dbColumn.Size = SqlTools.GetDbValue<int>(dataReader["character_maximum_length"]);
                    dbColumn.Precision = SqlTools.GetDbValue<int>(dataReader["numeric_precision"]);
                    dbColumn.DefaultValue = SqlTools.GetDbValue<string>(dataReader["column_default"]);
                    dbColumn.IsNullable = SqlTools.GetDbValue<string>(dataReader["is_nullable"]) == "YES";

                    // serial columns get their values from a sequence, identity columns from the column itself
                    dbColumn.IsAutoIncrement = SqlTools.GetDbValue<string>(dataReader["is_identity"]) == "YES"
                                               || (dbColumn.DefaultValue?.StartsWith("nextval(") ?? false);
                    columns.Add(dbColumn);
                }
            }

            return columns;
        }

        /// <summary>
        ///     The get primary keys.
        /// </summary>
        /// <param name="table">
        ///     The table.
        /// </param>
        /// <returns>
        ///     The
        ///     <see>
        ///         <cref>List</cref>
        ///     </see>
        ///     .
        /// </returns>
        protected override List<string> GetPrimaryKeys(string table)
        {
            List<string> primaryKeys = new List<string>();

            using (IDataReader dataReader = SqlDialect.ExecuteReader(new SqlQuery(
                SqlPrimarykey,
                QueryParameterCollection.Create(new object[]
                {
                    new
                    {
                        tableName = table
                    }
                }))))
            {
                while (dataReader.Read())
                {
                    primaryKeys.Add(SqlTools.GetDbValue<string>(dataReader["column_name"]));
                }

                return primaryKeys;
            }
        }

        /// <summary>
        ///     The get table.
        /// </summary>
        /// <param name="tableName">
        ///     The table name.
        /// </param>
        /// <returns>
        ///     The <see cref="DbTable" />.
        /// </returns>
        protected override DbTable GetTable(string tableName)
        {
            using (
                IDataReader dataReader = SqlDialect.ExecuteReader(new SqlQuery(
                    SqlTable,
                    QueryParameterCollection.Create(new object[]
                    {
                        new
                        {
                            tableName = tableName
                        }
                    }))))
            {
                if (!dataReader.Read())
                {
                    return new DbTable(tableName);
                }

                DbTable dbTable = new DbTable
                {
                    Name = SqlTools.GetDbValue<string>(dataReader["table_name"]),
                    Schema = SqlTools.GetDbValue<string>(dataReader["table_schema"]),
                    IsView = string.Compare(
                        SqlTools.GetDbValue<string>(dataReader["table_type"]),
                        "View",
                        StringComparison.OrdinalIgnoreCase) == 0
                };
                dbTable.CleanName = DbSchemaCleaner.CleanUp(dbTable.Name);

                return dbTable;
            }
        }

        #endregion
    }
}