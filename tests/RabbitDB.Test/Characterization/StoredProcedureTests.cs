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

    // The direction never reached the command, and the value never came back.
    [Fact]
    public void SqlStoredProcedure_ReadsOutputParameter()
    {
        Assert.SkipUnless(_db.IsSqlServer, "SqlStoredProcedure targets SQL Server.");
        _db.InsertCustomer("Anna", "Berlin", 30, true);
        _db.InsertCustomer("Ben", null, 41, false);
        CountCustomers procedure = new CountCustomers();

        procedure.Execute();

        Assert.Equal(2, procedure.Count);
    }
}
