using System.Data;
using RabbitDB.Session;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Characterization;

public sealed class TransactionTests
{
    private readonly DatabaseFixture _db;

    public TransactionTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
    public void Rollback_DiscardsInsert()
    {
        using (DbSession session = _db.NewSession())
        using (IDbTransaction transaction = session.BeginTransaction())
        {
            session.Insert(new Customer { Name = "Anna", Age = 30, IsActive = true });
            transaction.Rollback();
        }

        Assert.Equal(0, _db.CustomerCount());
    }

    [Fact]
    public void Commit_KeepsInsert()
    {
        using (DbSession session = _db.NewSession())
        using (IDbTransaction transaction = session.BeginTransaction())
        {
            session.Insert(new Customer { Name = "Anna", Age = 30, IsActive = true });
            transaction.Commit();
        }

        Assert.Equal(1, _db.CustomerCount());
    }
}
