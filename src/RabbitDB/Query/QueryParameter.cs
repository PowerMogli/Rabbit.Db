// --------------------------------------------------------------------------------------------------------------------
// <copyright file="QueryParameter.cs" company="">
//   
// </copyright>
// <summary>
//   The query parameter.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

#region using directives

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;

using RabbitDB.Mapping;

#endregion

namespace RabbitDB.Query
{
    /// <summary>
    ///     The query parameter.
    /// </summary>
    internal class QueryParameter
    {
        #region Construction

        /// <summary>
        ///     Initializes a new instance of the <see cref="QueryParameter" /> class.
        /// </summary>
        /// <param name="name">
        ///     The name.
        /// </param>
        /// <param name="dbType">
        ///     The db type.
        /// </param>
        /// <param name="value">
        ///     The value.
        /// </param>
        /// <param name="size">
        ///     The size.
        /// </param>
        internal QueryParameter(string name, DbType? dbType, object value, int size = -1)
        {
            Name = name;
            DbType = dbType;
            Value = value;
            Size = size > 0
                ? new int?(size)
                : null;
        }

        #endregion

        #region  Properties

        /// <summary>
        ///     Gets the db type; null leaves it to the driver (a NULL value has no type to read).
        /// </summary>
        internal DbType? DbType { get; }

        /// <summary>
        ///     The caller's parameter a stored procedure parameter came from; output values are written back into it.
        /// </summary>
        internal IDataParameter Source { get; private set; }

        internal ParameterDirection Direction => Source?.Direction ?? ParameterDirection.Input;

        internal bool IsInvalid => (DbType is System.Data.DbType.AnsiString
                                        or System.Data.DbType.AnsiStringFixedLength
                                        or System.Data.DbType.String
                                        or System.Data.DbType.StringFixedLength)
                                    && Size > 0
                                    && (Value is string && ((string)Value).Length > Size);

        /// <summary>
        ///     Gets the name.
        /// </summary>
        internal string Name { get; private set; }

        /// <summary>
        ///     Gets the size.
        /// </summary>
        internal int? Size { get; }

        /// <summary>
        ///     Gets the value.
        /// </summary>
        internal object Value { get; }

        #endregion

        #region Internal Methods

        /// <summary>
        ///     The create from db parameter.
        /// </summary>
        /// <param name="dbDataParameter">
        ///     The db data parameter.
        /// </param>
        /// <returns>
        ///     The <see cref="QueryParameter" />.
        /// </returns>
        internal static QueryParameter CreateFromDbParameter(IDbDataParameter dbDataParameter)
        {
            return new QueryParameter(
                dbDataParameter.ParameterName,
                dbDataParameter.DbType,
                dbDataParameter.Value,
                dbDataParameter.Size) { Source = dbDataParameter };
        }

        /// <summary>
        ///     The create from key value pairs.
        /// </summary>
        /// <param name="keyValuePair">
        ///     The key value pair.
        /// </param>
        /// <param name="tableInfo">
        ///     The table info.
        /// </param>
        /// <returns>
        ///     The <see cref="QueryParameter" />.
        /// </returns>
        internal static QueryParameter CreateFromKeyValuePairs(
            KeyValuePair<string, object> keyValuePair,
            TableInfo tableInfo)
        {
            Type argumentType = null;
            if (keyValuePair.Value != null)
            {
                argumentType = keyValuePair.Value.GetType();
                if (argumentType.IsEnum)
                {
                    argumentType = typeof(int);
                }
            }

            bool isColumn = tableInfo != null && tableInfo.IsColumn(keyValuePair.Key);

            DbType? dbType = null;
            if (isColumn)
            {
                dbType = tableInfo.ConvertToDbType(keyValuePair.Key);
            }
            else if (argumentType != null)
            {
                dbType = TypeConverter.ToDbType(argumentType);
            }

            return new QueryParameter(
                keyValuePair.Key,
                dbType,
                keyValuePair.Value ?? DBNull.Value,
                isColumn
                    ? tableInfo.GetColumnSize(keyValuePair.Key)
                    : -1);
        }

        /// <summary>
        ///     The create from regular.
        /// </summary>
        /// <param name="index">
        ///     The index.
        /// </param>
        /// <param name="arguments">
        ///     The arguments.
        /// </param>
        /// <returns>
        ///     The <see cref="QueryParameter" />.
        /// </returns>
        internal static QueryParameter CreateFromRegular(int index, object[] arguments)
        {
            string name = index.ToString(CultureInfo.InvariantCulture);
            if (arguments[index] == null)
            {
                return new QueryParameter(name, null, DBNull.Value);
            }

            Type argumentType = arguments[index].GetType();
            if (argumentType.IsEnum)
            {
                argumentType = typeof(int);
            }

            return new QueryParameter(name, TypeConverter.ToDbType(argumentType), arguments[index]);
        }

        #endregion
    }
}