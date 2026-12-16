using System;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using Npgsql;
using Oracle.ManagedDataAccess.Client;
using RabbitDB;
using RabbitDB.Session;
using RabbitDB.Storage;
using Testcontainers.MsSql;
using Testcontainers.MySql;
using Testcontainers.Oracle;
using Testcontainers.PostgreSql;
using Xunit;

namespace RabbitDbTests;

// One database engine per test process (RABBITDB_TEST_ENGINE=SqlServer|PostgreSql|MySql|Oracle|SqLite, default SqlServer):
// RabbitDB reads an entity type's schema once per process, so one process cannot serve two engines with the same types.
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string ModelNamespace = "RabbitDbTests.Model.*";

    private IDatabaseContainer _container;

    private string _sqliteFile;

    public DbEngine Engine { get; } = Enum.Parse<DbEngine>(Environment.GetEnvironmentVariable("RABBITDB_TEST_ENGINE") ?? "SqlServer");

    public string ConnectionString { get; private set; }

    public bool IsSqlServer => Engine == DbEngine.SqlServer;

    private bool IsOracle => Engine == DbEngine.Oracle;

    private DbProviderFactory Factory => Engine switch
    {
        DbEngine.SqlServer => SqlClientFactory.Instance,
        DbEngine.PostgreSql => NpgsqlFactory.Instance,
        DbEngine.MySql => MySqlConnectorFactory.Instance,
        DbEngine.Oracle => OracleClientFactory.Instance,
        DbEngine.SqLite => SqliteFactory.Instance,
        _ => throw new ArgumentOutOfRangeException(nameof(Engine))
    };

    public async ValueTask InitializeAsync()
    {
        // The invariant names RabbitDB asks DbProviderFactories for.
        DbProviderFactories.RegisterFactory("Microsoft.Data.SqlClient", SqlClientFactory.Instance);
        DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);
        DbProviderFactories.RegisterFactory("MySqlConnector", MySqlConnectorFactory.Instance);
        DbProviderFactories.RegisterFactory("Oracle.ManagedDataAccess.Client", OracleClientFactory.Instance);
        DbProviderFactories.RegisterFactory("Microsoft.Data.Sqlite", SqliteFactory.Instance);

        switch (Engine)
        {
            case DbEngine.SqlServer:
                await StartAsync(new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build());
                break;
            case DbEngine.PostgreSql:
                await StartAsync(new PostgreSqlBuilder("postgres:16").Build());
                break;
            case DbEngine.MySql:
                await StartAsync(new MySqlBuilder("mysql:8.4").Build());
                break;
            case DbEngine.Oracle:
                await StartAsync(new OracleBuilder("gvenzl/oracle-free:23-slim-faststart").Build());
                break;
            case DbEngine.SqLite:
                // A file, not :memory:, because RabbitDB opens a new connection per operation.
                _sqliteFile = Path.Combine(Path.GetTempPath(), $"rabbitdb-test-{Guid.NewGuid():N}.db");
                ConnectionString = $"Data Source={_sqliteFile};Pooling=False";

                // WAL lets a second connection read while a session holds a write transaction.
                Execute("PRAGMA journal_mode=WAL");
                break;
        }

        CreateSchema();

        Registrar<string>.Register(ModelNamespace, ConnectionString);
        Registrar<DbEngine>.Register(ModelNamespace, Engine);
    }

    public async ValueTask DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }

        if (_sqliteFile != null)
        {
            foreach (string file in new[] { _sqliteFile, _sqliteFile + "-wal", _sqliteFile + "-shm" })
            {
                File.Delete(file);
            }
        }
    }

    public DbSession NewSession() => new DbSession(ConnectionString, Engine);

    public string Q(string identifier) => Engine switch
    {
        DbEngine.SqlServer => $"[{identifier}]",
        DbEngine.MySql => $"`{identifier}`",
        _ => $"\"{identifier}\""
    };

    // A parameter placeholder in SQL text: Oracle binds :name, the other engines @name.
    public string P(string name) => (IsOracle ? ":" : "@") + name;

    public void ResetData() => Execute($"DELETE FROM {Q("Customer")}");

    public int InsertCustomer(string name, string city, int age, bool isActive) =>
        InsertRow("Customer", new[] { "Name", "City", "Age", "IsActive" }, name, city, age, isActive);

    // Inserts a row and returns the "Id" the database gave it.
    public int InsertRow(string table, string[] columns, params object[] values)
    {
        string sql = $"INSERT INTO {Q(table)} ({string.Join(", ", columns.Select(Q))}) "
                     + (IsSqlServer ? "OUTPUT INSERTED.[Id] " : string.Empty)
                     + $"VALUES ({string.Join(", ", values.Select((_, i) => P("p" + i)))})";

        switch (Engine)
        {
            case DbEngine.SqlServer:
                return Convert.ToInt32(Scalar(sql, values));
            case DbEngine.MySql:
                return Convert.ToInt32(Scalar(sql + "; SELECT LAST_INSERT_ID()", values));
            case DbEngine.Oracle:
                using (DbConnection connection = Open())
                using (DbCommand command = CreateCommand(connection, sql + $" RETURNING {Q("Id")} INTO :id", values))
                {
                    DbParameter id = command.CreateParameter();
                    id.ParameterName = "id";
                    id.DbType = DbType.Int32;
                    id.Direction = ParameterDirection.Output;
                    command.Parameters.Add(id);
                    command.ExecuteNonQuery();
                    return Convert.ToInt32(id.Value.ToString());
                }
            default:
                return Convert.ToInt32(Scalar(sql + $" RETURNING {Q("Id")}", values));
        }
    }

    public string CustomerName(int id) => (string)Scalar($"SELECT {Q("Name")} FROM {Q("Customer")} WHERE {Q("Id")} = {P("p0")}", id);

    public int CustomerCount() => Convert.ToInt32(Scalar($"SELECT COUNT(*) FROM {Q("Customer")}"));

    // Raw ADO.NET, independent of RabbitDB, to set up and check the database.
    public object Scalar(string sql, params object[] arguments)
    {
        using DbConnection connection = Open();
        using DbCommand command = CreateCommand(connection, sql, arguments);
        return command.ExecuteScalar();
    }

    public void Execute(string sql, params object[] arguments)
    {
        using DbConnection connection = Open();
        using DbCommand command = CreateCommand(connection, sql, arguments);
        command.ExecuteNonQuery();
    }

    private async Task StartAsync(IDatabaseContainer container)
    {
        _container = container;
        await container.StartAsync();
        ConnectionString = container.GetConnectionString();
    }

    private void CreateSchema()
    {
        switch (Engine)
        {
            case DbEngine.SqlServer:
                Execute("CREATE TABLE dbo.Customer (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, "
                        + "City nvarchar(100) NULL, Age int NOT NULL, IsActive bit NOT NULL)");
                Execute("CREATE PROCEDURE dbo.SetCustomerName @Id int, @Name nvarchar(100) AS UPDATE dbo.Customer SET Name = @Name WHERE Id = @Id");
                Execute("CREATE PROCEDURE dbo.CountCustomers @Count int OUTPUT AS SELECT @Count = COUNT(*) FROM dbo.Customer");
                Execute("CREATE TABLE dbo.Ticket (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL)");
                Execute("CREATE TABLE dbo.Country (Code nvarchar(2) NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL)");
                Execute("CREATE TABLE dbo.Meeting (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, StartsAt datetime2 NOT NULL)");
                Execute("CREATE TABLE dbo.Note (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Text nvarchar(100) NULL DEFAULT 'none')");
                break;
            case DbEngine.PostgreSql:
                Execute("CREATE TABLE \"Customer\" (\"Id\" serial PRIMARY KEY, \"Name\" varchar(100) NOT NULL, "
                        + "\"City\" varchar(100) NULL, \"Age\" integer NOT NULL, \"IsActive\" boolean NOT NULL)");
                Execute("CREATE TABLE \"Ticket\" (\"Id\" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY, \"Title\" varchar(100) NOT NULL)");
                Execute("CREATE TABLE \"Country\" (\"Code\" varchar(2) PRIMARY KEY, \"Name\" varchar(100) NOT NULL)");
                Execute("CREATE TABLE \"Meeting\" (\"Id\" serial PRIMARY KEY, \"Title\" varchar(100) NOT NULL, \"StartsAt\" timestamp NOT NULL)");
                Execute("CREATE TABLE \"Note\" (\"Id\" serial PRIMARY KEY, \"Text\" varchar(100) NULL DEFAULT 'none')");
                break;
            case DbEngine.MySql:
                Execute("CREATE TABLE `Customer` (`Id` int NOT NULL AUTO_INCREMENT PRIMARY KEY, `Name` varchar(100) NOT NULL, "
                        + "`City` varchar(100) NULL, `Age` int NOT NULL, `IsActive` boolean NOT NULL)");
                Execute("CREATE TABLE `Ticket` (`Id` int NOT NULL AUTO_INCREMENT PRIMARY KEY, `Title` varchar(100) NOT NULL)");
                Execute("CREATE TABLE `Country` (`Code` varchar(2) NOT NULL PRIMARY KEY, `Name` varchar(100) NOT NULL)");
                Execute("CREATE TABLE `Meeting` (`Id` int NOT NULL AUTO_INCREMENT PRIMARY KEY, `Title` varchar(100) NOT NULL, `StartsAt` datetime(6) NOT NULL)");
                Execute("CREATE TABLE `Note` (`Id` int NOT NULL AUTO_INCREMENT PRIMARY KEY, `Text` varchar(100) NULL DEFAULT 'none')");
                break;
            case DbEngine.Oracle:
                Execute("CREATE TABLE \"Customer\" (\"Id\" NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY, \"Name\" VARCHAR2(100) NOT NULL, "
                        + "\"City\" VARCHAR2(100) NULL, \"Age\" NUMBER(10) NOT NULL, \"IsActive\" BOOLEAN NOT NULL)");
                Execute("CREATE TABLE \"Ticket\" (\"Id\" NUMBER(10) GENERATED ALWAYS AS IDENTITY PRIMARY KEY, \"Title\" VARCHAR2(100) NOT NULL)");
                Execute("CREATE TABLE \"Country\" (\"Code\" VARCHAR2(2) PRIMARY KEY, \"Name\" VARCHAR2(100) NOT NULL)");
                Execute("CREATE TABLE \"Meeting\" (\"Id\" NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY, \"Title\" VARCHAR2(100) NOT NULL, \"StartsAt\" TIMESTAMP NOT NULL)");
                Execute("CREATE TABLE \"Note\" (\"Id\" NUMBER(10) GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY, \"Text\" VARCHAR2(100) DEFAULT 'none' NULL)");
                break;
            case DbEngine.SqLite:
                // INTEGER PRIMARY KEY is SQLite's autonumber (an alias of the rowid).
                Execute("CREATE TABLE \"Customer\" (\"Id\" INTEGER PRIMARY KEY, \"Name\" VARCHAR(100) NOT NULL, "
                        + "\"City\" VARCHAR(100) NULL, \"Age\" INTEGER NOT NULL, \"IsActive\" BOOLEAN NOT NULL)");
                Execute("CREATE TABLE \"Ticket\" (\"Id\" INTEGER PRIMARY KEY AUTOINCREMENT, \"Title\" VARCHAR(100) NOT NULL)");
                Execute("CREATE TABLE \"Country\" (\"Code\" VARCHAR(2) NOT NULL PRIMARY KEY, \"Name\" VARCHAR(100) NOT NULL)");
                Execute("CREATE TABLE \"Meeting\" (\"Id\" INTEGER PRIMARY KEY, \"Title\" VARCHAR(100) NOT NULL, \"StartsAt\" DATETIME NOT NULL)");
                Execute("CREATE TABLE \"Note\" (\"Id\" INTEGER PRIMARY KEY, \"Text\" VARCHAR(100) NULL DEFAULT 'none')");
                break;
        }
    }

    private DbConnection Open()
    {
        DbConnection connection = Factory.CreateConnection();
        connection.ConnectionString = ConnectionString;
        connection.Open();
        return connection;
    }

    private DbCommand CreateCommand(DbConnection connection, string sql, object[] arguments)
    {
        DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        if (command is OracleCommand oracleCommand)
        {
            // ODP.NET binds by position unless told otherwise.
            oracleCommand.BindByName = true;
        }

        for (int i = 0; i < arguments.Length; i++)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = (IsOracle ? string.Empty : "@") + "p" + i;
            parameter.Value = arguments[i] ?? DBNull.Value;
            if (IsSqlServer && arguments[i] is DateTime)
            {
                // SqlClient would send datetime, which rounds to 1/300 s.
                parameter.DbType = DbType.DateTime2;
            }

            command.Parameters.Add(parameter);
        }

        return command;
    }
}
