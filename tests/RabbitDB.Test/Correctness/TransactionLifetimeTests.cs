using System;
using System.Data;
using RabbitDB.Session;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Correctness;

public sealed class TransactionLifetimeTests
{
    private readonly DatabaseFixture _db;

    public TransactionLifetimeTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
    public void Session_KeepsWorkingAfterCommitAndRollback()
    {
        using (DbSession session = _db.NewSession())
        {
            using (IDbTransaction first = session.BeginTransaction())
            {
                session.Insert(new Customer { Name = "Anna", Age = 30, IsActive = true });
                first.Commit();
            }

            using (IDbTransaction second = session.BeginTransaction())
            {
                session.Insert(new Customer { Name = "Ben", Age = 41, IsActive = false });
                second.Rollback();
            }

            session.Insert(new Customer { Name = "Cara", Age = 25, IsActive = true });
        }

        Assert.Equal(2, _db.CustomerCount());
    }

    // The provider skipped an open transaction and its connection on dispose, so both stayed open until the GC.
    [Fact]
    public void DbSession_Dispose_RollsBackOpenTransaction()
    {
        IDbTransaction transaction;
        using (DbSession session = _db.NewSession())
        {
            transaction = session.BeginTransaction();
            session.Insert(new Customer { Name = "Anna", Age = 30, IsActive = true });
        }

        Assert.ThrowsAny<InvalidOperationException>(() => transaction.Commit());
        Assert.Equal(0, _db.CustomerCount());
    }

    // StoredProcedureSession's Dispose was empty, and using called it.
    [Fact]
    public void StoredProcedureSession_Dispose_EndsOpenTransaction()
    {
        IDbTransaction transaction;
        using (StoredProcedureSession session = new StoredProcedureSession(_db.ConnectionString, _db.Engine))
        {
            transaction = session.BeginTransaction();
        }

        Assert.ThrowsAny<InvalidOperationException>(() => transaction.Commit());
    }
}
