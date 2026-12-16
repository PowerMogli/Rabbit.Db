using System;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;
using Npgsql;
using RabbitDB;
using RabbitDB.Session;
using RabbitDB.Storage;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;
using Xunit;

namespace RabbitDbTests;

// One database engine per test process (RABBITDB_TEST_ENGINE=SqlServer|PostgreSql, default SqlServer):
// RabbitDB reads an entity type's schema once per process, so one process cannot serve both engines with the same types.
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string ModelNamespace = "RabbitDbTests.Model.*";

    private IContainer _container;

    public DbEngine Engine { get; } = Enum.Parse<DbEngine>(Environment.GetEnvironmentVariable("RABBITDB_TEST_ENGINE") ?? "SqlServer");

    public string ConnectionString { get; private set; }

    public bool IsSqlServer => Engine == DbEngine.SqlServer;

    private DbProviderFactory Factory => IsSqlServer ? SqlClientFactory.Instance : NpgsqlFactory.Instance;

    public async ValueTask InitializeAsync()
    {
        // The invariant names RabbitDB asks DbProviderFactories for.
        DbProviderFactories.RegisterFactory("System.Data.SqlClient", SqlClientFactory.Instance);
        DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);

        if (IsSqlServer)
        {
            MsSqlContainer container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
            _container = container;
            await container.StartAsync();
            ConnectionString = container.GetConnectionString();
        }
        else
        {
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:16").Build();
            _container = container;
            await container.StartAsync();
            ConnectionString = container.GetConnectionString();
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
    }

    public DbSession NewSession() => new DbSession(ConnectionString, Engine);

    public string Q(string identifier) => IsSqlServer ? $"[{identifier}]" : $"\"{identifier}\"";

    public void ResetData() => Execute($"DELETE FROM {Q("Customer")}");

    public int InsertCustomer(string name, string city, int age, bool isActive)
    {
        string sql = $"INSERT INTO {Q("Customer")} ({Q("Name")}, {Q("City")}, {Q("Age")}, {Q("IsActive")}) "
                     + (IsSqlServer ? "OUTPUT INSERTED.[Id] " : string.Empty)
                     + "VALUES (@p0, @p1, @p2, @p3)"
                     + (IsSqlServer ? string.Empty : " RETURNING \"Id\"");

        return Convert.ToInt32(Scalar(sql, name, city, age, isActive));
    }

    public string CustomerName(int id) => (string)Scalar($"SELECT {Q("Name")} FROM {Q("Customer")} WHERE {Q("Id")} = @p0", id);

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

    private void CreateSchema()
    {
        if (IsSqlServer)
        {
            Execute("CREATE TABLE dbo.Customer (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, "
                    + "City nvarchar(100) NULL, Age int NOT NULL, IsActive bit NOT NULL)");
            Execute("CREATE PROCEDURE dbo.SetCustomerName @Id int, @Name nvarchar(100) AS UPDATE dbo.Customer SET Name = @Name WHERE Id = @Id");
            Execute("CREATE TABLE dbo.Ticket (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL)");
            Execute("CREATE TABLE dbo.Country (Code nvarchar(2) NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL)");
            Execute("CREATE TABLE dbo.Meeting (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, StartsAt datetime2 NOT NULL)");
        }
        else
        {
            Execute("CREATE TABLE \"Customer\" (\"Id\" serial PRIMARY KEY, \"Name\" varchar(100) NOT NULL, "
                    + "\"City\" varchar(100) NULL, \"Age\" integer NOT NULL, \"IsActive\" boolean NOT NULL)");
            Execute("CREATE TABLE \"Ticket\" (\"Id\" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY, \"Title\" varchar(100) NOT NULL)");
            Execute("CREATE TABLE \"Country\" (\"Code\" varchar(2) PRIMARY KEY, \"Name\" varchar(100) NOT NULL)");
            Execute("CREATE TABLE \"Meeting\" (\"Id\" serial PRIMARY KEY, \"Title\" varchar(100) NOT NULL, \"StartsAt\" timestamp NOT NULL)");
        }
    }

    private DbConnection Open()
    {
        DbConnection connection = Factory.CreateConnection();
        connection.ConnectionString = ConnectionString;
        connection.Open();
        return connection;
    }

    private static DbCommand CreateCommand(DbConnection connection, string sql, object[] arguments)
    {
        DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        for (int i = 0; i < arguments.Length; i++)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = "@p" + i;
            parameter.Value = arguments[i] ?? DBNull.Value;
            if (arguments[i] is DateTime)
            {
                // SqlClient would send datetime, which rounds to 1/300 s.
                parameter.DbType = DbType.DateTime2;
            }

            command.Parameters.Add(parameter);
        }

        return command;
    }
}
