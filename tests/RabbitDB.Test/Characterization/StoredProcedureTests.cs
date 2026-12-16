using RabbitDB.Query.StoredProcedure;
using RabbitDbTests.Model;
using Xunit;

namespace RabbitDbTests.Characterization;

public sealed class StoredProcedureTests
{
    private readonly DatabaseFixture _db;

    public StoredProcedureTests(DatabaseFixture db)
    {
        _db = db;
        _db.ResetData();
    }

    [Fact]
    public void SqlStoredProcedure_PassesParametersToProcedure()
    {
        Assert.SkipUnless(_db.IsSqlServer, "SqlStoredProcedure targets SQL Server.");
        int id = _db.InsertCustomer("Anna", "Berlin", 30, true);

        new SetCustomerName(id, "Dora").Execute();

        Assert.Equal("Dora", _db.CustomerName(id));
    }
}
