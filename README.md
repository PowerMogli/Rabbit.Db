# RabbitDB

A small ORM on plain ADO.NET for .NET 10. It maps classes to tables, turns LINQ filters into parameterized SQL, tracks changes on loaded entities and runs on SQL Server, PostgreSQL, MySQL, Oracle and SQLite.

Version 2.0 is a rework of the 2013 library: see [CHANGELOG.md](https://github.com/PowerMogli/Rabbit.Db/blob/master/CHANGELOG.md) for what changed and what breaks when you upgrade from 1.x. The [wiki](https://github.com/PowerMogli/Rabbit.Db/wiki) describes 1.x.

## Install

```shell
dotnet add package RabbitDB
dotnet add package Npgsql   # or the driver for your database, see below
```

RabbitDB does not reference any database driver. You add the driver and register its factory once at startup, under the name RabbitDB asks for:

| Database   | `DbEngine`   | Driver package                  | Registration |
|------------|--------------|---------------------------------|--------------|
| SQL Server | `SqlServer`  | `Microsoft.Data.SqlClient`      | `DbProviderFactories.RegisterFactory("Microsoft.Data.SqlClient", SqlClientFactory.Instance);` |
| PostgreSQL | `PostgreSql` | `Npgsql`                        | `DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);` |
| MySQL      | `MySql`      | `MySqlConnector`                | `DbProviderFactories.RegisterFactory("MySqlConnector", MySqlConnectorFactory.Instance);` |
| Oracle     | `Oracle`     | `Oracle.ManagedDataAccess.Core` | `DbProviderFactories.RegisterFactory("Oracle.ManagedDataAccess.Client", OracleClientFactory.Instance);` |
| SQLite     | `SqLite`     | `Microsoft.Data.Sqlite`         | `DbProviderFactories.RegisterFactory("Microsoft.Data.Sqlite", SqliteFactory.Instance);` |

Tested against SQL Server 2022, PostgreSQL 16, MySQL 8.4, Oracle Database 23ai Free and SQLite 3.35 or later.

## Sessions and CRUD

A class maps to the table of the same name and its properties to the columns of the same names. RabbitDB reads the table's schema from the database, so it knows the primary key and the generated id column without attributes. The table must exist; RabbitDB does not create or migrate tables.

```csharp
using System.Data;
using System.Data.Common;
using Npgsql;
using RabbitDB.Contracts;
using RabbitDB.Session;
using RabbitDB.Storage;

DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);
string connectionString = "Host=localhost;Database=shop;Username=shop;Password=secret";

using (DbSession session = new DbSession(connectionString, DbEngine.PostgreSql))
{
    Customer anna = new Customer { Name = "Anna O'Brien", City = "Berlin", Age = 30, IsActive = true };
    session.Insert(anna);                                   // anna.Id now holds the generated id

    Customer loaded = session.GetEntity<Customer>(anna.Id); // by primary key

    string prefix = "Anna O'";
    foreach (Customer customer in session.GetEntitySet<Customer>(x => x.Name.StartsWith(prefix) && x.IsActive))
    {
        Console.WriteLine(customer.Name);
    }

    loaded.City = "Hamburg";
    session.Update(loaded);                                 // writes every column of the row

    session.Update<Customer>(x => x.Id == anna.Id, new { Age = 31 }); // writes only Age

    session.Delete(loaded);
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string City { get; set; }
    public int Age { get; set; }
    public bool IsActive { get; set; }
}
```

```sql
CREATE TABLE "Customer" ("Id" serial PRIMARY KEY, "Name" varchar(100) NOT NULL,
                         "City" varchar(100), "Age" int NOT NULL, "IsActive" boolean NOT NULL);
```

When a name differs, map it with attributes from `RabbitDB.Contracts.Attributes`: `[Table("customers")]` on the class, `[Column("customer_name")]` on the property.

A property set to `null` is written as `NULL`; RabbitDB does not fill in column defaults.

### LINQ filters

`GetEntity`, `GetEntitySet`, `GetEntityReader`, `GetColumnValue` and `Update` take a filter expression. Every value in it, whether a constant, a captured variable or user input, goes to the database as a SQL parameter, never as SQL text.

Supported: `==`, `!=`, `<`, `<=`, `>`, `>=`, `&&`, `||`, `!`, a bare `bool` property, `null` checks, `+ - * /`, `StartsWith`, `EndsWith`, `Contains` (as `LIKE` with escaped wildcards), `list.Contains(x.Column)` (as `IN`), `ToUpper`, `ToLower`, `Substring` and `Length`.

Comparisons follow the database: whether `LIKE` ignores case depends on the column's collation, and `!=` or `NOT IN` do not match rows where the column is `NULL`.

### Raw SQL

```csharp
int adults = session.GetScalarValue<int>("SELECT COUNT(*) FROM \"Customer\" WHERE \"Age\" >= @0", 18);
session.ExecuteCommand("UPDATE \"Customer\" SET \"City\" = @city WHERE \"Id\" = @id", new { id = 1, city = "Hamburg" });
IEntitySet<Customer> older = session.GetEntitySet<Customer>("SELECT * FROM \"Customer\" WHERE \"Age\" > @0", 35);
```

Arguments are parameters: `@0`, `@1` … by position, or `@name` with an anonymous object. On Oracle, write `:0` and `:name`.

### Transactions

```csharp
using (DbSession session = new DbSession(connectionString, DbEngine.PostgreSql))
using (IDbTransaction transaction = session.BeginTransaction())
{
    session.Insert(new Customer { Name = "Ben", Age = 41 });
    session.Update<Customer>(x => x.Name == "Anna O'Brien", new { City = "Munich" });
    transaction.Commit();
}
```

A transaction that is still open when its session is disposed is rolled back.

## Change tracking

Classes that derive from `Entity` or `NotifiedEntity` load themselves and write back only what changed. Register the connection and the engine for their namespace once:

```csharp
using RabbitDB;
using RabbitDB.Entity;   // Load, PersistChanges, MarkForDeletion

Registrar<string>.Register("MyShop.Model.*", connectionString);
Registrar<DbEngine>.Register("MyShop.Model.*", DbEngine.PostgreSql);

TrackedCustomer customer = new TrackedCustomer { Id = 1 };
customer.Load();                          // reads the row by primary key
customer.City = "Bremen";
bool written = customer.PersistChanges(); // UPDATE of City only, in a transaction

customer.MarkForDeletion();
customer.PersistChanges();                // DELETE
```

```csharp
namespace MyShop.Model
{
    using RabbitDB.Contracts.Attributes;
    using RabbitDB.Entity.Entity;

    [Table("Customer")]
    public class TrackedCustomer : Entity
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string City { get; set; }
        public int Age { get; set; }
        public bool IsActive { get; set; }
    }
}
```

- `Entity` compares the values against a snapshot taken at `Load`.
- `NotifiedEntity` records the properties that raise `PropertyChanged` through `SetProperty(() => City, ref _city, value)`; a property without it is not tracked.
- In both, a value set back to what was loaded or last written is no change, and `PersistChanges` returns `false` when there is nothing to write.

## Limits

- Synchronous API only.
- No relations, navigation properties, lazy loading or migrations.
- An entity type belongs to one database: RabbitDB reads its schema once per process.
- Each operation opens its own connection, so an in-memory SQLite database does not work; use a file.
- Stored procedures (`StoredProcedureSession`, `SqlStoredProcedure`) are tested on SQL Server only.
- Oracle needs 23ai for `BOOLEAN` columns.

If you write your SQL yourself and want the most widely used micro-ORM, take [Dapper](https://github.com/DapperLib/Dapper). For migrations, relations, async and complete LINQ, take [Entity Framework Core](https://learn.microsoft.com/ef/core/). RabbitDB sits between them: typed CRUD and filters without a model or a context, on five databases.

## License

[Apache License 2.0](https://github.com/PowerMogli/Rabbit.Db/blob/master/LICENSE.md)
