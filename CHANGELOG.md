# Changelog

## 2.0.0 (2026-12-16)

The first release on NuGet. It reworks the 2016 code base (1.x, .NET Framework 4.6.1): security and correctness fixes, three more databases, own change tracking code and a test suite that runs against all five databases.

### Breaking changes

- **.NET 10.** The packages target `net10.0`; .NET Framework is no longer supported.
- **Drivers are registered by you.** RabbitDB references no driver. Register the factory under the name RabbitDB asks for, once at startup (see the table in the README).
- **SQL Server uses `Microsoft.Data.SqlClient`.** The provider name is `"Microsoft.Data.SqlClient"` instead of `"System.Data.SqlClient"`.
- **`DbEngine.SqlServerCe` is removed.** It never had a dialect. The numbers of the other values are unchanged.
- **`GetEntity(primaryKey, additionalPredicate)` is removed.** It inserted the string as SQL. Use `GetEntity(Expression<Func<T, bool>>)`.
- **`null` writes `NULL`.** RabbitDB no longer fills in a column's default for a `null` property. The old emulation broke text, date and PostgreSQL defaults.
- **`PersistChanges` uses the database's default isolation level** instead of `ReadUncommitted`.
- **`NotifiedEntity`:** a second `PersistChanges` without a change returns `false` and writes nothing (it returned `true` and wrote again). A value set back to the loaded one after a persist is now written.
- **`DateTime` values are sent as `DbType.DateTime2`.** PostgreSQL refused them before; SQL Server rounded them to 1/300 s.
- **Raw SQL on Oracle** uses `:0` and `:name` placeholders.
- **An entity type belongs to one database.** Sessions no longer share global state; the schema of a type is read once per process.
- **An unregistered namespace throws** an `InvalidOperationException` that names the missing `Registrar` call.

### Security

- `StartsWith`, `EndsWith` and `Contains` put their argument into the SQL text, which allowed SQL injection through any filter value. They are now parameters with escaped `LIKE` wildcards.
- Every other value in a LINQ filter (strings, numbers, `bool`, `DateTime`) is a parameter too.
- The raw SQL predicate overload of `GetEntity` is removed (see above).

### Added

- MySQL (MySqlConnector), Oracle (ODP.NET Core) and SQLite (Microsoft.Data.Sqlite) engines with their own SQL dialect and schema reader.
- Output parameters of stored procedures are read back after the call.
- NuGet packages `RabbitDB`, `RabbitDB.Contracts` and `RabbitDB.Entity` with XML docs, symbols and SourceLink.
- A test suite (xUnit, Testcontainers) that runs against SQL Server, PostgreSQL, MySQL, Oracle and SQLite.

### Fixed

- The `Entity` API (`Load`, `PersistChanges`, `MarkForDeletion`) threw a `TableInfoException` for every entity type since 2016.
- PostgreSQL: the schema reader found no columns, an insert into a table without a generated column failed, `bool` filters and `COUNT(*)` failed.
- Disposing one session broke other sessions, and the finalizer of an abandoned session could do the same.
- A session could not be used after `Commit` or `Rollback`, and disposing it left an open transaction and its connection behind.
- `list.Contains(x.Column)` passed the whole list as one parameter. Each element is a parameter now, an empty list matches nothing and `null` in the list matches `NULL`.
- A bare `bool` property as a filter (`x => x.IsActive`) produced invalid SQL.
- Column names from `[Column]` were ignored in `LIKE`, `IN`, string functions, inserts and updates.
- `Update(entity)` wrote the primary key and generated columns into `SET` unless they came first in the class.
- `GetScalarValue` failed on `NULL` and on numeric types that differ from the requested one.
- `GetColumnValue` was not implemented.
- A `null` argument threw a `NullReferenceException`.
- `new DateTime(...)` in a filter wrote each constructor argument as its own parameter.
- Change tracking kept entities in a cache keyed by hash code, so two entities with the same hash code shared their changes.
- `NotifiedEntity.SetProperty` threw a `NullReferenceException` when the field was `null`.
- `||` was written without spaces (`ORNOT`); `ToUpper()` and `ToLower()` threw.
- Reading a `DateTime` depended on the current culture.

### Removed

- The change tracker under the Code Project Open License; the whole repository is Apache-2.0 now.
- The unused `RabbitDB.Crosscut` project and the TFS build templates.

### Known limits

- A SQL Server `datetime` column (not `datetime2`) compared with a value off its 1/300 s grid can miss by up to 3 ms.
- A `Guid` stored as text in SQLite is not converted back to `Guid`.
- Oracle treats `''` as `NULL`.
- `LIKE` case sensitivity and `NULL` handling of `!=` and `NOT IN` follow the database.
