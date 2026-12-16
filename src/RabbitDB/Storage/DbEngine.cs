// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DbEngine.cs" company="">
//   
// </copyright>
// <summary>
//   The db engine.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace RabbitDB.Storage
{
    /// <summary>
    /// The db engine.
    /// </summary>
    public enum DbEngine
    {
        /// <summary>
        /// The sql server.
        /// </summary>
        SqlServer = 0,

        // 1 was SqlServerCe, which never had a dialect; the other values stay as they were.

        /// <summary>
        /// The my sql.
        /// </summary>
        MySql = 2,

        /// <summary>
        /// The postgre sql.
        /// </summary>
        PostgreSql = 3,

        /// <summary>
        /// The oracle.
        /// </summary>
        Oracle = 4,

        /// <summary>
        /// The sq lite.
        /// </summary>
        SqLite = 5
    }
}