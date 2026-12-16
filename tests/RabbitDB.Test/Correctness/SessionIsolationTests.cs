using System;
using System.Runtime.CompilerServices;
using RabbitDB.Contracts.Attributes;
using RabbitDB.Session;
using RabbitDB.Storage;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class SessionIsolationTests
{
    private readonly DatabaseFixture _db;

    public SessionIsolationTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    // Creating a session used to hand its schema reader and SQL dialect to every session in the process.
    // The other session points at the other engine on a closed port: it is created, never used.
    // Only this test may use IsolatedCustomer (a type's schema is read on its first use).
    [Fact]
    public void FirstUseOfType_AfterSessionForOtherDatabaseWasCreated_UsesOwnDatabase()
    {
        IsolatedCustomer customer = new IsolatedCustomer { Name = "Anna", City = "Berlin", Age = 30, IsActive = true };

        using (DbSession session = _db.NewSession())
        using (new DbSession(OtherEngineConnectionString(), OtherEngine()))
        {
            session.Insert(customer);
        }

        Assert.Equal("Anna", _db.CustomerName(customer.Id));
    }

    // DbSession had a finalizer that disposed the dialect. A session whose constructor threw has none,
    // so the finalizer threw a NullReferenceException on the finalizer thread, which ends the process.
    [Fact]
    public void SessionWhoseConstructorFailed_AfterGc_DoesNotEndTheProcess()
    {
        CreateSessionWithoutConnectionString();

        // A finalizer that throws ends the process here; reaching the end of the test means it survived.
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void CreateSessionWithoutConnectionString() =>
        Assert.Throws<ArgumentNullException>(() => new DbSession(null, _db.Engine));

    private DbEngine OtherEngine() => _db.IsSqlServer ? DbEngine.PostgreSql : DbEngine.SqlServer;

    private string OtherEngineConnectionString() =>
        _db.IsSqlServer
            ? "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2"
            : "Server=127.0.0.1,1;Database=none;User Id=none;Password=none;Connect Timeout=2;Encrypt=False";

    [Table("Customer")]
    public sealed class IsolatedCustomer
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string City { get; set; }

        public int Age { get; set; }

        public bool IsActive { get; set; }
    }
}
