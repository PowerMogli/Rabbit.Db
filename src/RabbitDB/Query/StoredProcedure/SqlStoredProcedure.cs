// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SqlStoredProcedure.cs" company="">
//   
// </copyright>
// <summary>
//   The sql stored procedure.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using System.Data;

namespace RabbitDB.Query.StoredProcedure
{
    /// <summary>
    /// The sql stored procedure.
    /// </summary>
    public class SqlStoredProcedure : StoredProcedure
    {
        #region Constructors and Destructors

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlStoredProcedure"/> class.
        /// </summary>
        /// <param name="storedProcedureName">
        /// The stored procedure name.
        /// </param>
        public SqlStoredProcedure(string storedProcedureName)
            : base(storedProcedureName)
        {
        }

        #endregion

        #region Methods

        /// <summary>
        /// The add parameter.
        /// </summary>
        /// <param name="parameterName">
        /// The parameter name.
        /// </param>
        /// <param name="value">
        /// The value.
        /// </param>
        /// <param name="dbType">
        /// The db type.
        /// </param>
        /// <param name="length">
        /// The length.
        /// </param>
        /// <typeparam name="T">
        /// </typeparam>
        /// <returns>
        /// The <see cref="bool"/>.
        /// </returns>
        protected override bool AddParameter<T>(string parameterName, T value, DbType dbType, int length = -1)
        {
            return AddParameter(parameterName, value, dbType, length, ParameterDirection.Input);
        }

        /// <summary>
        /// The add parameter.
        /// </summary>
        /// <param name="parameterName">
        /// The parameter name.
        /// </param>
        /// <param name="value">
        /// The value.
        /// </param>
        /// <param name="dbType">
        /// The db type.
        /// </param>
        /// <param name="length">
        /// The length.
        /// </param>
        /// <param name="parameterDirection">
        /// The parameter direction.
        /// </param>
        /// <typeparam name="T">
        /// </typeparam>
        /// <returns>
        /// The <see cref="bool"/>.
        /// </returns>
        protected bool AddParameter<T>(
            string parameterName, 
            T value, 
            DbType dbType, 
            int length = -1,
            ParameterDirection parameterDirection = ParameterDirection.Input)
        {
            if (!Parameters.IsParameterValid(parameterName, value, dbType, length))
            {
                return false;
            }

            string prefix = "@";
            if (parameterName.StartsWith("@"))
            {
                prefix = string.Empty;
            }

            ProcedureParameter parameter = new ProcedureParameter
                                               {
                                                   ParameterName = prefix + parameterName, Value = value, DbType = dbType, Direction = parameterDirection
                                               };
            if (length > 0)
            {
                parameter.Size = length;
            }

            if (Parameters.ContainsKey(Key(parameterName)))
            {
                Parameters[Key(parameterName)].Value = value;
            }
            else
            {
                Parameters.Add(Key(parameterName), parameter);
            }

            return true;
        }

        // Parameters are kept under "@name" in lower case.
        private static string Key(string parameterName)
        {
            return (parameterName.StartsWith("@") ? string.Empty : "@") + parameterName.ToLower();
        }

        /// <summary>
        /// The get parameter value.
        /// </summary>
        /// <param name="parameterName">
        /// The parameter name.
        /// </param>
        /// <typeparam name="T">
        /// </typeparam>
        /// <returns>
        /// The <see cref="T"/>.
        /// </returns>
        protected override T GetParameterValue<T>(string parameterName)
        {
            return Parameters.GetParameterValue<T>(Key(parameterName));
        }

        #endregion
    }
}